using System.Collections.Generic;
using Godot;

/// <summary>
/// Inimigo animado: persegue o jogador via RigidBody2D (usando FlowField na arena e flanqueamento na Ficha),
/// com suporte a variante Dourada, divisão "Troco" (Fichona), explosão + poça (Garrafa de Champanhe)
/// e status/knockback das Passivas da Roleta (#21).
/// </summary>
public partial class Enemy : RigidBody2D
{
    public EnemyData Data { get; private set; }
    /// <summary>Raio em pixels.</summary>
    public float Radius { get; private set; }

    /// <summary>Naipes e bosses: decide movimento e ataques. Null = perseguição padrão.</summary>
    public EnemyBrain Brain { get; private set; }
    public float Hp => hp;
    public float MaxHp { get; private set; }
    public float DamageMultiplier => damageMultiplierUsed;
    public float HpMultiplier => hpMultiplierUsed;
    /// <summary>Velocidade de movimento (u/s) já com escala da fase e lentidão do Gelo no Copo / Criometralhadora.</summary>
    public float MoveSpeed => Data.MoveSpeed * speedMultiplierUsed * EffectiveSlowMultiplier();
    float speedMultiplierUsed = 1f;
    public bool IsDead => dead;
    public bool IsSlowed => slowTimer > 0f || cryoBossSlowTimer > 0f;
    public bool IsBurning => burn.IsActive;
    public float BurnRemainingDamage => burn.RemainingDamage;
    public bool IsFrozen => freezeTimer > 0f;
    public bool IsFreezeImmune => freezeImmunityTimer > 0f;
    public int CryoStacks => cryoStacks;
    public bool IsHouseMarked => houseMarkTimer > 0f;
    public AnimatedSprite2D Sprite => sprite;

    float EffectiveSlowMultiplier()
    {
        if (Data != null && Data.IsBoss && cryoBossSlowTimer > 0f)
            return WeaponEvolutionCatalog.CryoBossSlowMultiplier;
        return slowTimer > 0f ? PassiveRules.SlowSpeedMultiplierFor(Data != null && Data.IsBoss) : 1f;
    }

    /// <summary>Índice na lista ativa do EnemySpawner (remoção O(1) por swap).</summary>
    public int ActiveIndex = -1;

    /// <summary>Peso do afastamento entre vizinhos (evita a horda virar fila única ou se empilhar em corredores).</summary>
    const float SeparationWeight = 0.85f;
    /// <summary>Quão rápido a velocidade alcança a desejada (1/s): dá inércia sem perder resposta.</summary>
    const float Steering = 12f;
    /// <summary>Unidades: além desta distância o flanqueador mira o ponto ao redor do jogador.</summary>
    const float FlankRange = 5f;
    const float FlankRadius = 3f;
    const float StuckCheckInterval = 0.30f;
    const float StuckMinMovePx = 8f;
    const float UnstuckSlideDuration = 0.40f;

    AnimatedSprite2D sprite;
    CollisionShape2D shape;
    EnemyHpBarOverlay hpBarOverlay;
    Vector2 baseSpriteScale = Vector2.One;
    public float HpBarTopOffset { get; private set; } = 36f;
    string currentAnim, overrideAnim;
    float hp, hpMultiplierUsed = 1f, damageMultiplierUsed = 1f, contactTimer, flashTimer, flankAngle, fuseTimer, overrideAnimTimer;
    float slowTimer, statusVisualTimer, allInKnockbackCooldown;
    int cryoStacks;
    float freezeTimer, freezeImmunityTimer, cryoBossSlowTimer, houseMarkTimer;
    float stuckTimer, unstuckTimer, unstuckSign = 1f;
    Vector2 stuckOrigin;
    bool contactWarnActive;
    float contactWarnAngle;
    PassiveRules.BurnState burn;
    Vector2 knockbackVelocity;
    Vector2 entry;
    bool entering, fusing, dead;
    int plannedSplitCount = -1;
    bool splitPrecounted;

    public override void _Ready()
    {
        sprite = GetNode<AnimatedSprite2D>("Sprite");
        shape = GetNode<CollisionShape2D>("Shape");
        hpBarOverlay = new EnemyHpBarOverlay(this) { ZIndex = 20, ZAsRelative = false };
        AddChild(hpBarOverlay);
    }

    /// <summary>Chamar depois de AddChild (precisa dos nós filhos).</summary>
    public void Init(EnemyData data, float hpMultiplier, float damageMultiplier = 1f)
    {
        Data = data;
        hpMultiplierUsed = hpMultiplier;
        damageMultiplierUsed = Mathf.Max(0.1f, damageMultiplier);
        hp = data.FixedHp ? data.MaxHp : data.MaxHp * hpMultiplier;
        speedMultiplierUsed = HordeDirector.Instance?.EnemySpeedMultiplier ?? 1f;
        MaxHp = hp;
        Mass = data.Mass;
        dead = false;
        fusing = false;
        plannedSplitCount = -1;
        splitPrecounted = false;
        fuseTimer = 0f;
        contactTimer = 0f;
        flashTimer = 0f;
        currentAnim = null;
        overrideAnim = null;
        overrideAnimTimer = 0f;
        slowTimer = 0f;
        allInKnockbackCooldown = 0f;
        statusVisualTimer = 0f;
        cryoStacks = 0;
        freezeTimer = 0f;
        freezeImmunityTimer = 0f;
        cryoBossSlowTimer = 0f;
        houseMarkTimer = 0f;
        stuckTimer = 0f;
        unstuckTimer = 0f;
        unstuckSign = GD.Randf() < 0.5f ? -1f : 1f;
        stuckOrigin = GlobalPosition;
        contactWarnActive = false;
        burn.Clear();
        knockbackVelocity = Vector2.Zero;

        CollisionLayer = 4;
        CollisionMask = 7;
        SetPhysicsProcess(true);
        if (shape != null) shape.Disabled = false;

        var frames = data.GetOrBuildFrames();
        sprite.SpriteFrames = frames;
        float frameW = Mathf.Max(1, data.FrameSize);
        if (data.ChaseSheet == null && data.IdleSheet == null && data.Sprite != null)
            frameW = Mathf.Max(1, data.Sprite.GetWidth());

        float s = data.SpriteScale > 0f ? data.SpriteScale : (Units.Px * data.Scale / frameW);
        baseSpriteScale = Vector2.One * s;
        sprite.Scale = baseSpriteScale;
        sprite.Modulate = data.Color;
        sprite.FlipH = false;

        string initialAnim = frames.HasAnimation("chase") ? "chase" : (frames.HasAnimation("idle") ? "idle" : "");
        if (initialAnim.Length > 0)
        {
            PlayAnim(initialAnim);
            int count = frames.GetFrameCount(initialAnim);
            if (count > 1) sprite.Frame = GD.RandRange(0, count - 1);
        }

        ZIndex = data.IsBoss ? 2 : 1;
        Radius = data.Scale * 0.5f * Units.Px;
        float frameH = data.FrameHeight > 0 ? data.FrameHeight : frameW;
        float visualHalfH = frameH * s * 0.5f;
        HpBarTopOffset = Mathf.Max(Radius, visualHalfH) + (data.IsGolden ? 14f : 11f);
        shape.Shape = new CircleShape2D { Radius = Radius }; // um shape por inimigo: o raio varia com o tipo
        flankAngle = GD.Randf() * Mathf.Tau;
        entering = false;
        sprite.Offset = Vector2.Zero;
        Brain = EnemyBrain.Create(data.Behavior);
        Brain?.Attach(this);
        QueueRedraw();
        hpBarOverlay?.QueueRedraw();
    }

    void PlayAnim(string name)
    {
        if (currentAnim == name || sprite?.SpriteFrames == null || !sprite.SpriteFrames.HasAnimation(name)) return;
        currentAnim = name;
        sprite.Play(name);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (dead) return;
        var player = PlayerController.Instance;
        if (player == null || (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)) return;
        if (GameManager.Instance != null && GameManager.Instance.IsSandboxEnemiesPaused)
        {
            LinearVelocity = Vector2.Zero;
            return;
        }
        float dt = (float)delta;

        if (freezeTimer > 0f)
        {
            LinearVelocity = Vector2.Zero;
            knockbackVelocity = Vector2.Zero;
            contactWarnActive = false;
            return;
        }

        Vector2 pos = GlobalPosition;
        Vector2 toPlayer = player.GlobalPosition - pos;

        if (fusing)
        {
            LinearVelocity = LinearVelocity.Lerp(Vector2.Zero, Mathf.Min(1f, 18f * dt));
            fuseTimer -= dt;
            QueueRedraw();
            if (fuseTimer <= 0f) ResolveDeath(killedByPlayer: false);
            return;
        }

        if (!entering && Data.Explodes)
        {
            float triggerDist = Radius + player.RadiusPx + Data.ExplosionTriggerRange * Units.Px;
            if (toPlayer.LengthSquared() <= triggerDist * triggerDist)
            {
                fusing = true;
                fuseTimer = Mathf.Max(0.05f, Data.ExplosionFuse);
                PlayAnim(sprite.SpriteFrames.HasAnimation("idle") ? "idle" : "chase");
                QueueRedraw();
                return;
            }
        }

        Vector2 desired;
        if (entering) desired = WithSeparation(EnterDirection(pos), MoveSpeed);
        else if (Brain != null) desired = Brain.Think(dt, toPlayer);
        else desired = WithSeparation(ChaseDirection(pos, player.GlobalPosition, toPlayer), MoveSpeed);

        bool snap = !entering && Brain != null && Brain.SnapVelocity;
        if (!snap && desired.LengthSquared() > 400f)
            desired = ApplyCornerUnstuck(dt, pos, desired, toPlayer);
        else
        {
            stuckTimer = 0f;
            stuckOrigin = pos;
        }

        Vector2 baseVel = snap ? desired : LinearVelocity.Lerp(desired, Mathf.Min(1f, Steering * dt));
        if (knockbackVelocity.LengthSquared() > 1f)
        {
            LinearVelocity = baseVel + knockbackVelocity;
            knockbackVelocity = knockbackVelocity.Lerp(Vector2.Zero, Mathf.Min(1f, 14f * dt));
        }
        else
        {
            knockbackVelocity = Vector2.Zero;
            LinearVelocity = baseVel;
        }

        if (attackTimer > 0f) attackTimer -= dt;
        if (overrideAnimTimer > 0f) overrideAnimTimer -= dt;
        bool facingPlayer = Brain != null && Brain.FacePlayer;
        Vector2 look = facingPlayer ? toPlayer : LinearVelocity;
        if (overrideAnimTimer > 0f && !string.IsNullOrEmpty(overrideAnim) && sprite.SpriteFrames.HasAnimation(overrideAnim))
        {
            PlayAnim(overrideAnim);
        }
        else if (LinearVelocity.LengthSquared() > 16f || facingPlayer)
        {
            bool back = sprite.SpriteFrames.HasAnimation("chase_back") && look.Y < 0f && Mathf.Abs(look.Y) > Mathf.Abs(look.X);
            if (attackTimer > 0f && sprite.SpriteFrames.HasAnimation("attack"))
                PlayAnim(back && sprite.SpriteFrames.HasAnimation("attack_back") ? "attack_back" : "attack");
            else PlayAnim(back ? "chase_back" : "chase");
        }
        else if (sprite.SpriteFrames.HasAnimation("idle")) PlayAnim("idle");

        if ((Brain == null || Brain.AllowFlipH) && Mathf.Abs(look.X) > 12f) sprite.FlipH = look.X < 0f;

        if (Brain != null && Brain.NeedsRedraw) QueueRedraw();

        bool warnNow = false;
        if (!Data.Explodes && (Brain == null || Brain.ContactDamage))
        {
            contactTimer -= dt;
            float reach = Radius + player.RadiusPx + 0.1f * Units.Px;
            const float ContactWarnTime = 0.14f;
            bool inReach = toPlayer.LengthSquared() <= reach * reach;
            if (contactTimer <= ContactWarnTime && contactTimer > 0f && inReach)
            {
                warnNow = true;
                contactWarnAngle = toPlayer.Angle();
            }
            if (contactTimer <= 0f && inReach)
            {
                player.TakeDamage(Data.ContactDamage * damageMultiplierUsed * (Brain?.ContactScale ?? 1f), isContact: true);
                contactTimer = Data.ContactCooldown;
            }
        }
        if (warnNow || contactWarnActive)
        {
            contactWarnActive = warnNow;
            QueueRedraw();
        }
    }

    /// <summary>
    /// Deslize tangencial leve quando o inimigo tenta andar mas fica preso em quina de obstáculo (#29).
    /// </summary>
    Vector2 ApplyCornerUnstuck(float dt, Vector2 pos, Vector2 desired, Vector2 toPlayer)
    {
        float nearPlayer = Radius + 1.1f * Units.Px;
        if (toPlayer.LengthSquared() <= nearPlayer * nearPlayer)
        {
            stuckTimer = 0f;
            unstuckTimer = 0f;
            stuckOrigin = pos;
            return desired;
        }

        if (unstuckTimer > 0f)
        {
            unstuckTimer -= dt;
            Vector2 dir = desired.Normalized();
            Vector2 slide = (dir * 0.45f + dir.Orthogonal() * unstuckSign * 0.89f).Normalized();
            return slide * desired.Length();
        }

        stuckTimer += dt;
        if (stuckTimer < StuckCheckInterval) return desired;

        stuckTimer = 0f;
        float movedSq = (pos - stuckOrigin).LengthSquared();
        stuckOrigin = pos;
        if (movedSq >= StuckMinMovePx * StuckMinMovePx) return desired;

        // Escolhe o lado tangencial livre de obstáculo para contornar a quina.
        Vector2 forward = desired.Normalized();
        var arena = Arena.Instance;
        if (arena != null)
        {
            float probe = Radius + 0.6f * Units.Px;
            bool posBlocked = arena.IsSolid(pos + forward.Orthogonal() * probe);
            bool negBlocked = arena.IsSolid(pos - forward.Orthogonal() * probe);
            if (posBlocked && !negBlocked) unstuckSign = -1f;
            else if (negBlocked && !posBlocked) unstuckSign = 1f;
            else unstuckSign = -unstuckSign;
        }
        else unstuckSign = -unstuckSign;

        unstuckTimer = UnstuckSlideDuration;
        return (forward * 0.45f + forward.Orthogonal() * unstuckSign * 0.89f).Normalized() * desired.Length();
    }

    /// <summary>Direção (normalizada ou zero) somada ao afastamento dos vizinhos, virada em velocidade px/s.</summary>
    public Vector2 WithSeparation(Vector2 dir, float speedUnits)
    {
        Vector2 sep = EnemySpawner.Instance != null ? EnemySpawner.Instance.Separation(this) : Vector2.Zero;
        if (sep.LengthSquared() > 0.0001f && Arena.Instance != null)
        {
            // Evita que a separação empurre o inimigo contra paredes/quinas em corredores estreitos.
            float probe = Radius + 0.35f * Units.Px;
            if (Arena.Instance.IsSolid(GlobalPosition + sep.Normalized() * probe))
                sep *= 0.25f;
        }
        dir += sep * SeparationWeight;
        return dir.LengthSquared() > 0.0001f ? dir.Normalized() * speedUnits * Units.Px : Vector2.Zero;
    }

    /// <summary>Velocidade (px/s) indo até <paramref name="target"/> contornando obstáculos da arena.</summary>
    public Vector2 SteerTo(Vector2 target, float speedUnits)
    {
        var arena = Arena.Instance;
        Vector2 delta = target - GlobalPosition;
        Vector2 dir = arena == null
            ? (delta.LengthSquared() > 1e-6f ? delta.Normalized() : Vector2.Zero)
            : arena.Steer(GlobalPosition, target);
        return WithSeparation(dir, speedUnits);
    }

    /// <summary>Move o corpo físico na hora (teleporte / pulo de boss).</summary>
    public void Teleport(Vector2 pos)
    {
        PhysicsServer2D.BodySetState(GetRid(), PhysicsServer2D.BodyState.Transform, new Transform2D(0f, pos));
        GlobalPosition = pos;
    }

    /// <summary>Liga/desliga a colisão (usado por bosses em salto para passar sobre obstáculos).</summary>
    public void SetSolid(bool solid)
    {
        CollisionLayer = solid ? 4u : 0u;
        CollisionMask = solid ? 7u : 0u;
    }

    float attackTimer;

    /// <summary>Toca a animação de ataque (se houver) por alguns instantes.</summary>
    public void PlayAttack(float seconds = 0.35f) => attackTimer = seconds;

    /// <summary>Toca uma animação nomeada (ex.: habilidades de boss) por <paramref name="seconds"/>.</summary>
    public void PlaySpecialAnim(string name, float seconds)
    {
        if (sprite?.SpriteFrames == null || !sprite.SpriteFrames.HasAnimation(name)) return;
        overrideAnim = name;
        overrideAnimTimer = seconds;
        currentAnim = name;
        sprite.Frame = 0;
        sprite.Play(name);
    }

    /// <summary>Define a quantidade pré-sorteada de filhos do "Troco" (Fichona), já somada no total da fase.</summary>
    public void SetPlannedSplit(int count, bool precountedInTotal)
    {
        plannedSplitCount = Mathf.Max(0, count);
        splitPrecounted = precountedInTotal;
    }

    /// <summary>Morte silenciosa sem recompensa, sem explosão e sem divisão "Troco" (limpeza de arena/encerrar fase).</summary>
    public void Kill() => ResolveDeath(killedByPlayer: false, explode: false, allowSplit: false, allowGuaranteedDrop: false);

    /// <summary>Modo Sandbox (#23): ajusta o HP atual para testar transições de Trava de Fase e Fúria.</summary>
    public void SetHpForDebug(float newHp)
    {
        if (dead) return;
        hp = Mathf.Clamp(newHp, 1f, MaxHp);
    }

    /// <summary>Ao sair de uma porta, anda até este ponto antes de perseguir (não fica preso no batente).</summary>
    public void SetEntry(Vector2 worldPos)
    {
        entry = worldPos;
        entering = true;
    }

    Vector2 EnterDirection(Vector2 pos)
    {
        Vector2 d = entry - pos;
        float arrive = 0.3f * Units.Px;
        if (d.LengthSquared() <= arrive * arrive) entering = false;
        return d.Normalized();
    }

    /// <summary>
    /// Flanqueadores longe do jogador miram um ponto ao redor dele (cada um no seu ângulo) para cercar;
    /// perto, vão direto. Com arena, contorna obstáculos pelo flow field.
    /// </summary>
    Vector2 ChaseDirection(Vector2 pos, Vector2 playerPos, Vector2 toPlayer)
    {
        Vector2 target = playerPos;
        float flankRange = FlankRange * Units.Px;
        if (Data.Flanker && toPlayer.LengthSquared() > flankRange * flankRange)
            target += Vector2.FromAngle(flankAngle) * FlankRadius * Units.Px;

        var arena = Arena.Instance;
        if (arena == null)
        {
            Vector2 delta = target - pos;
            return delta.LengthSquared() > 1e-6f ? delta.Normalized() : Vector2.Zero;
        }
        if (target != playerPos && !arena.Grid.LineClear(pos, target))
            return arena.Steer(pos, playerPos);
        return arena.Steer(pos, target);
    }

    /// <summary>Gelo no Copo (passiva #3): -30% de velocidade por 1,5s (novos acertos reiniciam).</summary>
    public void ApplySlow(float duration = PassiveRules.SlowDuration)
    {
        if (dead) return;
        slowTimer = Mathf.Max(slowTimer, duration);
        QueueRedraw();
    }

    /// <summary>Mão Quente (passiva #4): acumula +25% do dano do disparo em queimadura por 1,5s.</summary>
    public void ApplyBurn(float shotDamage)
    {
        if (dead || shotDamage <= 0f) return;
        burn.Apply(shotDamage);
        QueueRedraw();
    }

    /// <summary>M4 Incendiária: consome toda a queimadura restante do alvo para detonação em área.</summary>
    public float ConsumeBurnRemaining()
    {
        float remaining = burn.ConsumeRemaining();
        if (remaining > 0f) QueueRedraw();
        return remaining;
    }

    /// <summary>
    /// Criometralhadora: acumula Carga Glacial; no 7º acerto congela inimigos comuns por 1,0s
    /// (com imunidade pós-congelamento de 3,0s). Bosses nunca congelam e recebem lentidão reforçada (-20%).
    /// </summary>
    public bool ApplyCryoHit()
    {
        if (dead) return false;
        if (Data != null && Data.IsBoss)
        {
            cryoBossSlowTimer = Mathf.Max(cryoBossSlowTimer, PassiveRules.SlowDuration);
            slowTimer = Mathf.Max(slowTimer, PassiveRules.SlowDuration);
            QueueRedraw();
            return false;
        }

        if (freezeTimer > 0f || freezeImmunityTimer > 0f) return false;

        cryoStacks++;
        if (cryoStacks < WeaponEvolutionCatalog.CryoHitsToFreeze)
        {
            QueueRedraw();
            return false;
        }

        cryoStacks = 0;
        freezeTimer = WeaponEvolutionCatalog.CryoFreezeDuration;
        LinearVelocity = Vector2.Zero;
        knockbackVelocity = Vector2.Zero;
        if (IsInsideTree())
        {
            GameFeel.PulseRing(this, GlobalPosition, Radius * 1.45f, new Color(0.55f, 0.94f, 1f), 0.24f);
            GameFeel.WorldBurst(this, GlobalPosition, new Color(0.65f, 0.96f, 1f), 14, 180f);
        }
        QueueRedraw();
        return true;
    }

    /// <summary>Rifle de Precisão VIP: aplica/renova a marca Alvo da Casa (4,0s, +20% dano recebido, sem empilhar).</summary>
    public void ApplyHouseMark(float duration = WeaponEvolutionCatalog.VipRifleMarkDuration)
    {
        if (dead) return;
        houseMarkTimer = Mathf.Max(houseMarkTimer, duration);
        QueueRedraw();
    }

    public void ApplyAllInKnockback(Vector2 dir, float speedOverride = -1f)
    {
        if (allInKnockbackCooldown > 0f) return;
        allInKnockbackCooldown = PassiveRules.AllInCooldownPerEnemy;
        float speed = speedOverride > 0f ? speedOverride : PassiveRules.AllInKnockbackSpeedPx;
        ApplyKnockback(dir, speed);
    }

    /// <summary>All-In / Virar a Mesa (passivas #5 e #7): empurrão respeitando Paus e Bosses.</summary>
    public void ApplyKnockback(Vector2 dir, float speedPx, bool ignoreMass = false)
    {
        if (dead || Data == null || Data.IsBoss || Data.KnockbackResistant) return;
        if (dir.LengthSquared() < 0.0001f || speedPx <= 0f) return;
        float scale = ignoreMass ? 1f : 1f / Mathf.Sqrt(Mathf.Max(1f, Data.Mass));
        knockbackVelocity += dir.Normalized() * (speedPx * scale);
        const float MaxKnockbackSpeed = 650f;
        if (knockbackVelocity.LengthSquared() > MaxKnockbackSpeed * MaxKnockbackSpeed)
            knockbackVelocity = knockbackVelocity.Normalized() * MaxKnockbackSpeed;
    }

    Color StatusTint()
    {
        Color c = Brain?.TelegraphTint ?? (Data != null ? Data.Color : Colors.White);
        if (IsFrozen) return c * new Color(0.52f, 0.92f, 1f);
        if (IsSlowed && IsBurning) return c * new Color(0.92f, 0.78f, 0.85f);
        if (IsBurning) return c * new Color(1f, 0.60f, 0.32f);
        if (IsSlowed) return c * new Color(0.55f, 0.88f, 1f);
        return c;
    }

    /// <summary>Avança timers de cooldown e status das evoluções (congelamento, imunidade, lentidão reforçada e marca).</summary>
    public void TickEvolutionTimers(float dt)
    {
        if (dt <= 0f) return;
        if (allInKnockbackCooldown > 0f) allInKnockbackCooldown = Mathf.Max(0f, allInKnockbackCooldown - dt);
        if (freezeTimer > 0f)
        {
            freezeTimer = Mathf.Max(0f, freezeTimer - dt);
            if (freezeTimer <= 0f)
            {
                freezeImmunityTimer = WeaponEvolutionCatalog.CryoFreezeImmunityDuration;
                QueueRedraw();
            }
        }
        else if (freezeImmunityTimer > 0f)
        {
            freezeImmunityTimer = Mathf.Max(0f, freezeImmunityTimer - dt);
        }
        if (cryoBossSlowTimer > 0f)
        {
            cryoBossSlowTimer = Mathf.Max(0f, cryoBossSlowTimer - dt);
            if (cryoBossSlowTimer <= 0f) QueueRedraw();
        }
        if (houseMarkTimer > 0f)
        {
            houseMarkTimer = Mathf.Max(0f, houseMarkTimer - dt);
            if (houseMarkTimer <= 0f) QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        if (dead) return;
        float dt = (float)delta;

        bool playing = GameManager.Instance == null || (GameManager.Instance.State == GameState.Playing && !GameManager.Instance.IsSandboxEnemiesPaused);
        if (playing)
        {
            TickEvolutionTimers(dt);
            bool hadSlow = slowTimer > 0f;
            if (slowTimer > 0f)
            {
                slowTimer = Mathf.Max(0f, slowTimer - dt);
                if (hadSlow && slowTimer <= 0f) QueueRedraw();
            }
            if (burn.IsActive)
            {
                statusVisualTimer += dt;
                float burnDmg = burn.Tick(dt);
                if (burnDmg > 0f) TakeDamage(burnDmg, fromDot: true);
                if (dead) return;
                QueueRedraw();
            }
        }

        if (fusing)
        {
            float total = Mathf.Max(0.05f, Data.ExplosionFuse);
            float progress = Mathf.Clamp(1f - fuseTimer / total, 0f, 1f);
            sprite.Scale = baseSpriteScale * (1f + 0.20f * progress);
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                return;
            }
            bool blink = ((int)(progress * 10f) & 1) == 0;
            sprite.Modulate = blink ? new Color(1f, 0.35f, 0.25f) : StatusTint();
            return;
        }

        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f) sprite.Modulate = StatusTint();
            return;
        }
        Color tint = StatusTint();
        if (sprite.Modulate != tint) sprite.Modulate = tint;
    }

    public override void _Draw()
    {
        if (!dead && Data != null && Data.IsGolden)
        {
            float auraR = Radius * 1.25f;
            DrawCircle(Vector2.Zero, auraR, new Color(1f, 0.84f, 0.18f, 0.16f));
            DrawArc(Vector2.Zero, auraR, 0f, Mathf.Tau, 28, new Color(1f, 0.88f, 0.28f, 0.85f), 2.5f);
        }
        if (!dead && IsSlowed)
        {
            float iceR = Radius * 1.08f;
            DrawArc(Vector2.Zero, iceR, 0f, Mathf.Tau, 24, new Color(0.45f, 0.88f, 1f, 0.75f), 2.2f);
        }
        if (!dead && IsFrozen)
        {
            float fr = Radius * 1.24f;
            DrawCircle(Vector2.Zero, fr, new Color(0.42f, 0.90f, 1f, 0.24f));
            DrawArc(Vector2.Zero, fr, 0f, Mathf.Tau, 6, new Color(0.76f, 0.98f, 1f, 0.95f), 3.0f);
        }
        else if (!dead && cryoStacks > 0)
        {
            float frac = Mathf.Clamp((float)cryoStacks / WeaponEvolutionCatalog.CryoHitsToFreeze, 0f, 1f);
            DrawArc(Vector2.Zero, Radius * 1.16f, -Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f + Mathf.Tau * frac, 18, new Color(0.58f, 0.94f, 1f, 0.88f), 2.4f);
        }
        if (!dead && IsHouseMarked)
        {
            float mr = Radius * 1.32f;
            Color markCol = new Color(1f, 0.34f, 0.52f, 0.92f);
            DrawArc(Vector2.Zero, mr, 0f, Mathf.Tau, 24, markCol, 2.2f);
            float tick = 6f;
            DrawLine(new Vector2(-mr - tick, 0f), new Vector2(-mr + tick, 0f), markCol, 2.2f);
            DrawLine(new Vector2(mr - tick, 0f), new Vector2(mr + tick, 0f), markCol, 2.2f);
            DrawLine(new Vector2(0f, -mr - tick), new Vector2(0f, -mr + tick), markCol, 2.2f);
            DrawLine(new Vector2(0f, mr - tick), new Vector2(0f, mr + tick), markCol, 2.2f);
        }
        if (!dead && IsBurning)
        {
            for (int i = 0; i < 4; i++)
            {
                float phase = (statusVisualTimer * 3.2f + i * 0.25f) % 1f;
                float angle = i * Mathf.Pi * 0.5f + statusVisualTimer * 1.8f;
                Vector2 ember = new Vector2(Mathf.Cos(angle) * Radius * 0.55f, Mathf.Sin(angle) * Radius * 0.3f - phase * Radius * 1.1f);
                float r = Mathf.Lerp(5.5f, 1.8f, phase);
                DrawCircle(ember, r, new Color(1f, Mathf.Lerp(0.75f, 0.22f, phase), 0.1f, (1f - phase) * 0.9f));
            }
        }
        if (!dead && contactWarnActive)
        {
            float warnR = Radius * 1.18f;
            DrawArc(Vector2.Zero, warnR, contactWarnAngle - 0.65f, contactWarnAngle + 0.65f, 12, new Color(1f, 0.22f, 0.18f, 0.92f), 3.2f);
        }
        if (!dead) Brain?.Draw(this);
        if (!fusing || dead) return;
        float total = Mathf.Max(0.05f, Data.ExplosionFuse);
        float progress = Mathf.Clamp(1f - fuseTimer / total, 0f, 1f);
        float blastR = Data.ExplosionRadius * Units.Px;
        Color warnColor = Data.IsGolden ? new Color(1f, 0.78f, 0.15f) : new Color(1f, 0.28f, 0.22f);

        DrawCircle(Vector2.Zero, blastR, new Color(warnColor, 0.11f));
        DrawCircle(Vector2.Zero, blastR * progress, new Color(warnColor, 0.26f));
        DrawArc(Vector2.Zero, blastR, 0f, Mathf.Tau, 40, new Color(warnColor, 0.92f), 3f);
    }

    /// <summary>Regra pura da mini-barra de HP acima de qualquer inimigo não-boss ferido (#59).</summary>
    public static bool ShouldDrawHpBar(bool isDead, EnemyData data, float currentHp, float maxHp) =>
        !isDead && data != null && !data.IsBoss && maxHp > 0f && currentHp > 0f && currentHp < maxHp - 0.01f;

    /// <summary>Regra pura da mini-barra dourada destacada em Elites Dourados feridos (#59).</summary>
    public static bool ShouldDrawGoldenHpBar(bool isDead, EnemyData data, float currentHp, float maxHp) =>
        ShouldDrawHpBar(isDead, data, currentHp, maxHp) && data.IsGolden;

    public float TakeDamage(float amount, bool isCrit = false, bool fromDot = false, bool allowDomino = true)
    {
        if (dead || hp <= 0f) return 0f;
        if (houseMarkTimer > 0f) amount *= WeaponEvolutionCatalog.VipRifleMarkDamageMultiplier;
        if (Brain != null) amount = Brain.FilterDamage(amount);
        if (amount <= 0f)
        {
            sprite.Modulate = new Color(1f, 0.85f, 0.3f); // invulnerável: brilho dourado em vez do flash
            flashTimer = 0.06f;
            return 0f;
        }
        hp -= amount;
        sprite.Modulate = isCrit ? GameFeel.Gold : fromDot ? new Color(1f, 0.52f, 0.14f) : Colors.White;
        flashTimer = fromDot ? 0.04f : 0.06f;
        if (Data != null && !Data.IsBoss) hpBarOverlay?.QueueRedraw();
        if (!fromDot) AudioManager.Instance?.PlayEnemyHit();
        if (hp <= 0f) ResolveDeath(killedByPlayer: true, allowDomino: allowDomino);
        return amount;
    }

    void ResolveDeath(bool killedByPlayer, bool explode = true, bool allowSplit = true, bool allowGuaranteedDrop = true, bool allowDomino = true)
    {
        if (dead) return;
        dead = true;
        fusing = false;
        slowTimer = 0f;
        allInKnockbackCooldown = 0f;
        cryoStacks = 0;
        freezeTimer = 0f;
        freezeImmunityTimer = 0f;
        cryoBossSlowTimer = 0f;
        houseMarkTimer = 0f;
        burn.Clear();
        knockbackVelocity = Vector2.Zero;
        QueueRedraw();
        hpBarOverlay?.QueueRedraw();
        Brain?.OnDeath();
        sprite.Offset = Vector2.Zero;

        AudioManager.Instance?.PlayEnemyDeath();

        if (killedByPlayer)
        {
            GameManager.Instance?.RegisterKill(Data.IsGolden, Data.IsBoss);
            CodexProgress.RecordEnemyKill(Data);
            GameManager.Instance?.AddScore(Data.Points);
            GameManager.Instance?.AddDollars(Data.Dollars);
            DropManager.Instance?.RollDrops(Data, GlobalPosition);

            // Troco em Sangue (passiva #10): 5% HP a cada 20 comuns e 3% HP por Dourado.
            float healFrac = RunState.RegisterKillForBloodChange(Data.IsGolden);
            if (healFrac > 0f && PlayerController.Instance != null && IsInstanceValid(PlayerController.Instance))
                PlayerController.Instance.Heal(PlayerController.Instance.MaxHp * healFrac);

            // Efeito Dominó (passiva #2): explosão curta em área ao abater (não dispara em cadeia).
            if (allowDomino && RunState.Has(Passive.EfeitoDomino)) TriggerDominoExplosion();
        }
        else if (Data.GuaranteedChip && allowGuaranteedDrop)
        {
            // PDF (Garrafa Dourada): caso exploda por conta própria, a ficha cai em cima da poça.
            GameManager.Instance?.AddDollars(Data.Dollars);
            DropManager.Instance?.RollDrops(Data, GlobalPosition);
        }

        if (Data.Explodes && explode) TriggerExplosion(dealBlastDamage: !killedByPlayer);

        // Importante: spawna o "Troco" ANTES do Despawn para manter contagem/spawn consistentes antes do fim da fase.
        if (allowSplit && Data.SplitEnemy != null && Data.SplitMaxCount > 0)
        {
            float splitRadius = Mathf.Max(Radius * 1.4f, Data.SplitMaxCount * 0.55f * Units.Px);
            GameFeel.PulseRing(this, GlobalPosition, splitRadius, new Color(1f, 0.78f, 0.22f), 0.24f);
            GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.82f, 0.25f), 14, 220f);
            SpawnTrocoMinions();
        }
        else if (!allowSplit && splitPrecounted && plannedSplitCount > 0)
        {
            HordeDirector.Instance?.OnPrecountedSplitCancelled(plannedSplitCount);
        }

        bool boss = Data.IsBoss;
        // Game feel (#31): chefe explode em ouro e treme a tela; Dourado solta faíscas douradas.
        if (boss)
        {
            GameFeel.WorldBurst(this, GlobalPosition, GameFeel.Gold, 90, 700f);
            GameFeel.WorldBurst(this, GlobalPosition, GameFeel.Neon, 60, 500f);
            GameFeel.Shake(22f, 0.6f);
        }
        else if (Data.IsGolden && killedByPlayer) GameFeel.WorldBurst(this, GlobalPosition, GameFeel.Gold, 26, 320f);
        bool hasDeathAnim = sprite?.SpriteFrames != null && sprite.SpriteFrames.HasAnimation("death");
        EnemySpawner.Instance?.Despawn(this, freeNode: !hasDeathAnim);

        if (hasDeathAnim)
        {
            SetPhysicsProcess(false);
            LinearVelocity = Vector2.Zero;
            CollisionLayer = 0;
            CollisionMask = 0;
            if (shape != null) shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            sprite.Scale = baseSpriteScale;
            sprite.Modulate = Data.Color;
            ZIndex = 0;
            currentAnim = "death";
            sprite.Play("death");
            sprite.AnimationFinished += QueueFree;
        }

        // Na fase com rounds quem encerra é a saída; no modo antigo o boss vence a partida (exceto no Sandbox).
        bool sandbox = GameManager.Instance != null && GameManager.Instance.EnemySandboxActive;
        if (boss && HordeDirector.Instance == null && !sandbox) GameManager.Instance?.Victory();
    }

    void TriggerDominoExplosion()
    {
        float radiusPx = PassiveRules.DominoRadiusUnits * Units.Px;
        int act = GameManager.Instance != null ? CampaignRules.ForStage(GameManager.Instance.CurrentStage).Act : 1;
        float dmg = PassiveRules.DominoDamage(MaxHp, act);
        Vector2 origin = GlobalPosition;

        GameFeel.PulseRing(this, origin, radiusPx, new Color(1f, 0.55f, 0.16f), 0.24f);
        GameFeel.WorldBurst(this, origin, new Color(1f, 0.52f, 0.14f), 20, 260f);

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        // Snapshot evita alterar a lista ativa do spawner durante a iteração.
        var victims = new List<Enemy>(8);
        foreach (var other in spawner.Active)
        {
            if (other == this || other.IsDead || !IsInstanceValid(other)) continue;
            float reach = radiusPx + other.Radius;
            if ((other.GlobalPosition - origin).LengthSquared() <= reach * reach) victims.Add(other);
        }
        for (int i = 0; i < victims.Count; i++)
        {
            var v = victims[i];
            if (IsInstanceValid(v) && !v.IsDead) v.TakeDamage(dmg, allowDomino: false);
        }
    }

    void TriggerExplosion(bool dealBlastDamage)
    {
        float blastPx = Data.ExplosionRadius * Units.Px;
        if (dealBlastDamage && PlayerController.Instance != null && !(GameManager.Instance?.IsSandboxEnemiesPaused == true))
        {
            var player = PlayerController.Instance;
            float reach = blastPx + player.RadiusPx;
            if ((player.GlobalPosition - GlobalPosition).LengthSquared() <= reach * reach)
                player.TakeDamage(Data.ExplosionDamage * damageMultiplierUsed);
        }

        AudioManager.Instance?.PlayExplosion();
        GameFeel.PulseRing(this, GlobalPosition, blastPx, new Color(1f, 0.55f, 0.16f), 0.22f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.55f, 0.16f), 26, 320f);
        GameFeel.Shake(6f, 0.2f);

        var root = GetTree()?.CurrentScene;
        if (root == null) return;
        var puddle = new ChampagnePuddle();
        root.AddChild(puddle);
        float duration = Data.IsGolden && Data.GoldenPuddleDuration > 0f ? Data.GoldenPuddleDuration : Data.PuddleDuration;
        puddle.Setup(GlobalPosition, Data.PuddleRadius * Units.Px, blastPx, Data.PuddleDamagePerSecond * damageMultiplierUsed, duration, Data.IsGolden);
    }

    void SpawnTrocoMinions()
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        int min = Mathf.Max(1, Data.SplitMinCount);
        int max = Mathf.Max(min, Data.SplitMaxCount);
        int count = plannedSplitCount >= 0 ? plannedSplitCount : GD.RandRange(min, max);
        var minionData = EnemyData.CreateTrocoMinion(Data.SplitEnemy);
        float baseAngle = GD.Randf() * Mathf.Tau;
        float offset = 0.55f * Units.Px;

        for (int i = 0; i < count; i++)
        {
            Vector2 spawnPos = GlobalPosition + Vector2.FromAngle(baseAngle + Mathf.Tau * i / count) * offset;
            if (Arena.Instance != null)
            {
                Rect2 inner = Arena.Instance.Bounds.Grow(-1.1f * Units.Px);
                spawnPos = spawnPos.Clamp(inner.Position, inner.End);
                if (Arena.Instance.IsSolid(spawnPos)) spawnPos = GlobalPosition;
            }
            spawner.Spawn(minionData, spawnPos, hpMultiplierUsed, isExtra: !splitPrecounted, damageMultiplier: damageMultiplierUsed, precountedSplit: splitPrecounted);
        }
    }
}

/// <summary>
/// Overlay de barra de HP desenhado acima dos sprites dos inimigos não-boss feridos (#59),
/// garantindo visibilidade total mesmo em inimigos altos (Fichona, Paus, Garrafa) sobre o carpete vermelho.
/// </summary>
public partial class EnemyHpBarOverlay : Node2D
{
    readonly Enemy owner;

    public EnemyHpBarOverlay() { }
    public EnemyHpBarOverlay(Enemy enemy) => owner = enemy;

    public override void _Draw()
    {
        if (owner == null || !IsInstanceValid(owner)) return;
        if (!Enemy.ShouldDrawHpBar(owner.IsDead, owner.Data, owner.Hp, owner.MaxHp)) return;

        bool golden = owner.Data.IsGolden;
        float barW = golden ? Mathf.Clamp(owner.Radius * 2.15f, 52f, 84f) : Mathf.Clamp(owner.Radius * 1.85f, 42f, 72f);
        float barH = golden ? 8.5f : 6.5f;
        float y = -owner.HpBarTopOffset - barH;
        var bg = new Rect2(-barW * 0.5f, y, barW, barH);

        // Sombra escura externa para contraste sobre o carpete vermelho do cassino
        DrawRect(bg.Grow(1.5f), new Color(0.02f, 0.01f, 0.04f, 0.92f));
        DrawRect(bg, new Color(0.10f, 0.04f, 0.16f, 0.95f));

        float frac = Mathf.Clamp(owner.Hp / owner.MaxHp, 0f, 1f);
        Color fillCol = golden
            ? (frac <= 0.30f ? new Color(1f, 0.42f, 0.16f) : GameFeel.Gold)
            : (frac <= 0.30f ? new Color(1f, 0.34f, 0.18f) : new Color(0.28f, 0.95f, 0.48f));
        float pad = 1.0f;
        float fillW = frac * (barW - pad * 2f);
        if (fillW > 0.5f)
        {
            DrawRect(new Rect2(-barW * 0.5f + pad, y + pad, fillW, barH - pad * 2f), fillCol);
            DrawRect(new Rect2(-barW * 0.5f + pad, y + pad, fillW, 1.6f), new Color(1f, 1f, 1f, 0.35f));
        }

        Color borderCol = golden
            ? new Color(1f, 0.90f, 0.32f, 0.98f)
            : new Color(0.92f, 0.90f, 0.98f, 0.80f);
        DrawRect(bg, borderCol, filled: false, width: golden ? 1.5f : 1.1f);
    }
}
