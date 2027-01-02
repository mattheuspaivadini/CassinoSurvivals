using System.Collections.Generic;
using Godot;

/// <summary>Projétil sem física: move por posição e testa acerto ao longo do segmento percorrido no frame, evitando tunneling e suportando perfuração.</summary>
public partial class Projectile : Node2D
{
    public const float SolidSweepStepPx = 8f;

    Sprite2D sprite;
    Vector2 velocity;
    float damage, baseDamage, life, radius;
    int remainingPierce, nativePierceCount, hitsLanded;
    bool isCritical;
    bool blockedAtSpawn;
    Vector2? initialSweepOrigin;
    HashSet<Enemy> hitEnemies;
    readonly List<(Enemy Enemy, float DistSq)> segmentHits = new List<(Enemy, float)>(8);
    WeaponEvolutionId sourceEvolution;
    WeaponInstance sourceWeapon;
    int ricochetRemaining;
    PackedScene ricochetScene;
    AtlasTexture launchTexture;
    float launchScale;
    float launchLifetime;

    // #111 — Bolsa VIP (Boomerang): ida e volta com inversão em sólido e retorno acelerado garantido.
    // #115 — Bolsa Giratória: giro estacionário de 0,7s (1,8u, tick 0,25s, 55% dano) antes da volta.
    bool isBoomerang;
    bool returning;
    bool boomerangSpinning;
    bool boomerangUsesProceduralBag;
    float boomerangSpinTimer;
    float boomerangSpinTickTimer;
    float boomerangSpinVisualAngle;
    float boomerangSpinPulse;
    float boomerangReturnElapsed;
    float boomerangBaseSpeed;
    float boomerangRangeSq;
    Node2D boomerangOwner;
    Vector2 initialBoomerangOrigin;

    public float RadiusPx => radius;
    public bool IsBoomerang => isBoomerang;
    public bool IsBoomerangSpinning => isBoomerang && boomerangSpinning;
    public bool IsBoomerangReturning => isBoomerang && returning;
    public float RemainingLife => life;

    public static Vector2 ResolveSweepOrigin(Vector2? origin, Vector2 currentPos) => origin ?? currentPos;

    /// <summary>
    /// Varre o segmento (from -> to) em passos finos contra Arena.IsSolid.
    /// Se colidir com um sólido, devolve true e grava em lastFreePoint o último ponto livre
    /// imediatamente antes da parede (refinado por busca binária), ou from se from já for sólido.
    /// </summary>
    public static bool TrySweepSolid(Arena arena, Vector2 from, Vector2 to, out Vector2 lastFreePoint)
    {
        lastFreePoint = to;
        if (arena == null) return false;
        if (arena.IsSolid(from))
        {
            lastFreePoint = from;
            return true;
        }

        float dist = from.DistanceTo(to);
        if (dist <= 0.001f)
        {
            if (arena.IsSolid(to))
            {
                lastFreePoint = from;
                return true;
            }
            return false;
        }

        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / SolidSweepStepPx));
        Vector2 prevFree = from;
        for (int i = 1; i <= steps; i++)
        {
            Vector2 sample = from.Lerp(to, (float)i / steps);
            if (arena.IsSolid(sample))
            {
                Vector2 lo = prevFree;
                Vector2 hi = sample;
                for (int r = 0; r < 4; r++)
                {
                    Vector2 mid = (lo + hi) * 0.5f;
                    if (arena.IsSolid(mid)) hi = mid;
                    else lo = mid;
                }
                lastFreePoint = lo;
                return true;
            }
            prevFree = sample;
        }
        return false;
    }

    public override void _Ready() => sprite = GetNode<Sprite2D>("Sprite");

    /// <summary>Usa o recorte de bala da folha, sem tingir o sprite (exceto 777 Crítico dourado ou override) e com escala em pixels.</summary>
    public void Launch(
        Vector2 pos,
        Vector2 vel,
        float dmg,
        float lifetime,
        AtlasTexture texture,
        float scale,
        int pierceCount = 0,
        bool isCrit = false,
        Vector2? sweepOrigin = null,
        bool blockedBySolid = false,
        int nativePierce = 0,
        WeaponEvolutionId evolution = WeaponEvolutionId.None,
        WeaponInstance weaponInstance = null,
        int ricochets = 0,
        PackedScene projectileScene = null,
        Enemy ignoreInitialEnemy = null,
        Color? tintOverride = null)
    {
        Position = pos;
        Rotation = vel.Angle(); // a bala aponta para +X, mesma convenção das armas
        isCritical = isCrit;
        blockedAtSpawn = blockedBySolid;
        initialSweepOrigin = sweepOrigin;
        sourceEvolution = evolution;
        sourceWeapon = weaponInstance;
        ricochetRemaining = Mathf.Max(0, ricochets);
        ricochetScene = projectileScene;
        launchTexture = texture;
        launchScale = scale;
        launchLifetime = lifetime;

        if (sprite != null && texture != null)
        {
            sprite.Texture = texture;
            // Única escala aplicada: a cena não define Scale e o código não usa Units.Fit.
            float finalScale = Mathf.Max(0.01f, scale) * (isCrit ? 1.25f : 1f);
            sprite.Scale = Vector2.One * finalScale;
            sprite.Modulate = tintOverride ?? (isCrit ? new Color(1f, 0.90f, 0.25f) : Colors.White);
            // Colisão por distância (não há CollisionShape2D): proporcional ao sprite renderizado.
            radius = Mathf.Max(4f, texture.Region.Size.X * sprite.Scale.X * 0.35f);
        }
        else radius = 6f;

        velocity = vel;
        damage = baseDamage = dmg;
        life = lifetime;
        remainingPierce = Mathf.Max(0, pierceCount);
        nativePierceCount = Mathf.Max(0, nativePierce);
        hitsLanded = 0;
        hitEnemies?.Clear();
        if (ignoreInitialEnemy != null)
        {
            hitEnemies ??= new HashSet<Enemy>();
            hitEnemies.Add(ignoreInitialEnemy);
        }
    }

    public override void _Process(double delta)
    {
        if (isBoomerang && GameManager.Instance != null &&
            (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused))
            return;

        float dt = (float)delta;
        life -= dt;
        if (life <= 0f) { QueueFree(); return; }

        // 12. Bolsa Giratória (#115): gira estacionária por 0,7s acertando em 1,8u a cada 0,25s (55% dano) antes da volta.
        if (isBoomerang && boomerangSpinning)
        {
            boomerangSpinTimer -= dt;
            boomerangSpinTickTimer -= dt;
            boomerangSpinVisualAngle += dt * 16f;
            if (boomerangSpinPulse > 0f) boomerangSpinPulse = Mathf.Max(0f, boomerangSpinPulse - dt * 4.5f);
            Rotation = boomerangSpinVisualAngle;

            if (boomerangSpinTickTimer <= 0f)
            {
                ApplyBoomerangSpinTick();
                boomerangSpinTickTimer += WeaponEvolutionCatalog.SpinningBagTickIntervalSeconds;
            }

            QueueRedraw();
            if (boomerangSpinTimer <= 0f)
            {
                boomerangSpinning = false;
                QueueRedraw();
                StartBoomerangReturn();
            }
            return;
        }

        Vector2 currentPos = GlobalPosition;
        bool hadInitialOrigin = initialSweepOrigin.HasValue;
        Vector2 previous = ResolveSweepOrigin(initialSweepOrigin, currentPos);
        initialSweepOrigin = null;

        // #111 — Bolsa VIP / Bolsa Giratória: na volta, acelera suavemente até alcançar o dono
        // (nunca some no meio da arena quando o jogador está correndo/dando dash).
        bool caughtOwnerThisFrame = false;
        if (isBoomerang && returning)
        {
            if (boomerangOwner == null || !IsInstanceValid(boomerangOwner))
            {
                QueueFree();
                return;
            }
            boomerangReturnElapsed += dt;
            Vector2 toOwner = boomerangOwner.GlobalPosition - currentPos;
            float baseSpeed = Mathf.Max(boomerangBaseSpeed, 820f);
            float returnSpeed = baseSpeed * (1f + Mathf.Min(1.35f, boomerangReturnElapsed * 1.15f));
            float catchR = radius + 28f;
            if (toOwner.LengthSquared() <= catchR * catchR || toOwner.Length() <= returnSpeed * dt * 1.15f)
            {
                // Marca para encerrar APÓS CollectSegmentHits, garantindo dano em inimigos colados ao jogador na volta.
                caughtOwnerThisFrame = true;
                velocity = toOwner.LengthSquared() > 0.01f ? toOwner.Normalized() * returnSpeed : velocity;
            }
            else
            {
                velocity = toOwner.Normalized() * returnSpeed;
            }
        }

        Vector2 targetPos;
        bool hitSolid;
        if (isBoomerang && returning)
        {
            // #111 (4.2): na volta a Bolsa VIP atravessa sólidos — persegue o dono sem travar em paredes.
            targetPos = caughtOwnerThisFrame ? boomerangOwner.GlobalPosition : currentPos + velocity * dt;
            hitSolid = false;
        }
        else if (blockedAtSpawn)
        {
            targetPos = currentPos;
            hitSolid = true;
            if (TrySweepSolid(Arena.Instance, previous, targetPos, out Vector2 clampedEnd))
                targetPos = clampedEnd;
        }
        else
        {
            targetPos = currentPos + velocity * dt;
            var arena = Arena.Instance;
            if (hadInitialOrigin)
            {
                if (TrySweepSolid(arena, previous, currentPos, out Vector2 spawnFreeEnd))
                {
                    hitSolid = true;
                    targetPos = spawnFreeEnd;
                }
                else
                {
                    hitSolid = TrySweepSolid(arena, currentPos, targetPos, out Vector2 muzzleFreeEnd);
                    if (hitSolid) targetPos = muzzleFreeEnd;
                }
            }
            else
            {
                hitSolid = TrySweepSolid(arena, previous, targetPos, out Vector2 freeEnd);
                if (hitSolid) targetPos = freeEnd;
            }
        }

        GlobalPosition = targetPos;

        CollectSegmentHits(previous, targetPos);
        if (segmentHits.Count > 0)
        {
            if (segmentHits.Count > 1) segmentHits.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
            Vector2 hitDir = velocity.LengthSquared() > 1f ? velocity.Normalized() : Vector2.Right;
            for (int i = 0; i < segmentHits.Count; i++)
            {
                var enemy = segmentHits[i].Enemy;
                if (!IsInstanceValid(enemy) || enemy.ActiveIndex < 0 || enemy.IsDead) continue;

                // Captura estado de queimadura antes de TakeDamage caso o 4º tiro da Rajada de Fogo mate o alvo.
                bool wasBurningBeforeHit = sourceEvolution == WeaponEvolutionId.RajadaDeFogo && enemy.IsBurning;
                float burnBeforeHit = wasBurningBeforeHit ? enemy.BurnRemainingDamage : 0f;
                Vector2 hitPos = enemy.GlobalPosition;

                float applied = enemy.TakeDamage(damage, isCrit: isCritical, source: EnemyDamageSource.OtherWeapon);
                if (applied > 0f)
                {
                    if (isCritical)
                    {
                        GameFeel.CritBurst(this, hitPos);
                        GameFeel.Shake(4f, 0.1f);
                        SpawnCritPopup(this, hitPos);
                    }

                    bool enemyAlive = IsInstanceValid(enemy) && !enemy.IsDead;

                    // Tambor da Fortuna: acertos críticos ricocheteiam 1x (75% dano) em até 5,0u com ShotClear livre.
                    if (sourceEvolution == WeaponEvolutionId.TamborDaFortuna && isCritical && ricochetRemaining > 0)
                    {
                        ricochetRemaining--;
                        TrySpawnFortuneRicochet(enemy, hitPos);
                    }

                    if (enemyAlive)
                    {
                        if (RunState.Has(Passive.GeloNoCopo)) enemy.ApplySlow();
                        if (RunState.Has(Passive.MaoQuente) || sourceEvolution == WeaponEvolutionId.RajadaDeFogo)
                            enemy.ApplyBurn(applied);

                        // Tiro Pesado: empurrão +40% respeitando cooldown de 0,25s (sem duplicar com All-In).
                        if (sourceEvolution == WeaponEvolutionId.TiroPesado)
                            enemy.ApplyAllInKnockback(hitDir, PassiveRules.AllInKnockbackSpeedPx * WeaponEvolutionCatalog.HeavyAkKnockbackMultiplier);
                        else if (RunState.Has(Passive.AllIn))
                            enemy.ApplyAllInKnockback(hitDir);

                        // Criometralhadora: Carga Glacial (7 acertos -> 1s gelo, 3s imune; Boss -> -20% lentidão).
                        if (sourceEvolution == WeaponEvolutionId.Criometralhadora)
                            enemy.ApplyCryoHit();

                        // Bala Marcada: marca Alvo da Casa (4s, +20% dano recebido, sem empilhar).
                        if (sourceEvolution == WeaponEvolutionId.BalaMarcada)
                            enemy.ApplyHouseMark();
                    }

                    // Rajada de Fogo: a cada 4º disparo que acerta um alvo em chamas, detona a queimadura restante em 1,6u.
                    if (wasBurningBeforeHit && sourceWeapon != null && sourceWeapon.RegisterM4BurnHit())
                    {
                        float detonateDamage = enemyAlive ? enemy.ConsumeBurnRemaining() : burnBeforeHit;
                        if (detonateDamage > 0f)
                            TriggerM4IncendiaryDetonation(hitPos, detonateDamage);
                    }
                }

                // #111 (4.2): a Bolsa VIP nunca é destruída por perfuração (PierceCount = 0) e não
                // perde dano por PierceDamageMultiplier — apenas registra o alvo em hitEnemies
                // (limpo em StartBoomerangReturn para permitir 22 na ida + 22 na volta).
                if (!isBoomerang)
                {
                    if (remainingPierce <= 0)
                    {
                        QueueFree();
                        return;
                    }
                    remainingPierce--;
                    hitsLanded++;
                    damage = baseDamage * PassiveRules.PierceDamageMultiplier(hitsLanded, nativePierceCount);
                }
                hitEnemies ??= new HashSet<Enemy>();
                hitEnemies.Add(enemy);
            }
        }

        // #111 / #115 — Bolsa VIP / Bolsa Giratória: na ida, ao tocar obstáculo sólido ou alcançar o alcance.
        if (isBoomerang && returning && caughtOwnerThisFrame)
        {
            QueueFree();
            return;
        }
        if (isBoomerang && !returning)
        {
            if (hitSolid || (GlobalPosition - initialBoomerangOrigin).LengthSquared() >= boomerangRangeSq)
            {
                if (sourceEvolution == WeaponEvolutionId.BolsaGiratoria)
                    StartBoomerangSpin();
                else
                    StartBoomerangReturn();
            }
            else
            {
                Rotation += dt * (sourceEvolution == WeaponEvolutionId.BolsaGiratoria ? 15f : 11f);
                QueueRedraw();
            }
        }
        else if (isBoomerang && returning)
        {
            // Na volta não para em sólidos: redireciona acelerando até o dono.
            Rotation += dt * (sourceEvolution == WeaponEvolutionId.BolsaGiratoria ? 16f : 12f);
            QueueRedraw();
        }
        // Colisão única do PDF: obstáculos da arena param o tiro no ponto de impacto.
        else if (hitSolid) QueueFree();
    }

    /// <summary>#115 — Bolsa Giratória: inicia giro estacionário de 0,7s (estendendo life para não expirar na volta).</summary>
    public void StartBoomerangSpin()
    {
        if (boomerangSpinning || returning) return;
        boomerangSpinning = true;
        boomerangSpinTimer = WeaponEvolutionCatalog.SpinningBagDurationSeconds;
        life += WeaponEvolutionCatalog.SpinningBagDurationSeconds;
        boomerangSpinVisualAngle = Rotation;
        AudioManager.Instance?.PlayEvolution(WeaponEvolutionId.BolsaGiratoria);
        // 1º tick imediato (t = 0,00s) e próximos a cada 0,25s (t = 0,25s, 0,50s -> 3 ticks em 0,70s).
        ApplyBoomerangSpinTick();
        boomerangSpinTickTimer = WeaponEvolutionCatalog.SpinningBagTickIntervalSeconds;
        QueueRedraw();
    }

    void ApplyBoomerangSpinTick()
    {
        float radiusPx = WeaponEvolutionCatalog.SpinningBagRadiusUnits * Units.Px;
        float tickDamage = baseDamage * WeaponEvolutionCatalog.SpinningBagDamageMultiplier;
        boomerangSpinPulse = 1f;
        UnstableSlot.DamageInRadius(GlobalPosition, radiusPx, tickDamage);

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;
        var arena = Arena.Instance;

        var victims = new List<Enemy>(spawner.Active.Count);
        foreach (var e in spawner.Active)
        {
            if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
            float reach = radiusPx + e.Radius;
            if ((e.GlobalPosition - GlobalPosition).LengthSquared() <= reach * reach
                && (arena == null || arena.ShotClear(GlobalPosition, e.GlobalPosition)))
                victims.Add(e);
        }

        for (int i = 0; i < victims.Count; i++)
        {
            var v = victims[i];
            if (!IsInstanceValid(v) || v.IsDead) continue;
            float applied = v.TakeDamage(tickDamage, isCrit: isCritical, forceFlash: true, source: EnemyDamageSource.OtherWeapon);
            if (applied <= 0f) continue;

            if (isCritical)
            {
                GameFeel.CritBurst(this, v.GlobalPosition);
                SpawnCritPopup(this, v.GlobalPosition);
            }
            if (IsInstanceValid(v) && !v.IsDead)
            {
                if (RunState.Has(Passive.GeloNoCopo)) v.ApplySlow();
                if (RunState.Has(Passive.MaoQuente)) v.ApplyBurn(applied);
                if (RunState.Has(Passive.AllIn))
                    v.ApplyAllInKnockback((v.GlobalPosition - GlobalPosition).Normalized());
            }
        }
    }

    /// <summary>#111 — Bolsa VIP: inicia a volta ao dono; limpa os alvos já atingidos na ida para permitir 22 ida + 22 volta.</summary>
    public void StartBoomerangReturn()
    {
        if (returning) return;
        boomerangSpinning = false;
        returning = true;
        boomerangReturnElapsed = 0f;
        AudioManager.Instance?.PlayBagBounce();
        velocity = -velocity;
        remainingPierce = Mathf.Max(0, remainingPierce);
        hitsLanded = 0;
        damage = baseDamage; // volta com dano cheio (22 ida + 22 volta)
        // Garante tempo seguro de retorno mesmo se o jogador estiver correndo ou dando dash (sem sumir na arena).
        life = Mathf.Max(life, 1.85f);
        hitEnemies?.Clear();
        QueueRedraw();
    }

    /// <summary>#111 / #115 — Bolsa VIP / Bolsa Giratória: lança a bolsa em modo retorno (Boomerang).</summary>
    public void LaunchBoomerang(Vector2 pos, Vector2 vel, float dmg, float lifetime, AtlasTexture texture, float scale,
        float rangePx, int pierceCount, bool isCrit, Node2D owner, Vector2? sweepOrigin = null,
        WeaponEvolutionId evolution = WeaponEvolutionId.None)
    {
        Launch(pos, vel, dmg, lifetime, texture, scale, pierceCount, isCrit, sweepOrigin, false, 0, evolution: evolution);
        isBoomerang = true;
        returning = false;
        boomerangSpinning = false;
        boomerangSpinTimer = 0f;
        boomerangSpinTickTimer = 0f;
        boomerangSpinVisualAngle = Rotation;
        boomerangSpinPulse = 0f;
        boomerangReturnElapsed = 0f;
        boomerangBaseSpeed = Mathf.Max(700f, vel.Length());
        initialBoomerangOrigin = pos;
        boomerangRangeSq = rangePx * rangePx;
        boomerangOwner = owner;
        // Enquanto o sprite final da Bolsa (#119/#120) ainda usa o placeholder da bala (9x5), desenha bolsa estilizada VIP.
        boomerangUsesProceduralBag = texture == null || texture.Region.Size.X <= 12f;
        if (boomerangUsesProceduralBag && sprite != null)
        {
            sprite.Visible = false;
            radius = 13f;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!isBoomerang) return;

        bool isSpinEvo = sourceEvolution == WeaponEvolutionId.BolsaGiratoria;

        if (isSpinEvo && boomerangSpinning)
        {
            // Vórtice Glamour VIP de Cassino (ouro-champanhe + veludo magenta + losangos ♦, sem cara de radar sci-fi)
            float r = WeaponEvolutionCatalog.SpinningBagRadiusUnits * Units.Px;
            float pulse = boomerangSpinPulse;
            DrawCircle(Vector2.Zero, r, new Color(0.56f, 0.12f, 0.42f, 0.10f + 0.09f * pulse));
            DrawCircle(Vector2.Zero, r * 0.52f, new Color(1f, 0.80f, 0.28f, 0.08f + 0.07f * pulse));

            // 3 lâminas de vento curvas afiladas (swooshes) em magenta VIP, ouro e champanhe
            for (int i = 0; i < 3; i++)
            {
                float a0 = i * (Mathf.Tau / 3f);
                DrawTaperedSwoosh(r * 0.96f, a0, 1.35f, 12f, new Color(0.95f, 0.24f, 0.62f, 0.72f + 0.20f * pulse));
                DrawTaperedSwoosh(r * 0.74f, a0 + 0.35f, 1.25f, 9f, new Color(1f, 0.84f, 0.28f, 0.82f + 0.16f * pulse));
                DrawTaperedSwoosh(r * 0.48f, a0 + 0.70f, 1.10f, 5.5f, new Color(1f, 0.96f, 0.84f, 0.75f));

                // Losangos de Ouros (♦) dourados orbitando a borda do vórtice
                Vector2 tip = Vector2.FromAngle(a0 + 1.35f) * (r * 0.96f);
                Vector2 tangent = Vector2.FromAngle(a0 + 1.35f + Mathf.Pi * 0.5f);
                Vector2 radial = tip.Normalized();
                var diamond = new[]
                {
                    tip + tangent * 8.5f,
                    tip + radial * 5.2f,
                    tip - tangent * 8.5f,
                    tip - radial * 5.2f,
                };
                DrawColoredPolygon(diamond, new Color(1f, 0.86f, 0.30f, 0.95f));
                DrawCircle(tip, 2.2f, Colors.White);
            }

            if (pulse > 0.05f)
                DrawArc(Vector2.Zero, r * (0.88f + 0.14f * (1f - pulse)), 0f, Mathf.Tau, 36,
                    new Color(1f, 0.92f, 0.52f, pulse * 0.78f), 3.0f);
        }
        else
        {
            // Rastro de seda/vento elegante durante ida e volta
            Color trailCol = isSpinEvo
                ? new Color(1f, 0.84f, 0.30f, 0.72f)
                : new Color(0.96f, 0.36f, 0.70f, 0.58f);
            DrawTaperedSwoosh(20f, 0f, 1.55f, 4.5f, trailCol);
            DrawTaperedSwoosh(20f, Mathf.Pi, 1.55f, 4.5f, new Color(1f, 0.92f, 0.62f, 0.52f));
        }

        if (boomerangUsesProceduralBag)
        {
            // Mini Bolsa VIP de luxo (clutch veludo magenta/rubi com alça e fecho de ouro + contorno escuro nítido)
            Color bagFill = isSpinEvo ? new Color(0.84f, 0.16f, 0.48f) : new Color(0.76f, 0.18f, 0.52f);
            Color gold = new Color(1f, 0.84f, 0.26f);
            // Alça dourada
            DrawArc(new Vector2(0f, -7.5f), 5.5f, Mathf.Pi, Mathf.Tau, 12, new Color(0.05f, 0.02f, 0.08f), 4.2f);
            DrawArc(new Vector2(0f, -7.5f), 5.5f, Mathf.Pi, Mathf.Tau, 12, gold, 2.2f);
            // Corpo da bolsa com contorno escuro
            DrawRect(new Rect2(-11.5f, -7.5f, 23f, 16f), new Color(0.05f, 0.02f, 0.08f));
            DrawRect(new Rect2(-9.5f, -5.5f, 19f, 12f), bagFill);
            // Aba triangular superior + fecho dourado VIP
            var flap = new[] { new Vector2(-9.5f, -5.5f), new Vector2(9.5f, -5.5f), new Vector2(0f, 1.5f) };
            DrawColoredPolygon(flap, bagFill.Lightened(0.18f));
            DrawLine(new Vector2(-9.5f, -5.5f), new Vector2(0f, 1.5f), gold, 1.4f);
            DrawLine(new Vector2(9.5f, -5.5f), new Vector2(0f, 1.5f), gold, 1.4f);
            DrawCircle(new Vector2(0f, 1.5f), 2.8f, gold);
            DrawCircle(new Vector2(0f, 1.5f), 1.3f, Colors.White);
        }
    }

    void DrawTaperedSwoosh(float r, float startAngle, float arcLen, float maxThickness, Color col)
    {
        const int segs = 12;
        var poly = new Vector2[(segs + 1) * 2];
        for (int i = 0; i <= segs; i++)
        {
            float frac = (float)i / segs;
            float a = startAngle + frac * arcLen;
            // Afila nas pontas e engrossa perto da frente (frac ~0.78)
            float thick = maxThickness * Mathf.Sin(Mathf.Pow(frac, 0.72f) * Mathf.Pi);
            Vector2 dir = Vector2.FromAngle(a);
            poly[i] = dir * (r + thick * 0.5f);
            poly[(segs + 1) * 2 - 1 - i] = dir * Mathf.Max(4f, r - thick * 0.5f);
        }
        DrawColoredPolygon(poly, col);
    }

    void TrySpawnFortuneRicochet(Enemy sourceEnemy, Vector2 origin)
    {
        if (ricochetScene == null) return;
        var spawner = EnemySpawner.Instance;
        var root = GetTree()?.CurrentScene;
        if (spawner == null || root == null) return;

        float maxRangePx = WeaponEvolutionCatalog.FortuneDrumRicochetRangeUnits * Units.Px;
        float bestSq = maxRangePx * maxRangePx;
        Enemy bestTarget = null;
        var arena = Arena.Instance;

        foreach (var candidate in spawner.Active)
        {
            if (candidate == null || candidate == sourceEnemy || !IsInstanceValid(candidate) || candidate.IsDead)
                continue;
            float distSq = (candidate.GlobalPosition - origin).LengthSquared();
            if (distSq > bestSq) continue;
            if (arena != null && !arena.ShotClear(origin, candidate.GlobalPosition)) continue;
            bestSq = distSq;
            bestTarget = candidate;
        }
        if (bestTarget == null) return;

        Vector2 dir = bestTarget.GlobalPosition - origin;
        if (dir.LengthSquared() < 0.0001f) return;
        dir = dir.Normalized();

        float speed = Mathf.Max(900f, velocity.Length());
        float ricochetDamage = baseDamage * WeaponEvolutionCatalog.FortuneDrumRicochetDamageMultiplier;
        var child = ricochetScene.Instantiate<Projectile>();
        root.AddChild(child);
        child.Launch(
            origin,
            dir * speed,
            ricochetDamage,
            Mathf.Max(0.4f, launchLifetime * 0.6f),
            launchTexture,
            launchScale * 1.15f,
            pierceCount: 0,
            isCrit: false,
            sweepOrigin: origin,
            blockedBySolid: false,
            nativePierce: 0,
            evolution: WeaponEvolutionId.None,
            weaponInstance: null,
            ricochets: 0,
            projectileScene: null,
            ignoreInitialEnemy: sourceEnemy,
            tintOverride: GameFeel.Gold);
        AudioManager.Instance?.PlayEvolution(WeaponEvolutionId.TamborDaFortuna);
    }

    void TriggerM4IncendiaryDetonation(Vector2 origin, float detonateDamage)
    {
        float radiusPx = WeaponEvolutionCatalog.M4IncendiaryDetonationRadiusUnits * Units.Px;
        GameFeel.PulseRing(this, origin, radiusPx, new Color(1f, 0.36f, 0.14f), 0.24f);
        GameFeel.WorldBurst(this, origin, new Color(1f, 0.48f, 0.16f), 18, 240f);
        AudioManager.Instance?.PlayEvolution(WeaponEvolutionId.RajadaDeFogo);

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;
        var arena = Arena.Instance;

        var victims = new List<Enemy>(8);
        foreach (var other in spawner.Active)
        {
            if (other == null || !IsInstanceValid(other) || other.IsDead) continue;
            float reach = radiusPx + other.Radius;
            if ((other.GlobalPosition - origin).LengthSquared() > reach * reach) continue;
            if (arena != null && !arena.ShotClear(origin, other.GlobalPosition)) continue;
            victims.Add(other);
        }
        for (int i = 0; i < victims.Count; i++)
        {
            var v = victims[i];
            if (IsInstanceValid(v) && !v.IsDead)
                v.TakeDamage(detonateDamage, isCrit: false, fromDot: false, forceFlash: true, source: EnemyDamageSource.OtherWeapon);
        }
    }

    public static void SpawnCritPopup(Node context, Vector2 worldPos)
    {
        var root = context?.GetTree()?.CurrentScene;
        if (root is not Node2D) return;
        var label = new Label
        {
            Text = "777!",
            Position = worldPos + new Vector2(-24f, -38f),
            ZIndex = 12,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", 24);
        label.AddThemeColorOverride("font_color", GameFeel.Gold);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        label.AddThemeColorOverride("font_shadow_color", GameFeel.Neon);
        label.AddThemeConstantOverride("shadow_offset_x", 3);
        label.AddThemeConstantOverride("shadow_offset_y", 3);
        root.AddChild(label);

        var t = label.CreateTween();
        t.SetParallel(true);
        t.TweenProperty(label, "position:y", label.Position.Y - 34f, 0.45f);
        t.TweenProperty(label, "modulate:a", 0f, 0.45f);
        t.Chain().TweenCallback(Callable.From(label.QueueFree));
    }

    /// <summary>
    /// Testa o segmento entre a posição anterior e a atual, coletando todos os alvos ainda não atingidos
    /// ordenáveis por distância para perfuração em linha (Sniper / Calibre Pesado) sem tunneling.
    /// </summary>
    void CollectSegmentHits(Vector2 from, Vector2 to)
    {
        segmentHits.Clear();

        // Caça-Níquel Instável (#117): o projétil que alcança a máquina a danifica. Sem skip de IsSolid
        // aqui — a própria máquina é sólida e bloqueia o avanço, mas absorve o dano. Só aplica com o
        // segmento em movimento: parado encostado nela não re-danifica a cada frame.
        // Na volta da Bolsa VIP (isBoomerang && returning), não re-danifica o slot nem atravessa sólidos dando dano.
        if ((to - from).LengthSquared() > 1f && !(isBoomerang && returning))
        {
            for (int i = UnstableSlot.ActiveSlots.Count - 1; i >= 0; i--)
            {
                var slot = UnstableSlot.ActiveSlots[i];
                if (slot == null || !IsInstanceValid(slot)) continue;
                // #117: ignora slot já detonado para não re-danificar após o QueueFree().
                if (slot.IsExploded) continue;
                float reach = radius + UnstableSlot.HitRadiusPx;
                Vector2 closest = Geometry2D.GetClosestPointToSegment(slot.GlobalPosition, from, to);
                if ((slot.GlobalPosition - closest).LengthSquared() > reach * reach) continue;
                slot.TakeDamage(damage);
            }
        }

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        var arena = Arena.Instance;
        for (int i = 0; i < spawner.GetChildCount(); i++)
        {
            if (spawner.GetChild(i) is not Enemy enemy || enemy.ActiveIndex < 0 || enemy.IsDead) continue;
            if (hitEnemies != null && hitEnemies.Contains(enemy)) continue;

            float reach = radius + enemy.Radius;
            Vector2 closest = Geometry2D.GetClosestPointToSegment(enemy.GlobalPosition, from, to);
            if ((enemy.GlobalPosition - closest).LengthSquared() > reach * reach) continue;
            if (arena != null && arena.IsSolid(closest)) continue;
            // Colisão Única na volta da Bolsa VIP: nunca causa dano em inimigo atrás de obstáculo sólido.
            if (isBoomerang && returning && arena != null && !arena.ShotClear(from, enemy.GlobalPosition)) continue;

            segmentHits.Add((enemy, (closest - from).LengthSquared()));
        }
    }
}
