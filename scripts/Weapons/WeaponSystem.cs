using System.Collections.Generic;
using Godot;

/// <summary>
/// Armas do jogador (PDF, seção 4: até 2 slots simultâneos em run normal). Dois modos de mira
/// (AimSettings, alterna com T): automático ou manual. Teclas 1-2 e scroll alternam os slots.
/// </summary>
public partial class WeaponSystem : Node
{
    /// <summary>PDF, seção 4: o jogador carrega até 2 armas simultaneamente.</summary>
    public const int MaxSlots = 2;

    public static readonly string[] OfficialWeaponPaths =
    {
        "res://resources/weapons/PistolaNeon.tres",
        "res://resources/weapons/RevolverHighRoller.tres",
        "res://resources/weapons/EscopetaRoyalFlush.tres",
        "res://resources/weapons/M4Tatica.tres",
        "res://resources/weapons/AK47Cassino.tres",
        "res://resources/weapons/SMGViceCity.tres",
        "res://resources/weapons/LancaDados.tres",
        "res://resources/weapons/SniperVip.tres",
        "res://resources/weapons/BombaDePavio.tres",
        "res://resources/weapons/FichaMina.tres",
        "res://resources/weapons/CoquetelMolotov.tres",
        "res://resources/weapons/Boomerang.tres",
        "res://resources/weapons/MeleeArc.tres",
    };

    const string ProjectileSheetPath = "res://assets/GunsAssetPack/Gun_Sprite_Sheet/gun_sprite_sheet.png";
    // Únicos recortes de bala usados (alpha > 0), em coordenadas de textura.
    // Sprites ampliados: bala comum 9x5 em (0,14) e dourada 9x5 em (30,14).
    static readonly Rect2 BulletRect = new Rect2(0f, 14f, 9f, 5f);
    static readonly Rect2 GoldBulletRect = new Rect2(30f, 14f, 9f, 5f);

    const string LightShotPath = "res://assets/GunsAssetPack/sounds/tiro_metralhadora.wav";
    const string HeavyShotPath = "res://assets/GunsAssetPack/sounds/tiro_pistola.wav";
    const int FirePlayerCount = 4;
    const float ReloadSoundInterval = 2f;

    readonly Dictionary<WeaponData, AtlasTexture> projectileTextures = new Dictionary<WeaponData, AtlasTexture>();
    readonly List<AudioStreamPlayer> firePlayers = new List<AudioStreamPlayer>(FirePlayerCount);
    int nextFirePlayer;

    [Export] public Godot.Collections.Array<WeaponData> StartingWeapons { get; set; }
    [Export] public PackedScene ProjectileScene { get; set; }

    public readonly List<WeaponInstance> Weapons = new List<WeaponInstance>(8);

    [Signal] public delegate void WeaponsChangedEventHandler();
    /// <summary>Emitido somente após um disparo validado (munição consumida e projéteis criados).</summary>
    [Signal] public delegate void WeaponFiredEventHandler();

    public int Selected { get; private set; }

    bool sandboxMode;
    float quickDrawCooldown;
    OrbitingWeapon orbitingWeapon;

    /// <summary>Arma orbitante: única fonte de mira e ponto de saída do tiro.</summary>
    OrbitingWeapon GetOrbitingWeapon()
    {
        if (orbitingWeapon == null)
            orbitingWeapon = GetParent()?.GetNodeOrNull<OrbitingWeapon>("OrbitingWeapon");
        return orbitingWeapon;
    }

    /// <summary>Modo de teste: inventário completo, teclas 1-5/Q/E e tiro sem inimigo.</summary>
    public bool SandboxMode
    {
        get => sandboxMode;
        set
        {
            if (sandboxMode == value) return;
            sandboxMode = value;
            if (!sandboxMode) return;

            foreach (string path in OfficialWeaponPaths)
            {
                WeaponData data = GD.Load<WeaponData>(path);
                if (data != null && Find(data) == null) AddOrUpgrade(data, 1);
            }
        }
    }

    public override void _Ready()
    {
        // Pool fixo: tiros rápidos não cortam o som anterior e nenhum nó é vazado.
        for (int i = 0; i < FirePlayerCount; i++)
        {
            var player = new AudioStreamPlayer { Bus = AudioManager.SfxBus, VolumeDb = -6f };
            AddChild(player);
            firePlayers.Add(player);
        }

        if (RunState.SavedWeapons.Count > 0)
        {
            for (int i = 0; i < RunState.SavedWeapons.Count; i++)
            {
                var (path, level) = RunState.SavedWeapons[i];
                var data = GD.Load<WeaponData>(path);
                if (data != null) AddOrUpgrade(data, level);
            }
            if (Weapons.Count > 0)
            {
                Selected = Mathf.Clamp(RunState.SavedSelectedWeapon, 0, Weapons.Count - 1);
                EmitSignal(SignalName.WeaponsChanged);
                return;
            }
        }

        if (StartingWeapons == null) return;
        foreach (var w in StartingWeapons) AddOrUpgrade(w, 1);
    }

    public WeaponInstance Find(WeaponData data)
    {
        for (int i = 0; i < Weapons.Count; i++)
            if (Weapons[i].Data == data) return Weapons[i];
        return null;
    }

    /// <summary>True quando os 2 slots estão ocupados por outras armas e exige confirmação de substituição.</summary>
    public bool NeedsSlotReplacement(WeaponData data) =>
        !sandboxMode && data != null && Find(data) == null && Weapons.Count >= MaxSlots;

    /// <summary>
    /// Se já tem a arma: +levels (até Nv 10). Se há slot livre (ou sandbox): adiciona no próximo slot.
    /// Se os 2 slots estão cheios com outra arma: retorna false para a UI abrir substituição.
    /// </summary>
    public bool AddOrUpgrade(WeaponData data, int levels)
    {
        if (data == null) return false;
        var w = Find(data);
        if (w != null)
        {
            w.AddLevels(levels);
            CodexProgress.RecordWeapon(data);
            EmitSignal(SignalName.WeaponsChanged);
            return true;
        }

        if (!sandboxMode && Weapons.Count >= MaxSlots) return false;

        Weapons.Add(new WeaponInstance(data, levels, Weapons.Count));
        CodexProgress.RecordWeapon(data);
        EmitSignal(SignalName.WeaponsChanged);
        return true;
    }

    /// <summary>Piso mínimo de nível de arma nova por Ato: Ato 1 (F1–5) = 1, Ato 2 (F6–10) = 2, Ato 3 (F11–15) = 3.</summary>
    public static int ActFloorForStage(int stage) => stage <= 5 ? 1 : stage <= 10 ? 2 : 3;

    /// <summary>Nível inicial de arma nova (slot livre): PisoDoAto + (tier - 1), limitado a Nv 10.</summary>
    public static int NewWeaponLevel(int rolledTier, int stage = 1) =>
        Mathf.Clamp(ActFloorForStage(stage) + Mathf.Max(0, rolledTier - 1), 1, WeaponInstance.MaxLevel);

    /// <summary>
    /// Nível resultante ao substituir uma arma de <paramref name="oldLevel"/> por outra sorteada com <paramref name="rolledTier"/> (1x/2x/3x):
    /// calcula max(PisoDoAto + (tier - 1), ceil(oldLevel * 0,70) + (tier - 1)), limitado a Nv 10.
    /// </summary>
    public static int InheritedSwapLevel(int oldLevel, int rolledTier, int stage = 1)
    {
        int bonus = Mathf.Max(0, rolledTier - 1);
        int floorOption = ActFloorForStage(stage) + bonus;
        int inheritOption = Mathf.CeilToInt(Mathf.Max(0, oldLevel) * 0.70f) + bonus;
        return Mathf.Clamp(Mathf.Max(floorOption, inheritOption), 1, WeaponInstance.MaxLevel);
    }

    /// <summary>Substitui o slot escolhido (0 ou 1) pela nova arma, aplicando herança de 70% ou piso do Ato (o maior).</summary>
    public bool ReplaceSlot(int slotIndex, WeaponData data, int rolledLevels, bool inheritLevel = true, int stage = 1)
    {
        if (data == null || slotIndex < 0 || slotIndex >= Weapons.Count) return false;
        int finalLevel = inheritLevel
            ? InheritedSwapLevel(Weapons[slotIndex].Level, rolledLevels, stage)
            : Mathf.Clamp(rolledLevels, 1, WeaponInstance.MaxLevel);
        Weapons[slotIndex] = new WeaponInstance(data, finalLevel, slotIndex);
        Selected = slotIndex;
        CodexProgress.RecordWeapon(data);
        EmitSignal(SignalName.WeaponsChanged);
        return true;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
        if (Weapons.Count == 0) return;

        if (e.IsActionPressed("toggle_aim"))
        {
            AimSettings.Auto = !AimSettings.Auto;
            EmitSignal(SignalName.WeaponsChanged);
            return;
        }

        if (e.IsActionPressed("reload"))
        {
            if (GameManager.Instance.IsSandboxWeaponsPaused) return;
            var current = Weapons[Mathf.Clamp(Selected, 0, Weapons.Count - 1)];
            if (current.TryManualReload())
            {
                AudioManager.Instance?.PlayWeaponReload();
                EmitSignal(SignalName.WeaponsChanged);
            }
            return;
        }

        if (e is InputEventKey key && key.Pressed && !key.Echo)
        {
            int index = key.Keycode >= Key.Key1 && key.Keycode <= Key.Key9 ? (int)(key.Keycode - Key.Key1) : -1;
            if (index >= 0)
            {
                if (index < Weapons.Count) Select(index);
                return;
            }
            if (sandboxMode && (key.Keycode == Key.Q || key.Keycode == Key.E))
            {
                Cycle(key.Keycode == Key.E ? 1 : -1);
                return;
            }
        }

        // Scroll para cima = arma anterior, para baixo = próxima (bloqueado quando o cursor está sobre painéis roláveis do HUD).
        if (Weapons.Count <= 1) return;
        int step = e.IsActionPressed("weapon_next") ? 1 : e.IsActionPressed("weapon_prev") ? -1 : 0;
        if (step != 0)
        {
            if (HUD.Instance != null && HUD.Instance.IsPointerOverScrollUi()) return;
            Cycle(step);
        }
    }

    void Select(int index)
    {
        int next = Mathf.Clamp(index, 0, Weapons.Count - 1);
        bool switched = next != Selected;
        Selected = next;
        Weapons[Selected].ResetHolsterTimer();
        if (switched && RunState.Has(Passive.SaqueRapido) && quickDrawCooldown <= 0f && !Weapons[Selected].HasQuickDrawBuff)
        {
            Weapons[Selected].ActivateQuickDrawBuff();
            quickDrawCooldown = PassiveRules.QuickDrawBuffDuration + PassiveRules.QuickDrawBuffCooldown;
        }
        EmitSignal(SignalName.WeaponsChanged);
    }

    void Cycle(int step) => Select((Selected + step + Weapons.Count) % Weapons.Count);

    /// <summary>Recorte padrão por nome de arma quando o .tres não trouxe uma região válida.</summary>
    static Rect2 ResolveProjectileRegion(WeaponData d)
    {
        string name = d?.WeaponName ?? string.Empty;
        if (name.Contains("rev", System.StringComparison.OrdinalIgnoreCase)) return GoldBulletRect;
        // Escopeta usa a bala do Rifle (recorte 30,14,9,5) em leque.
        if (name.Contains("escopeta", System.StringComparison.OrdinalIgnoreCase)) return GoldBulletRect;
        if (name.Contains("ak", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("sniper", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("rifle", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("dados", System.StringComparison.OrdinalIgnoreCase)) return GoldBulletRect;
        return BulletRect; // Pistola, M4 e Machine Gun
    }

    /// <summary>Atlas da bala, cacheado por arma (os projéteis compartilham o mesmo resource).</summary>
    AtlasTexture GetProjectileTexture(WeaponData d)
    {
        if (projectileTextures.TryGetValue(d, out AtlasTexture cached)) return cached;

        Texture2D sheet = d.ProjectileSheet ?? GD.Load<Texture2D>(ProjectileSheetPath);
        Rect2 region = d.ProjectileRegion;
        if (sheet == null || region.Size.X <= 0f || region.Size.Y <= 0f ||
            region.Position.X < 0f || region.Position.Y < 0f ||
            region.Position.X + region.Size.X > sheet.GetWidth() ||
            region.Position.Y + region.Size.Y > sheet.GetHeight())
            region = ResolveProjectileRegion(d);

        var atlas = new AtlasTexture { Atlas = sheet, Region = region };
        projectileTextures[d] = atlas;
        return atlas;
    }

    /// <summary>Som padrão por nome de arma se o .tres vier sem FireSound.</summary>
    static AudioStream ResolveFireSound(WeaponData d)
    {
        string name = d?.WeaponName ?? string.Empty;
        // O clipe de metralhadora é curto/nitido (armas leves/automáticas); o de pistola tem cauda
        // mais longa e serve para as armas encorpadas com pitch mais grave.
        if (name.Contains("metralhadora", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("machine", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("smg", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("vice", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("m4", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("ak", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("pistola", System.StringComparison.OrdinalIgnoreCase))
            return GD.Load<AudioStream>(LightShotPath);
        return GD.Load<AudioStream>(HeavyShotPath);
    }

    /// <summary>Pitch padrão por nome de arma se o .tres vier sem FirePitchScale.</summary>
    static float ResolveFirePitch(WeaponData d)
    {
        string name = d?.WeaponName ?? string.Empty;
        if (name.Contains("sniper", System.StringComparison.OrdinalIgnoreCase)) return 0.72f;
        if (name.Contains("escopeta", System.StringComparison.OrdinalIgnoreCase)) return 0.82f;
        if (name.Contains("ak", System.StringComparison.OrdinalIgnoreCase)) return 0.86f;
        if (name.Contains("rifle", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("dados", System.StringComparison.OrdinalIgnoreCase)) return 0.88f;
        if (name.Contains("rev", System.StringComparison.OrdinalIgnoreCase)) return 0.92f;
        if (name.Contains("m4", System.StringComparison.OrdinalIgnoreCase)) return 1.12f;
        if (name.Contains("metralhadora", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("machine", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("smg", System.StringComparison.OrdinalIgnoreCase)) return 1.06f;
        return 1.0f;
    }

    /// <summary>Próximo player livre do pool, com leve variação de pitch.</summary>
    void PlayFireSound(WeaponData d)
    {
        if (firePlayers.Count == 0) return;
        AudioStream stream = d.FireSound ?? ResolveFireSound(d);
        if (stream == null) return;

        AudioStreamPlayer player = null;
        for (int i = 0; i < firePlayers.Count; i++)
        {
            var candidate = firePlayers[(nextFirePlayer + i) % firePlayers.Count];
            if (candidate.Playing) continue;
            player = candidate;
            nextFirePlayer = (nextFirePlayer + i + 1) % firePlayers.Count;
            break;
        }
        if (player == null)
        {
            player = firePlayers[nextFirePlayer];
            nextFirePlayer = (nextFirePlayer + 1) % firePlayers.Count;
        }

        float pitch = d.FirePitchScale > 0f ? d.FirePitchScale : ResolveFirePitch(d);
        player.Stream = stream;
        player.PitchScale = Mathf.Clamp(pitch + (float)GD.RandRange(-0.04, 0.04), 0.05f, 4f);
        player.Play();
    }

    public override void _Process(double delta)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxWeaponsPaused) return;
        if (Weapons.Count == 0) return;

        float dt = (float)delta;
        if (quickDrawCooldown > 0f) quickDrawCooldown = Mathf.Max(0f, quickDrawCooldown - dt);
        int selectedIdx = Mathf.Clamp(Selected, 0, Weapons.Count - 1);

        // Saque Rápido (passiva #6): recarrega automaticamente a arma guardada após 2s fora da mão.
        bool quickDraw = RunState.Has(Passive.SaqueRapido);
        bool quickReloaded = false;
        for (int i = 0; i < Weapons.Count; i++)
        {
            if (i == selectedIdx) continue;
            if (Weapons[i].TickInactive(dt, quickDraw)) quickReloaded = true;
        }
        if (quickReloaded)
        {
            AudioManager.Instance?.PlayWeaponReload();
            EmitSignal(SignalName.WeaponsChanged);
        }

        // Tick continua avançando o cooldown/recarga mesmo sem gatilho.
        var w = Weapons[selectedIdx];
        bool trigger = AimSettings.Auto
            ? TryGetAutoAim(out _)
            : Input.IsMouseButtonPressed(MouseButton.Left) && !IsPointerOverUi();
        float reloadBefore = ReloadElapsed(w);
        bool fired = w.Tick(dt, trigger);
        // Recarga longa: o som repete a cada intervalo completado enquanto ela durar.
        if (w.IsReloading && Mathf.FloorToInt(ReloadElapsed(w) / ReloadSoundInterval) > Mathf.FloorToInt(reloadBefore / ReloadSoundInterval))
            AudioManager.Instance?.PlayWeaponReload();
        if (!fired) return;

        // Disparo confirmado: munição consumida e projéteis instanciados.
        Fire(w);
        if (w.IsReloading) AudioManager.Instance?.PlayWeaponReload(); // o último tiro do pente inicia a recarga
        EmitSignal(SignalName.WeaponFired);
    }

    bool IsPointerOverUi()
    {
        if (HUD.Instance != null && IsInstanceValid(HUD.Instance))
            return HUD.Instance.IsPointerOverInteractiveUi();
        if (EnemySandboxUI.IsPointerOverUi()) return true;
        var hovered = GetViewport()?.GuiGetHoveredControl();
        return hovered != null && hovered.Visible && hovered.MouseFilter != Control.MouseFilterEnum.Ignore;
    }

    static float ReloadElapsed(WeaponInstance w) =>
        w.IsReloading ? w.ReloadProgress * w.ReloadDuration : 0f;

    /// <summary>
    /// Alvo da mira automática: inimigo mais próximo dentro do alcance da arma selecionada e sem
    /// obstáculo no caminho do tiro. Calculado uma vez por frame (arma e disparo consultam).
    /// </summary>
    public bool TryGetAutoAim(out Vector2 target)
    {
        ulong frame = Engine.GetProcessFrames();
        if (frame != autoTargetFrame || (autoTarget != null && (!IsInstanceValid(autoTarget) || autoTarget.IsDead)))
        {
            autoTargetFrame = frame;
            autoTarget = FindAutoTarget();
        }
        bool valid = autoTarget != null && IsInstanceValid(autoTarget) && !autoTarget.IsDead;
        target = valid ? autoTarget.GlobalPosition : Vector2.Zero;
        return valid;
    }

    Enemy FindAutoTarget()
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || Weapons.Count == 0) return null;
        var d = Weapons[Mathf.Clamp(Selected, 0, Weapons.Count - 1)].Data;
        float range = Mathf.Min(d.Range * Units.Px, d.ProjectileSpeed * d.ProjectileLifetime);
        Vector2 from = ((Node2D)GetParent()).GlobalPosition;
        var arena = Arena.Instance;

        Enemy best = null;
        float bestSq = range * range;
        foreach (var e in spawner.Active)
        {
            if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
            float sq = (e.GlobalPosition - from).LengthSquared();
            if (sq >= bestSq) continue;
            if (arena != null && !arena.ShotClear(from, e.GlobalPosition)) continue;
            // #110: Mine não mira inimigo com mina próxima (1.2u).
            if (d.Behavior == WeaponData.WeaponBehavior.Mine && Mine.HasMineNear(e.GlobalPosition, 1.2f * Units.Px))
                continue;
            bestSq = sq;
            best = e;
        }
        return best;
    }

    void Fire(WeaponInstance w)
    {
        var d = w.Data;

        // #110: comportamentos não-balísticos (ExplosiveLob, Mine, HazardLob)
        if (d.Behavior == WeaponData.WeaponBehavior.ExplosiveLob || d.Behavior == WeaponData.WeaponBehavior.HazardLob)
        {
            FireLob(w, leavePuddle: d.Behavior == WeaponData.WeaponBehavior.HazardLob);
            return;
        }
        if (d.Behavior == WeaponData.WeaponBehavior.Mine)
        {
            FireMine(w);
            return;
        }
        // #111: retorno e melee (Boomerang, MeleeArc)
        if (d.Behavior == WeaponData.WeaponBehavior.Boomerang)
        {
            FireBoomerang(w);
            return;
        }
        if (d.Behavior == WeaponData.WeaponBehavior.MeleeArc)
        {
            FireMeleeArc(w);
            return;
        }

        if (ProjectileScene == null) return;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        // Posição e direção vêm exclusivamente da arma orbitante (já atualizadas no frame atual).
        bool muzzleBlocked = false;
        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out muzzleBlocked) : player.GlobalPosition;
        if (!muzzleBlocked && Arena.Instance != null && Projectile.TrySweepSolid(Arena.Instance, player.GlobalPosition, muzzle, out Vector2 clampedMuzzle))
        {
            muzzle = clampedMuzzle;
            muzzleBlocked = true;
        }
        Vector2 baseDir = orbiting != null
            ? orbiting.GetAimDirection()
            : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        int n = Mathf.Max(1, d.ProjectilesPerShot);
        // Calibre Pesado (+1 perfuração) e 777 Crítico (20% chance de 2x dano).
        int pierce = d.PierceCount + PassiveRules.ExtraPierce(RunState.Has(Passive.CalibrePesado));
        float critChance = (RunState.Has(Passive.Critico777) ? PassiveRules.CritChance : 0f) + RunState.DrinkCritChance;

        for (int i = 0; i < n; i++)
        {
            bool isCrit = critChance > 0f && RunState.Rng.NextDouble() < critChance;
            // Fórmula aditiva (PDF, seção 4): DanoBase × (1 + BônusNível + Arsenal + MelhoriasDano + BebidaDano + SaqueRápido) × Crítico.
            float extraBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);
            float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f);

            // Leque uniforme para múltiplos projéteis; dispersão leve quando arma de tiro único tem SpreadAngle > 0.
            float offset;
            if (n > 1)
                offset = Mathf.DegToRad(d.SpreadAngle) * ((float)i / (n - 1) - 0.5f);
            else if (d.SpreadAngle > 0f)
                offset = Mathf.DegToRad((float)GD.RandRange(-d.SpreadAngle * 0.5, d.SpreadAngle * 0.5));
            else
                offset = 0f;

            var v = baseDir.Rotated(offset) * d.ProjectileSpeed; // ProjectileSpeed já é px/s
            var p = ProjectileScene.Instantiate<Projectile>();
            GetTree().CurrentScene.AddChild(p);
            // Passa player.GlobalPosition como origem da varredura inicial para acertar inimigos colados ao jogador (queima-roupa)
            // sem atravessar obstáculos sólidos entre o jogador e a ponta do cano.
            p.Launch(muzzle, v, damage, d.ProjectileLifetime, GetProjectileTexture(d), d.ProjectileScale, pierce, isCrit, sweepOrigin: player.GlobalPosition, blockedBySolid: muzzleBlocked, nativePierce: d.PierceCount);
        }
        PlayFireSound(d);
    }

    #region #110 — Comportamentos explosivos/área

    /// <summary>Arremesso em parábola (ExplosiveLob / HazardLob): detona em área ao atingir inimigo, sólido ou alcance.</summary>
    void FireLob(WeaponInstance w, bool leavePuddle)
    {
        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out bool _) : player.GlobalPosition;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        // Alvo: mira automática (exige ShotClear) ou direção manual × alcance.
        Vector2 target;
        if (AimSettings.Auto && TryGetAutoAim(out Vector2 autoTarget))
        {
            var arena = Arena.Instance;
            if (arena != null && !arena.ShotClear(muzzle, autoTarget)) return;
            target = autoTarget;
        }
        else
        {
            target = muzzle + baseDir * d.Range * Units.Px;
        }

        // Parábola: position(t) = start + v*t + 0.5*g*t², g para baixo (Y+).
        // Para chegar em target no tempo t: v = (target - start - 0.5*g*t²) / t
        const float Gravity = 900f; // px/s²
        float flightTime = 0.75f;
        Vector2 g = new Vector2(0f, Gravity);
        Vector2 displacement = target - muzzle;
        Vector2 velocity = (displacement - 0.5f * g * flightTime * flightTime) / flightTime;

        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, 0f);

        var lob = new LobProjectile();
        GetTree().CurrentScene.AddChild(lob);
        lob.Launch(muzzle, velocity, damage, d.BlastRadius, flightTime, leavePuddle,
            d.PuddleRadius, d.PuddleDuration, d.PuddleDPS, d.PuddleTickInterval);

        PlayFireSound(d);
    }

    /// <summary>Arremesso de ficha-mina (Mine): viaja até o alcance parando em sólidos, vira mina armada no solo.</summary>
    void FireMine(WeaponInstance w)
    {
        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out bool _) : player.GlobalPosition;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        float throwRange = d.Range * Units.Px;
        Vector2 end = muzzle + baseDir * throwRange;

        // Para em sólidos (Colisão Única).
        var arena = Arena.Instance;
        Vector2 landPos = end;
        if (arena != null && Projectile.TrySweepSolid(arena, muzzle, end, out Vector2 freePoint))
            landPos = freePoint;

        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, 0f);
        var mine = new Mine();
        GetTree().CurrentScene.AddChild(mine);
        mine.Setup(landPos, damage, d.BlastRadius, d.MineTriggerRadius, d.MineSlowDuration);

        PlayFireSound(d);
    }

    #endregion

    #region #111 — Bolsa VIP (Boomerang) e Cassetete Tático (MeleeArc)

    /// <summary>Bolsa em voo desta arma (1 por vez; null quando livre).</summary>
    Projectile activeBoomerang;
    /// <summary>Cooldown interno do corta-projéteis do Cassetete Tático (0.45s).</summary>
    float projectileCutCooldown;

    /// <summary>
    /// #111 — Bolsa VIP (Boomerang): 22 de ida + 22 de volta, alcance 9.5u, inverte imediatamente ao tocar
    /// obstáculo sólido, 1 bolsa em voo por vez (timeout seguro 1.6s). Balas no Pente converte em +10% vel/alcance.
    /// </summary>
    void FireBoomerang(WeaponInstance w)
    {
        // Trava de 1 bolsa em voo por vez.
        if (activeBoomerang != null && IsInstanceValid(activeBoomerang))
        {
            activeBoomerang.StartBoomerangReturn(); // já em voo: antecipa a volta
            return;
        }
        activeBoomerang = null;
        if (ProjectileScene == null) return;

        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out bool _) : player.GlobalPosition;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        // Balas no Pente (melhoria do Caça-níquel de Melhorias) converte em +10% vel/alcance por bala extra.
        float magBonus = Mathf.Max(0f, w.MagazineSize - d.BaseMagazine) * d.BoomerangBonusPerMagazine;
        float speed = d.ProjectileSpeed * (1f + magBonus);
        float rangePx = d.Range * Units.Px * (1f + magBonus);

        bool isCrit = RunState.Has(Passive.Critico777) && RunState.Rng.NextDouble() < PassiveRules.CritChance;
        float extraBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);
        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f);
        int pierce = d.PierceCount + PassiveRules.ExtraPierce(RunState.Has(Passive.CalibrePesado));

        var p = ProjectileScene.Instantiate<Projectile>();
        GetTree().CurrentScene.AddChild(p);
        p.LaunchBoomerang(muzzle, baseDir * speed, damage, d.ProjectileLifetime, GetProjectileTexture(d),
            d.ProjectileScale, rangePx, pierce, isCrit, player, sweepOrigin: player.GlobalPosition);
        activeBoomerang = p;

        PlayFireSound(d);
    }

    /// <summary>
    /// #111 — Cassetete Tático (MeleeArc): dano 29, cone frontal 115°→151° (+4°/nv), alcance 3.1u→3.82u (+0.08u/nv),
    /// checagem ShotClear (não atravessa sólidos), empurrão firme e corta-projéteis no arco (cooldown 0.45s).
    /// O Fôlego (4 golpes + pausa 1.25s) é gerido pelo pente/recarga da arma.
    /// </summary>
    void FireMeleeArc(WeaponInstance w)
    {
        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        Vector2 origin = player.GlobalPosition;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - origin;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        float rangePx = d.MeleeRangeAt(w.Level) * Units.Px;
        float halfAngle = Mathf.DegToRad(d.ArcAngleAt(w.Level)) * 0.5f;

        bool isCrit = RunState.Has(Passive.Critico777) && RunState.Rng.NextDouble() < PassiveRules.CritChance;
        float extraBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);
        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f);

        var spawner = EnemySpawner.Instance;
        var arena = Arena.Instance;
        if (spawner != null)
        {
            for (int i = 0; i < spawner.GetChildCount(); i++)
            {
                if (spawner.GetChild(i) is not Enemy enemy || enemy.ActiveIndex < 0 || enemy.IsDead) continue;

                Vector2 toEnemy = enemy.GlobalPosition - origin;
                if (toEnemy.LengthSquared() > rangePx * rangePx) continue;

                // Cone frontal: ângulo entre a mira e o inimigo dentro da metade do arco.
                float angle = Mathf.Abs(baseDir.AngleTo(toEnemy));
                if (angle > halfAngle) continue;

                // ShotClear (Colisão Única): golpe não atravessa sólidos.
                if (arena != null && !arena.ShotClear(origin, enemy.GlobalPosition)) continue;

                float applied = enemy.TakeDamage(damage, isCrit: isCrit);
                if (applied > 0f)
                {
                    if (isCrit)
                    {
                        GameFeel.CritBurst(this, enemy.GlobalPosition);
                        GameFeel.Shake(4f, 0.1f);
                    }
                    // Empurrão firme (respeita Paus/Bosses via ApplyKnockback).
                    enemy.ApplyKnockback(toEnemy.Normalized(), d.MeleePushSpeedPx, ignoreMass: true);
                    if (IsInstanceValid(enemy) && !enemy.IsDead)
                    {
                        if (RunState.Has(Passive.GeloNoCopo)) enemy.ApplySlow();
                        if (RunState.Has(Passive.MaoQuente)) enemy.ApplyBurn(applied);
                    }
                }
            }
        }

        // Corta-projéteis: destrói projéteis inimigos dentro do arco com cooldown interno.
        if (projectileCutCooldown <= 0f)
        {
            bool cutAny = false;
            foreach (Node child in GetTree().CurrentScene.GetChildren())
            {
                if (child is not EnemyProjectile ep || !IsInstanceValid(ep)) continue;
                Vector2 toProj = ep.GlobalPosition - origin;
                if (toProj.LengthSquared() > rangePx * rangePx) continue;
                if (Mathf.Abs(baseDir.AngleTo(toProj)) > halfAngle) continue;
                ep.QueueFree();
                cutAny = true;
            }
            if (cutAny) projectileCutCooldown = d.ProjectileCutCooldown;
        }

        PlayFireSound(d);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Resfria o corta-projéteis e limpa a referência da bolsa quando ela é liberada.
        if (projectileCutCooldown > 0f) projectileCutCooldown = Mathf.Max(0f, projectileCutCooldown - (float)delta);
        if (activeBoomerang != null && !IsInstanceValid(activeBoomerang)) activeBoomerang = null;
    }

    /// <summary>#111: Fôlego atual do Cassetete Tático para o HUD (golpes restantes / total).</summary>
    public (int current, int max) GetStamina(WeaponInstance w)
    {
        if (w == null || w.Data.Behavior != WeaponData.WeaponBehavior.MeleeArc) return (0, 0);
        return (w.Ammo, w.MagazineSize);
    }

    #endregion

    Enemy autoTarget;
    ulong autoTargetFrame = ulong.MaxValue;
}
