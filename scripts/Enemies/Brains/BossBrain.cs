using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Base dos 3 chefes (PDF, seção 8): Armadura de Boss (teto de DPS), Trava de Fase em 50% com
/// invulnerabilidade, Fúria abaixo de 40% e uma fila de passos para encadear avisos e ataques.
/// </summary>
public abstract class BossBrain : EnemyBrain
{
    protected delegate Vector2 StepTick(float dt, Vector2 toPlayer);

    struct Step
    {
        public float Time;
        public Action Start;
        public StepTick Tick;
    }

    static readonly float[] DefaultLocks = { EnemyRules.LockHpFraction };
    readonly Queue<Step> steps = new Queue<Step>();
    readonly List<Enemy> summons = new List<Enemy>();
    Step current;
    float stepTimer, idleTimer = 1.5f, windowTimer, takenThisSecond, shieldAngle;
    int nextLockIndex, pendingSummons;
    protected int actionEpoch;
    bool running, lockPending, defeated;

    public bool Invulnerable { get; private set; }
    public bool Fury { get; private set; }
    public int PendingSummons => pendingSummons;
    public bool HasPendingLock => nextLockIndex < LockThresholds.Length;
    public float NextLockFraction => HasPendingLock ? LockThresholds[nextLockIndex] : -1f;
    protected bool InLock { get; private set; }
    protected int LockIndex { get; private set; }
    protected bool Airborne { get; private set; }
    protected bool LockPending => lockPending;
    protected virtual float FuryThreshold => EnemyRules.FuryHpFraction;
    protected virtual float[] LockThresholds => DefaultLocks;

    public override bool FacePlayer => true;
    public override bool NeedsRedraw => true;

    /// <summary>Segundos parado/andando entre ataques (encurta na Fúria).</summary>
    protected abstract float IdleGap { get; }
    protected abstract Vector2 IdleMove(float dt, Vector2 toPlayer);
    /// <summary>Enfileira os passos do próximo ataque.</summary>
    protected abstract void ChooseAttack();
    /// <summary>Enfileira a sequência da Trava de Fase (o boss fica invulnerável até ela acabar).</summary>
    protected abstract void LockSequence();
    protected virtual void OnFury() { }

    public override Vector2 Think(float dt, Vector2 toPlayer)
    {
        windowTimer += dt;
        if (windowTimer >= 1f) { windowTimer = 0f; takenThisSecond = 0f; }
        shieldAngle += dt * 2.5f;

        if (!Fury && Self.MaxHp > 0f && Self.Hp <= Self.MaxHp * FuryThreshold + Mathf.Max(0.02f, Self.MaxHp * 0.0005f))
        {
            Fury = true;
            OnFury();
        }
        if (lockPending && !Airborne) StartLock();

        if (running || steps.Count > 0) return RunSteps(dt, toPlayer);

        SnapVelocity = false;
        ContactDamage = true;
        ContactScale = 1f;
        idleTimer -= dt;
        if (idleTimer <= 0f)
        {
            idleTimer = Fury ? IdleGap * 0.6f : IdleGap;
            ChooseAttack();
            return RunSteps(dt, toPlayer);
        }
        return IdleMove(dt, toPlayer);
    }

    Vector2 RunSteps(float dt, Vector2 toPlayer)
    {
        if (!running)
        {
            if (steps.Count == 0) return Vector2.Zero;
            current = steps.Dequeue();
            stepTimer = current.Time;
            running = true;
            SnapVelocity = true;
            current.Start?.Invoke();
        }
        Vector2 v = current.Tick?.Invoke(dt, toPlayer) ?? Vector2.Zero;
        stepTimer -= dt;
        if (stepTimer <= 0f) running = false;
        return v;
    }

    /// <summary>Encerra o passo atual no próximo frame (investida bateu na parede).</summary>
    protected void EndStep() => stepTimer = 0f;

    /// <summary>Ajusta a duração do passo atual (usado quando o tempo só é conhecido no início do passo).</summary>
    protected void SetStepTime(float seconds) => stepTimer = Mathf.Max(0f, seconds);

    protected void Then(float seconds, Action start = null, StepTick tick = null) =>
        steps.Enqueue(new Step { Time = Mathf.Max(0f, seconds), Start = start, Tick = tick });

    protected void Hold(float seconds) => Then(seconds);

    /// <summary>Predicate de cancelamento para telégrafos: cancela ao morrer ou ao mudar a fase/sequência.</summary>
    protected Func<bool> CancelOnChange()
    {
        int epoch = actionEpoch;
        return () => Self.IsDead || actionEpoch != epoch;
    }

    /// <summary>Controla o estado aéreo durante saltos (desativa colisão no ar e garante posição válida ao pousar).</summary>
    protected void SetAirborne(bool airborne)
    {
        Airborne = airborne;
        if (!airborne) EnsureClearOfSolids();
        Self.SetSolid(!airborne);
    }

    /// <summary>
    /// Segurança antes de reativar colisão sólida: se o chefe estiver dentro de um obstáculo ou fora da arena,
    /// move para o ponto livre mais próximo antes de religar o collider.
    /// </summary>
    void EnsureClearOfSolids()
    {
        var arena = Arena.Instance;
        if (arena == null) return;
        Vector2 pos = Self.GlobalPosition;
        if (!arena.IsSolid(pos)) return;

        float step = 0.5f * Units.Px;
        Rect2 inner = arena.Bounds.Grow(-Self.Radius);
        for (float r = step; r <= 8f * Units.Px; r += step)
        {
            const int samples = 16;
            for (int i = 0; i < samples; i++)
            {
                Vector2 cand = pos + Vector2.FromAngle(Mathf.Tau * i / samples) * r;
                if (!inner.HasPoint(cand)) continue;
                if (IsClearForBoss(arena, cand))
                {
                    Self.Teleport(cand);
                    return;
                }
            }
        }
        Self.Teleport(ArenaCenter);
    }

    bool IsClearForBoss(Arena arena, Vector2 p)
    {
        if (arena.IsSolid(p)) return false;
        float probe = Self.Radius * 0.85f;
        for (int i = 0; i < 8; i++)
            if (arena.IsSolid(p + Vector2.FromAngle(Mathf.Tau * i / 8) * probe)) return false;
        return true;
    }

    void StartLock()
    {
        lockPending = false;
        LockIndex = nextLockIndex;
        nextLockIndex++;
        actionEpoch++;
        steps.Clear();
        running = false;
        TelegraphTint = null;
        AudioManager.Instance?.StopCombatLoops();
        SetAirborne(false);
        Self.Sprite.Offset = Vector2.Zero;
        ContactDamage = true;
        ContactScale = 1f;
        Invulnerable = true;
        InLock = true;
        LockSequence();
        Then(0f, () => { Invulnerable = false; InLock = false; idleTimer = IdleGap; });
    }

    /// <summary>Modo Sandbox (#23): ajusta HP ao próximo marco e dispara a Trava de Fase imediatamente.</summary>
    public bool DebugForceNextLock()
    {
        if (Self == null || Self.IsDead || InLock || !HasPendingLock) return false;
        float targetHp = Self.MaxHp * LockThresholds[nextLockIndex];
        if (Self.Hp > targetHp) Self.SetHpForDebug(targetHp);
        StartLock();
        return true;
    }

    /// <summary>Modo Sandbox (#23): reduz o HP abaixo do limiar (&lt;40%) e ativa o estado de Fúria imediatamente.</summary>
    public bool DebugForceFury()
    {
        if (Self == null || Self.IsDead) return false;
        float targetHp = Self.MaxHp * Mathf.Max(0.05f, FuryThreshold - 0.02f);
        if (Self.Hp > targetHp) Self.SetHpForDebug(targetHp);
        float hpRatio = Self.MaxHp > 0f ? Self.Hp / Self.MaxHp : 0f;
        while (nextLockIndex < LockThresholds.Length && LockThresholds[nextLockIndex] >= hpRatio)
            nextLockIndex++;
        lockPending = false;
        if (InLock)
        {
            actionEpoch++;
            steps.Clear();
            running = false;
            TelegraphTint = null;
            AudioManager.Instance?.StopCombatLoops();
            SetAirborne(false);
            Self.Sprite.Offset = Vector2.Zero;
            ContactDamage = true;
            ContactScale = 1f;
            Invulnerable = false;
            InLock = false;
            idleTimer = 0.2f;
        }
        else if (Invulnerable)
        {
            Invulnerable = false;
        }
        if (!Fury)
        {
            Fury = true;
            OnFury();
        }
        return true;
    }

    public override float FilterDamage(float amount)
    {
        if (Invulnerable) return 0f;
        float effective = EnemyRules.ApplyDpsCap(takenThisSecond, amount, Data.BossDpsCap);
        takenThisSecond += amount;
        if (nextLockIndex < LockThresholds.Length)
        {
            float frac = LockThresholds[nextLockIndex];
            effective = EnemyRules.ClampToLock(Self.Hp, Self.MaxHp, frac, effective);
            if (Self.Hp - effective <= Self.MaxHp * frac + 0.01f)
            {
                lockPending = true;
                Invulnerable = true; // a barra trava no marco já neste golpe
            }
        }
        return effective;
    }

    public override void OnDeath()
    {
        actionEpoch++;
        Airborne = false;
        lockPending = false;
        TelegraphTint = null;
        AudioManager.Instance?.StopCombatLoops();
        var gm = GameManager.Instance;
        if (gm != null && gm.EnemySandboxActive && gm.SandboxStageToRun <= 0)
            AudioManager.Instance?.PlayMainMusic();
        // Os reforços (vivos e pendentes nas portas) somem com o chefe para a sala fechar sem caça aos restos nem portas abrindo após a morte.
        defeated = true;
        HordeDirector.Instance?.CancelDoorSummons(this);
        pendingSummons = 0;
        var copy = summons.ToArray();
        summons.Clear();
        foreach (var e in copy)
            if (e != null && GodotObject.IsInstanceValid(e) && !e.IsDead) e.Kill();
    }

    public override void Draw(CanvasItem canvas)
    {
        if (!Invulnerable) return;
        // Escudo giratório de cartas acima do sprite: indica que tiros não causam dano.
        float r = Mathf.Max(Self.Radius * 1.25f, Self.VisualRadius + 8f);
        canvas.DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 48, new Color(0f, 0f, 0f, 0.55f), 5.5f);
        canvas.DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 48, new Color(1f, 0.85f, 0.3f, 0.85f), 3f);
        for (int i = 0; i < 8; i++)
        {
            Vector2 c = Vector2.FromAngle(shieldAngle + Mathf.Tau * i / 8) * r;
            canvas.DrawRect(new Rect2(c - new Vector2(7f, 10f), new Vector2(14f, 20f)), new Color(1f, 0.85f, 0.3f, 0.92f));
        }
    }

    // ---------- Utilitários dos ataques ----------

    protected Vector2 PlayerPos => Player != null ? Player.GlobalPosition : Self.GlobalPosition;
    protected float Speed => Self.MoveSpeed * (Fury ? 1.3f : 1f);
    protected float Hit(float scale) => Data.ContactDamage * Self.DamageMultiplier * scale;

    protected Vector2 ArenaCenter
    {
        get
        {
            var a = Arena.Instance;
            return a != null ? a.Bounds.GetCenter() : Self.GlobalPosition;
        }
    }

    protected void HurtPlayerInCircle(Vector2 center, float radiusPx, float damage)
    {
        // Golpe de área dos bosses: treme sempre, mesmo se o jogador desviou.
        GameFeel.Shake(10f, 0.3f);
        GameFeel.WorldBurst(Self, center, new Color(1f, 0.35f, 0.2f), 30, 380f);
        var p = Player;
        if (p != null && EnemyRules.InCircle(p.GlobalPosition, center, radiusPx + p.RadiusPx)) p.TakeDamage(damage);
    }

    protected void FireFan(Vector2 aim, int count, float spread, float speed, Color color)
    {
        foreach (var d in EnemyRules.FanDirections(aim, count, spread))
            EnemyProjectile.Fire(Self, Self.GlobalPosition, d, speed, Data.ProjectileDamage * Self.DamageMultiplier, color);
    }

    /// <summary>Investida em linha com direção fixa: aviso e depois corrida até a parede; acerta o jogador 1x na passagem.</summary>
    protected void ChargeAttack(Vector2 dir, float warnSeconds, float speedUnits, float maxUnits, float damageScale, float stunSeconds, string chargeAnim = null, string stunAnim = null, bool kingSfx = false) =>
        ChargeAttack(() => dir, warnSeconds, speedUnits, maxUnits, damageScale, stunSeconds, chargeAnim, stunAnim, kingSfx);

    /// <summary>Investida em linha: calcula origem, direção e alcance no início do aviso para respeitar a ordem da fila.</summary>
    protected void ChargeAttack(Func<Vector2> getDir, float warnSeconds, float speedUnits, float maxUnits, float damageScale, float stunSeconds, string chargeAnim = null, string stunAnim = null, bool kingSfx = false)
    {
        Vector2 dir = Vector2.Right;
        float chargeTime = 0.15f;
        bool hitDone = false;

        Then(warnSeconds, () =>
        {
            Vector2 from = Self.GlobalPosition;
            Vector2 rawDir = getDir != null ? getDir() : Vector2.Right;
            dir = rawDir.LengthSquared() > 1e-6f ? rawDir.Normalized() : Vector2.Right;
            float len = FreeDistance(from, dir, maxUnits * Units.Px);
            chargeTime = len / (speedUnits * Units.Px) + 0.15f;
            hitDone = false;
            Telegraph.Line(Self, from, from + dir * len, Self.Radius, warnSeconds, null, CancelOnChange());
        });
        Then(0f, () =>
        {
            SetStepTime(chargeTime);
            ContactDamage = false;
            if (kingSfx) AudioManager.Instance?.StartKingFoots();
            if (chargeAnim != null) Self.PlaySpecialAnim(chargeAnim, chargeTime);
        }, (dt, toPlayer) =>
        {
            var p = Player;
            if (!hitDone && p != null && toPlayer.Length() <= Self.Radius + p.RadiusPx)
            {
                hitDone = true;
                p.TakeDamage(Hit(damageScale), isContact: true);
            }
            if (FreeDistance(Self.GlobalPosition, dir, Self.Radius + 0.4f * Units.Px) <= 0.35f * Units.Px) EndStep();
            return dir * speedUnits * Units.Px;
        });
        Then(stunSeconds, () =>
        {
            ContactDamage = true;
            if (stunAnim != null) Self.PlaySpecialAnim(stunAnim, stunSeconds);
            if (kingSfx) AudioManager.Instance?.PlayKingStop();
            else AudioManager.Instance?.PlayEnemyHit();
        });
    }

    /// <summary>Reforços pelas portas (sem $ e sem drop), respeitando o teto simultâneo (vivos + pendentes nas portas).</summary>
    protected void Summon(EnemyKind kind, int count, int maxAlive)
    {
        summons.RemoveAll(e => e == null || !GodotObject.IsInstanceValid(e) || e.IsDead);
        int n = EnemyRules.SummonRoom(summons.Count + pendingSummons, count, maxAlive);
        if (n <= 0) return;

        var director = HordeDirector.Instance;
        if (director != null)
        {
            pendingSummons += n;
            if (director.SummonAtDoors(
                kind,
                n,
                e =>
                {
                    pendingSummons = Mathf.Max(0, pendingSummons - 1);
                    if (defeated) e.Kill();
                    else summons.Add(e);
                },
                owner: this,
                onCancelled: () => pendingSummons = Mathf.Max(0, pendingSummons - 1)))
                return;
            pendingSummons = Mathf.Max(0, pendingSummons - n);
        }

        var data = EnemyCatalog.Load(kind);
        if (data == null || EnemySpawner.Instance == null) return;
        var summon = EnemyData.CreateSummon(data);
        for (int i = 0; i < n; i++)
        {
            Vector2 pos = Self.GlobalPosition + Vector2.FromAngle(Mathf.Tau * i / n) * (Self.Radius + 0.8f * Units.Px);
            if (Arena.Instance != null && Arena.Instance.IsSolid(pos)) pos = Self.GlobalPosition;
            summons.Add(EnemySpawner.Instance.Spawn(summon, pos, 1f, isExtra: true, damageMultiplier: Self.DamageMultiplier));
        }
    }
}
