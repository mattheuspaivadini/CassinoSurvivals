using Godot;

/// <summary>Movimento top-down + HP do jogador.</summary>
public partial class PlayerController : RigidBody2D
{
	const int FrameSize = 32;
	const float DisplayScale = 3f;

	public static PlayerController Instance { get; private set; }

	[Export] public float MaxHp { get; set; } = 100f;
	[Export] public float MoveSpeed { get; set; } = 6.2f;
	[Export] public float RollSpeed { get; set; } = 14.5f;
	[Export] public float RollDuration { get; set; } = 0.22f;
	[Export] public float RollCooldown { get; set; } = 1.35f;
	/// <summary>Janela de input buffer do Dash (s): apertar Espaço um pouco antes do fim do cooldown ainda dispara (#59).</summary>
	[Export] public float RollBufferDuration { get; set; } = 0.12f;
	/// <summary>Invulnerabilidade pós-dano (0,6s). Evita derretimento por enxames/combos.</summary>
	[Export] public float InvulnerabilityDuration { get; set; } = 0.6f;
	/// <summary>Raio (unidades) usado nas checagens de contato/coleta por distância.</summary>
	[Export] public float Radius { get; set; } = 0.4f;

	[ExportGroup("Sprites")]
	[Export] public Texture2D IdleSheet { get; set; }
	[Export] public Texture2D WalkSheet { get; set; }
	[Export] public Texture2D RollSheet { get; set; }

	/// <summary>(hpAtual, hpMax)</summary>
	[Signal] public delegate void HpChangedEventHandler(float hp, float max);

	public float CurrentHp { get; private set; }
	float baseMaxHp;
	public float RadiusPx => Radius * Units.Px;
	public bool IsInvulnerable => invulnTimer > 0f;
	public bool IsRolling => rollTimer > 0f;
	public bool IsBluffImmune => bluffImmuneThisRoll && rollTimer > 0f;
	public float RollCooldownDuration => rollCooldownDuration;
	public float RollCooldownRemaining => Mathf.Max(0f, rollCooldownTimer);
	public float RollCooldownProgress => rollCooldownDuration > 0f && rollCooldownTimer > 0f
		? Mathf.Clamp(1f - rollCooldownTimer / rollCooldownDuration, 0f, 1f)
		: 1f;
	public bool IsRollReady => rollTimer <= 0f && rollCooldownTimer <= 0f;
	/// <summary>Drink da Casa (#115): +15% velocidade enquanto pisa na poça e por 1,0s ao sair (sem empilhar).</summary>
	public bool HasHouseDrinkSpeedBuff => houseDrinkSpeedTimer > 0f;
	public float HouseDrinkSpeedTimeLeft => Mathf.Max(0f, houseDrinkSpeedTimer);
	/// <summary>Multiplicador de velocidade de movimento ativo (inclui Drink da Casa e Blefe Perfeito).</summary>
	public float EffectiveMoveSpeedMultiplier =>
		RunState.MoveSpeedMultiplier
		+ (bluffSpeedTimer > 0f ? PassiveRules.PerfectBluffSpeedBonus : 0f)
		+ (houseDrinkSpeedTimer > 0f ? WeaponEvolutionCatalog.HouseDrinkPlayerSpeedBonus : 0f);
	/// <summary>Modo Sandbox (#23): imortalidade de teste, sempre false na campanha normal.</summary>
	public bool DebugGodMode { get; set; }

	const uint PlayerLayerBit = 2u;
	const uint EnemyLayerBit = 4u;

	AnimatedSprite2D sprite;
	Color baseColor;
	string currentAnim;
	float flashTimer;
	float invulnTimer;
	float rollTimer;
	float rollCooldownTimer;
	float rollCooldownDuration;
	float rollBufferTimer;
	float bluffAuraPhase;
	float bluffSpeedTimer;
	float houseDrinkSpeedTimer;
	uint defaultCollisionLayer;
	uint defaultCollisionMask;
	bool ghosting;
	bool bluffImmuneThisRoll;
	bool drewBluffAura;
	bool drewHouseDrinkAura;
	bool drewDashBar;
	Vector2 rollDirection;

	/// <summary>Drink da Casa (#115): renova o bônus não-empilhável de +15% velocidade (1,0s ao sair da poça).</summary>
	public void RefreshHouseDrinkSpeedBuff(float duration = WeaponEvolutionCatalog.HouseDrinkPlayerSpeedLingerSeconds)
	{
		houseDrinkSpeedTimer = Mathf.Max(houseDrinkSpeedTimer, duration);
	}

	static readonly string[] Directions = { "down", "up", "left", "right" };

	public override void _Ready()
	{
		Instance = this;
		// Atrito zero no contato para deslizar suavemente em obstáculos e bordas do mapa ao andar;
		// sem input (LinearVelocity = Zero) o personagem para na hora sem escorregar (#59).
		PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0f, Bounce = 0f };
		defaultCollisionLayer = CollisionLayer;
		defaultCollisionMask = CollisionMask;
		sprite = GetNode<AnimatedSprite2D>("Sprite");
		sprite.Modulate = Colors.White;
		baseColor = Colors.White;
		sprite.Scale = Vector2.One * DisplayScale;
		// O editor pode remover os exports da cena ao re-salva-la enquanto o script
		// estiver temporariamente invalido; recupera pelos caminhos conhecidos.
		IdleSheet ??= GD.Load<Texture2D>("res://assets/Dicehead and Casino Asset Pack/Player/Player_Idle.png");
		WalkSheet ??= GD.Load<Texture2D>("res://assets/Dicehead and Casino Asset Pack/Player/Player_Movement.png");
		RollSheet ??= GD.Load<Texture2D>("res://assets/Dicehead and Casino Asset Pack/Player/Player_Dodge_Roll.png");
		BuildFrames();
		if (!sprite.SpriteFrames.HasAnimation("idle") || sprite.SpriteFrames.GetFrameCount("idle") <= 0)
			GD.PushWarning("[PlayerController] Nenhum frame de idle: confira IdleSheet/WalkSheet/RollSheet no Player.tscn.");
		PlayAnim("idle");
		baseMaxHp = MaxHp;
		MaxHp = ComputeMaxHp(); // Vigor (Loja Externa) + HP Máximo do Caça-níquel de Melhorias
		CurrentHp = RunState.SavedHp.HasValue ? Mathf.Clamp(RunState.SavedHp.Value, 1f, MaxHp) : MaxHp;
		RunState.Changed += RefreshMaxHp;
		AplicarPersonagemSelecionado();
	}

	/// <summary>Aplica as spritesheets do <see cref="CharacterData"/> selecionado (issue #126),
	/// com fallback seguro para os sprites do Dicehead caso algum campo esteja vazio.</summary>
	public void AplicarPersonagemSelecionado()
	{
		string characterId = GameManager.Instance?.SelectedCharacterId ?? "dicehead";
		var charData = GD.Load<CharacterData>($"res://resources/characters/{characterId}.tres");
		if (charData == null)
		{
			GD.PushWarning($"[PlayerController] CharacterData não encontrado para '{characterId}'; usando fallbacks do Dicehead.");
			return;
		}

		if (charData.IdleSheet != null) IdleSheet = charData.IdleSheet;
		if (charData.WalkSheet != null) WalkSheet = charData.WalkSheet;
		if (charData.RollSheet != null) RollSheet = charData.RollSheet;
		BuildFrames();
		if (!sprite.SpriteFrames.HasAnimation("idle") || sprite.SpriteFrames.GetFrameCount("idle") <= 0)
			GD.PushWarning("[PlayerController] Nenhum frame de idle após aplicar CharacterData.");
		PlayAnim("idle");

		// Escudo de Bloqueio do Segurança (Ronda Blindada): absorve 1 golpe por fase,
		// preservando o Streak (dano bloqueado pelo escudo não é dano direto ao HP).
		if (characterId == "seguranca")
			RunState.GrantShield(1);
	}

	public override void _ExitTree()
	{
		RunState.Changed -= RefreshMaxHp;
		if (Instance == this) Instance = null;
	}

	float ComputeMaxHp() => baseMaxHp * (MetaProgress.HpMultiplier + RunState.MaxHpBonus);

	/// <summary>Recalcula o HP máximo após uma melhoria, mantendo a fração de vida atual.</summary>
	public static float ComputeHpAfterMaxHpChange(float oldMax, float newMax, float currentHp)
	{
		float delta = newMax - oldMax;
		return delta > 0f
			? Mathf.Min(newMax, currentHp + delta)
			: Mathf.Min(newMax, currentHp);
	}

	void RefreshMaxHp()
	{
		float max = ComputeMaxHp();
		if (Mathf.IsEqualApprox(max, MaxHp)) return;
		CurrentHp = ComputeHpAfterMaxHpChange(MaxHp, max, CurrentHp);
		MaxHp = max;
		EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
	}

	void BuildFrames()
	{
		var frames = new SpriteFrames();
		AddFrames(frames, "idle", IdleSheet, 0, 5, 6f, true);
		for (int i = 0; i < Directions.Length; i++)
		{
			AddFrames(frames, "walk_" + Directions[i], WalkSheet, i, 8, 10f, true);
			AddFrames(frames, "roll_" + Directions[i], RollSheet, i, 6, 24f, false);
		}
		sprite.SpriteFrames = frames;
	}

	static void AddFrames(SpriteFrames frames, string name, Texture2D texture, int row, int count, float fps, bool loop)
	{
		if (texture == null)
		{
			GD.PushWarning($"[PlayerController] Textura da animação '{name}' não atribuída; frames não criados.");
			return;
		}
		StringName anim = name;
		frames.AddAnimation(anim);
		frames.SetAnimationSpeed(anim, fps);
		frames.SetAnimationLoopMode(anim, loop ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
		for (int i = 0; i < count; i++)
		{
			var frame = new AtlasTexture();
			frame.Atlas = texture;
			frame.Region = new Rect2(i * FrameSize, row * FrameSize, FrameSize, FrameSize);
			frames.AddFrame(anim, frame);
		}
	}

	void PlayAnim(string name)
	{
		if (currentAnim == name || sprite.SpriteFrames == null || !sprite.SpriteFrames.HasAnimation(name)) return;
		currentAnim = name;
		sprite.Play(name);
	}

	static string DirName(Vector2 v)
	{
		if (Mathf.Abs(v.X) > Mathf.Abs(v.Y)) return v.X > 0f ? "right" : "left";
		return v.Y > 0f ? "down" : "up";
	}

	/// <summary>
	/// Regra pura do input buffer do Dash (#59): mantém o pedido por até <paramref name="bufferDuration"/>s
	/// e dispara no primeiro frame em que o jogador não está rolando e o cooldown zerou.
	/// </summary>
	public static (float bufferLeft, bool triggerNow) StepDashBuffer(
		float bufferLeft, float dt, bool pressed, bool canRoll, bool isRolling, float cooldownRemaining, float bufferDuration)
	{
		if (!canRoll) return (0f, false);
		if (pressed) bufferLeft = Mathf.Max(0f, bufferDuration);
		else if (bufferLeft > 0f) bufferLeft = Mathf.Max(0f, bufferLeft - dt);

		if (bufferLeft > 0f && !isRolling && cooldownRemaining <= 0f)
			return (0f, true);
		return (bufferLeft, false);
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		if (bluffSpeedTimer > 0f) bluffSpeedTimer = Mathf.Max(0f, bluffSpeedTimer - dt);
		if (houseDrinkSpeedTimer > 0f) houseDrinkSpeedTimer = Mathf.Max(0f, houseDrinkSpeedTimer - dt);
		Vector2 input = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		bool canRoll = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
		bool rollPressed = canRoll && Input.IsActionJustPressed("roll");

		if (rollTimer > 0f)
		{
			rollTimer -= dt;
			if (rollTimer <= 0f)
			{
				rollTimer = 0f;
				bluffImmuneThisRoll = false;
				SetGhosting(false);
			}
			else
			{
				(rollBufferTimer, _) = StepDashBuffer(rollBufferTimer, dt, rollPressed, canRoll, isRolling: true, rollCooldownTimer, RollBufferDuration);
				LinearVelocity = rollDirection * RollSpeed * Units.Px;
				PlayAnim("roll_" + DirName(rollDirection));
				return;
			}
		}
		else if (rollCooldownTimer > 0f)
		{
			rollCooldownTimer = Mathf.Max(0f, rollCooldownTimer - dt);
		}

		(rollBufferTimer, bool shouldRoll) = StepDashBuffer(rollBufferTimer, dt, rollPressed, canRoll, isRolling: false, rollCooldownTimer, RollBufferDuration);
		if (shouldRoll)
		{
			rollDirection = input.LengthSquared() > 0.01f ? input.Normalized() : AimDirection();
			rollTimer = RollDuration;
			rollCooldownDuration = RollCooldown * RunState.DashCooldownMultiplier;
			rollCooldownTimer = rollCooldownDuration;
			bluffImmuneThisRoll = RunState.TryConsumePerfectBluff();
			if (bluffImmuneThisRoll)
			{
				Flash(new Color(0.35f, 0.95f, 1f));
				GameFeel.PulseRing(this, GlobalPosition, RadiusPx * 2.4f, GameFeel.Cyan, 0.24f);
				GameFeel.WorldBurst(this, GlobalPosition, new Color(0.35f, 0.95f, 1f), 14, 220f);
			}
			SetGhosting(true);
			LinearVelocity = rollDirection * RollSpeed * Units.Px;
			PlayAnim("roll_" + DirName(rollDirection));
			AudioManager.Instance?.PlayDodgeRoll();
			return;
		}

		float speedMult = EffectiveMoveSpeedMultiplier;
		Vector2 moveDir = input.LengthSquared() > 0.01f ? ApplyCornerSlide(input) : Vector2.Zero;
		LinearVelocity = moveDir * MoveSpeed * speedMult * Units.Px;
		if (input.LengthSquared() > 0.01f)
		{
			sprite.FlipH = false;
			PlayAnim("walk_" + DirName(input));
		}
		else
		{
			PlayAnim("idle");
			sprite.FlipH = GetGlobalMousePosition().X < GlobalPosition.X;
		}
	}

	/// <summary>
	/// Regra pura do corner-assist (#59): quando o jogador está andando contra uma quina (de obstáculo ou
	/// borda/corredor do mapa) e apenas um dos lados laterais está livre, aplica leve desvio tangencial.
	/// Nunca atua quando não há input ativo (encostado parado = zero deslize).
	/// </summary>
	public static Vector2 ComputeCornerSlide(Vector2 input, bool frontBlocked, bool posSideBlocked, bool negSideBlocked)
	{
		if (input.LengthSquared() <= 0.01f || !frontBlocked) return input;
		if (posSideBlocked == negSideBlocked) return input;
		Vector2 dir = input.Normalized();
		Vector2 perp = new Vector2(-dir.Y, dir.X);
		float sign = negSideBlocked ? 1f : -1f; // desliza para o lado livre
		return (dir * 0.65f + perp * sign * 0.76f).Normalized() * input.Length();
	}

	Vector2 ApplyCornerSlide(Vector2 input)
	{
		var arena = Arena.Instance;
		if (arena == null) return input;

		Vector2 dir = input.Normalized();
		Vector2 perp = new Vector2(-dir.Y, dir.X);
		float forwardProbe = RadiusPx + 8f;
		float sideOffset = RadiusPx * 0.88f;

		bool IsBlocked(Vector2 worldPos)
		{
			if (arena.IsSolid(worldPos)) return true;
			Rect2 inner = arena.Bounds.Grow(-RadiusPx * 0.65f);
			if (!inner.HasPoint(worldPos))
			{
				// Permite entrar normalmente no corredor superior quando a saída está aberta.
				var exit = ExitDoor.Instance;
				bool inOpenExit = exit != null && exit.IsOpen && worldPos.Y < inner.Position.Y && Mathf.Abs(worldPos.X - exit.GlobalPosition.X) <= 105f;
				if (!inOpenExit) return true;
			}
			return false;
		}

		Vector2 pos = GlobalPosition;
		bool frontBlocked = IsBlocked(pos + dir * forwardProbe);
		if (!frontBlocked) return input;

		bool posSideBlocked = IsBlocked(pos + dir * forwardProbe + perp * sideOffset);
		bool negSideBlocked = IsBlocked(pos + dir * forwardProbe - perp * sideOffset);
		return ComputeCornerSlide(input, frontBlocked, posSideBlocked, negSideBlocked);
	}

	/// <summary>Ghosting no Dash (PDF, seção 3): atravessa inimigos sem parar por colisão, mantendo paredes.</summary>
	void SetGhosting(bool on)
	{
		if (ghosting == on) return;
		ghosting = on;
		CollisionLayer = on ? (defaultCollisionLayer & ~PlayerLayerBit) : defaultCollisionLayer;
		CollisionMask = on ? (defaultCollisionMask & ~EnemyLayerBit) : defaultCollisionMask;
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		if (invulnTimer > 0f) invulnTimer = Mathf.Max(0f, invulnTimer - dt);
		if (flashTimer > 0f) flashTimer = Mathf.Max(0f, flashTimer - dt);

		bool showBluffAura = IsBluffImmune || RunState.IsPerfectBluffReady;
		bool showHouseDrinkAura = HasHouseDrinkSpeedBuff;
		bool showDashBar = rollCooldownTimer > 0f;
		bool needsRedraw = false;
		if (showBluffAura || showHouseDrinkAura)
		{
			bluffAuraPhase += dt;
			if (showBluffAura) drewBluffAura = true;
			if (showHouseDrinkAura) drewHouseDrinkAura = true;
			needsRedraw = true;
		}
		if (!showBluffAura && drewBluffAura)
		{
			drewBluffAura = false;
			needsRedraw = true;
		}
		if (!showHouseDrinkAura && drewHouseDrinkAura)
		{
			drewHouseDrinkAura = false;
			needsRedraw = true;
		}
		if (showDashBar)
		{
			drewDashBar = true;
			needsRedraw = true;
		}
		else if (drewDashBar)
		{
			drewDashBar = false;
			needsRedraw = true;
		}
		if (needsRedraw) QueueRedraw();

		if (flashTimer > 0f) return;
		if (invulnTimer > 0f)
		{
			bool blink = ((int)(invulnTimer * 20f) & 1) == 0;
			sprite.Modulate = new Color(baseColor.R, baseColor.G, baseColor.B, blink ? 0.45f : 0.95f);
		}
		else if (sprite.Modulate != baseColor)
		{
			sprite.Modulate = baseColor;
		}
	}

	public override void _Draw()
	{
		if (IsBluffImmune)
		{
			// Bolha lisa de escudo energético durante o dash imune (sem segmentos estilo mira).
			Vector2 center = new Vector2(0f, 4f);
			float r = RadiusPx * 1.95f;
			DrawCircle(center, r, new Color(0.28f, 0.92f, 1f, 0.18f));
			DrawArc(center, r + 3f, 0f, Mathf.Tau, 40, new Color(0.35f, 0.95f, 1f, 0.25f), 5.5f);
			DrawArc(center, r, 0f, Mathf.Tau, 40, new Color(0.55f, 0.98f, 1f, 0.92f), 2.4f);
			DrawArc(center, r - 6f, -2.55f, -1.55f, 14, new Color(1f, 1f, 1f, 0.72f), 3f);
			DrawCircle(center + Vector2.FromAngle(-1.28f) * (r - 6f), 2.2f, new Color(1f, 1f, 1f, 0.8f));
		}
		else if (RunState.IsPerfectBluffReady)
		{
			// Aura elíptica sob os pés + faíscas subindo suavemente (passiva #8).
			Vector2 feet = new Vector2(0f, 34f);
			float r = 34f + 2.5f * Mathf.Sin(bluffAuraPhase * 3.8f);
			DrawSetTransform(feet, 0f, new Vector2(1f, 0.42f));
			DrawCircle(Vector2.Zero, r, new Color(0.25f, 0.90f, 1f, 0.16f));
			DrawCircle(Vector2.Zero, r * 0.68f, new Color(0.55f, 0.98f, 1f, 0.14f));
			DrawArc(Vector2.Zero, r + 3f, 0f, Mathf.Tau, 36, new Color(0.30f, 0.92f, 1f, 0.22f), 4.5f);
			DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 36, new Color(0.45f, 0.98f, 1f, 0.72f), 2f);
			DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

			for (int i = 0; i < 5; i++)
			{
				float phase = (bluffAuraPhase * 0.75f + i * 0.2f) % 1f;
				float alpha = Mathf.Sin(phase * Mathf.Pi);
				float x = Mathf.Sin(i * 2.1f + bluffAuraPhase * 1.4f) * 26f;
				float y = Mathf.Lerp(32f, -34f, phase);
				Color tint = (i & 1) == 0 ? GameFeel.Cyan : GameFeel.Gold;
				DrawSparkle(new Vector2(x, y), Mathf.Lerp(3.2f, 4.8f, alpha), new Color(tint, alpha * 0.9f));
			}
		}

		if (HasHouseDrinkSpeedBuff)
		{
			// Aura discreta verde-esmeralda + brilho dourado sob os pés indicando +15% velocidade do Drink da Casa.
			float fade = Mathf.Clamp(houseDrinkSpeedTimer / 0.35f, 0.35f, 1f);
			Vector2 feet = new Vector2(0f, 34f);
			float r = 28f + 2.5f * Mathf.Sin(bluffAuraPhase * 8.5f);
			DrawSetTransform(feet, 0f, new Vector2(1f, 0.42f));
			DrawCircle(Vector2.Zero, r, new Color(0.16f, 0.92f, 0.62f, 0.18f * fade));
			DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 28, new Color(0.38f, 1.00f, 0.76f, 0.78f * fade), 2.2f);
			DrawArc(Vector2.Zero, r * 0.72f, 0f, Mathf.Tau, 24, new Color(1f, 0.86f, 0.34f, 0.56f * fade), 1.5f);
			DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		}

		// Mini-barra discreta de recarga do Dash sob os pés do jogador enquanto em cooldown (#59).
		if (rollCooldownTimer > 0f)
		{
			const float barW = 42f;
			const float barH = 5f;
			float y = RadiusPx + 24f;
			var bgRect = new Rect2(-barW * 0.5f, y, barW, barH);
			DrawRect(bgRect, new Color(0.04f, 0.02f, 0.08f, 0.85f));
			float fillW = Mathf.Clamp(RollCooldownProgress, 0f, 1f) * (barW - 2f);
			if (fillW > 0.5f)
				DrawRect(new Rect2(-barW * 0.5f + 1f, y + 1f, fillW, barH - 2f), GameFeel.Cyan);
			DrawRect(bgRect, new Color(0.35f, 0.95f, 1f, 0.7f), filled: false, width: 1f);
		}
	}

	void DrawSparkle(Vector2 pos, float size, Color color)
	{
		DrawLine(pos - new Vector2(size, 0f), pos + new Vector2(size, 0f), color, 1.6f);
		DrawLine(pos - new Vector2(0f, size), pos + new Vector2(0f, size), color, 1.6f);
		DrawCircle(pos, size * 0.28f, new Color(Colors.White, color.A));
	}

	/// <summary>Direção usada no rolamento quando o jogador está parado.</summary>
	Vector2 AimDirection()
	{
		Vector2 toMouse = GetGlobalMousePosition() - GlobalPosition;
		return toMouse.LengthSquared() < 1f ? Vector2.Right : toMouse.Normalized();
	}

	public void TakeDamage(float amount, bool isContact = false, bool isPuddle = false)
	{
		var gm = GameManager.Instance;
		if (DebugGodMode || CurrentHp <= 0f || invulnTimer > 0f || (gm != null && (gm.IsTransitioning || gm.State != GameState.Playing))) return;
		// Dash atravessa poças de champanhe sem tomar tick no ar; Blefe Perfeito dá imunidade TOTAL no dash.
		if (isPuddle && IsRolling) return;
		if (IsBluffImmune)
		{
			if (bluffSpeedTimer <= 0f)
			{
				bluffSpeedTimer = PassiveRules.PerfectBluffSpeedDuration;
				GameFeel.FloatingText(this, GlobalPosition + new Vector2(0f, -24f), "BLEFE! +15% VEL", GameFeel.Cyan);
			}
			return;
		}

		// Escudo de Bloqueio (Segurança): absorve 1 golpe sem perder HP -> Streak preservado.
		if (RunState.ConsumeShield())
		{
			string charId = GameManager.Instance?.SelectedCharacterId ?? ExclusivePassiveRules.DiceheadId;
			bool shouldPulse = ExclusivePassiveRules.IsSeguranca(charId)
				&& RunState.ShieldCharges == 0
				&& ExclusivePassiveRules.SegurancaHasBreakPulse(ExclusivePassiveRules.EffectiveLevel(ExclusivePassiveRules.SegurancaId, MetaProgress.HardcoreRun));
			if (shouldPulse) TriggerSecurityShieldPulse();
			else GameFeel.FloatingText(this, GlobalPosition + new Vector2(0f, -24f), "BLOQUEADO!", GameFeel.Cyan);
			return;
		}

		amount *= PassiveRules.ColdBloodDamageMultiplier(RunState.Has(Passive.SangueFrio), CurrentHp, MaxHp);
		invulnTimer = InvulnerabilityDuration;
		CurrentHp = Mathf.Max(0f, CurrentHp - amount);
		GameManager.Instance?.ResetStreak(); // dano direto ao HP reseta o Streak
		AchievementEngine.OnPlayerTookRealDamage();
		RunState.ResetShieldRegenTimer();
		Flash(Colors.Red);
		AudioManager.Instance?.PlayPlayerHurt();
		GameFeel.Shake(Mathf.Clamp(amount * 0.4f, 4f, 14f), 0.18f);

		// Virar a Mesa (passiva #7): ao sofrer dano (inclusive no dash), empurra inimigos, limpa projéteis e dá +0,35s i-frames.
		if (RunState.Has(Passive.VirarAMesa))
		{
			invulnTimer += PassiveRules.FlipTableExtraIFrames;
			TriggerFlipTablePulse();
		}

		if (CurrentHp <= 0f && TryRevive()) return;
		EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
		if (CurrentHp <= 0f) gm?.GameOver();
	}

	void TriggerFlipTablePulse()
	{
		float radiusPx = PassiveRules.FlipTableRadiusUnits * Units.Px;
		GameFeel.PulseRing(this, GlobalPosition, radiusPx, GameFeel.Neon, 0.28f);
		GameFeel.WorldBurst(this, GlobalPosition, GameFeel.Neon, 24, 340f);
		EnemyProjectile.ClearInRadius(GlobalPosition, radiusPx);

		var spawner = EnemySpawner.Instance;
		if (spawner == null) return;
		foreach (var enemy in spawner.Active)
		{
			if (enemy.IsDead || !IsInstanceValid(enemy)) continue;
			Vector2 delta = enemy.GlobalPosition - GlobalPosition;
			float reach = radiusPx + enemy.Radius;
			if (delta.LengthSquared() > reach * reach) continue;
			Vector2 dir = delta.LengthSquared() > 1f ? delta.Normalized() : Vector2.Right;
			enemy.ApplyKnockback(dir, PassiveRules.FlipTableKnockbackSpeedPx, ignoreMass: true);
		}
	}

	void TriggerSecurityShieldPulse()
	{
		float radiusPx = ExclusivePassiveRules.SegurancaBreakPulseRadiusUnits * Units.Px;
		GameFeel.PulseRing(this, GlobalPosition, radiusPx, GameFeel.Cyan, 0.28f);
		GameFeel.WorldBurst(this, GlobalPosition, GameFeel.Cyan, 18, 260f);
		GameFeel.FloatingText(this, GlobalPosition + new Vector2(0f, -24f), "ESCUDO QUEBROU!", GameFeel.Cyan);
		EnemyProjectile.ClearInRadius(GlobalPosition, radiusPx);

		var spawner = EnemySpawner.Instance;
		if (spawner == null) return;
		foreach (var enemy in spawner.Active)
		{
			if (enemy.IsDead || !IsInstanceValid(enemy)) continue;
			Vector2 delta = enemy.GlobalPosition - GlobalPosition;
			float reach = radiusPx + enemy.Radius;
			if (delta.LengthSquared() > reach * reach) continue;
			Vector2 dir = delta.LengthSquared() > 1f ? delta.Normalized() : Vector2.Right;
			enemy.ApplyKnockback(dir, PassiveRules.FlipTableKnockbackSpeedPx, ignoreMass: true);
		}
	}

	/// <summary>Imortalidade (Loja Externa): 1x garantido por partida, limpa projéteis próximos e dá 1,5s de i-frames.</summary>
	bool TryRevive()
	{
		if (RunState.ReviveUsed || MetaProgress.ReviveChance <= 0f || GD.Randf() >= MetaProgress.ReviveChance) return false;
		RunState.ReviveUsed = true;
		CurrentHp = MaxHp * MetaProgress.ReviveHpFraction;
		invulnTimer = 1.5f;
		float pulseRadius = 5.0f * Units.Px;
		EnemyProjectile.ClearInRadius(GlobalPosition, pulseRadius);
		GameFeel.PulseRing(this, GlobalPosition, pulseRadius, GameFeel.Gold, 0.35f);
		GameFeel.FloatingText(this, GlobalPosition + new Vector2(0f, -28f), "IMORTAL!", GameFeel.Gold);
		Flash(new Color(1f, 0.85f, 0.15f));
		EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
		return true;
	}

	public void Heal(float amount)
	{
		if (CurrentHp <= 0f) return;
		CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
		Flash(Colors.Green);
		AudioManager.Instance?.PlayHeal();
		EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
	}

	void Flash(Color c)
	{
		sprite.Modulate = c;
		flashTimer = 0.1f;
	}
}
