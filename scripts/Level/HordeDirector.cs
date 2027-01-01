using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Fases da campanha: cada fase tem uma horda finita saindo das portas laterais. Fases múltiplas de 5
/// (5, 10 e 15) trazem mini-horda de aquecimento seguida de Boss.
/// </summary>
public partial class HordeDirector : Node
{
    enum Phase { Break, Horde, BossIncoming, BossFight, Done }

    public static HordeDirector Instance { get; private set; }

    [ExportGroup("Inimigos")]
    [Export] public Godot.Collections.Array<EnemyData> CommonTypes { get; set; }
    [Export] public EnemyData FichaType { get; set; }
    [Export] public EnemyData FichonaType { get; set; }
    [Export] public EnemyData ChampanheType { get; set; }
    [Export] public EnemyData EspadasType { get; set; }
    [Export] public EnemyData OurosType { get; set; }
    [Export] public EnemyData PausType { get; set; }
    [Export] public EnemyData CopasType { get; set; }
    /// <summary>Dourado: drop de ficha garantido.</summary>
    [Export] public EnemyData EliteType { get; set; }
    /// <summary>Base do boss; o HP vem da fase (RoundRules.BossHp).</summary>
    [Export] public EnemyData BossType { get; set; }

    /// <summary>Chance de drop de pontos dos comuns na fase (o "XP" da horda).</summary>
    [Export(PropertyHint.Range, "0,1")] public float CommonPointsDropChance { get; set; } = 0.25f;
    /// <summary>$ por round limpo legado (quando RoomClearDollars == 0 em sala normal).</summary>
    [Export] public int RoundClearDollars { get; set; } = 10;

    [ExportGroup("Campanha")]
    [Export(PropertyHint.Range, "1,15")] public int StartStage { get; set; } = 1;
    [Export(PropertyHint.Range, "1,15")] public int EndStage { get; set; } = CampaignRules.TotalStages;
    [Export] public Node2D BossSpawnPoint { get; set; }

    [ExportGroup("Ritmo")]
    /// <summary>Pausa entre fases (s).</summary>
    [Export] public float BreakTime { get; set; } = 3f;
    /// <summary>Pausa dramática entre a mini-horda e a entrada do boss (s).</summary>
    [Export] public float BossDelay { get; set; } = 2f;
    /// <summary>Índices (0-based) das portas perto do spawn do jogador.</summary>
    [Export] public Godot.Collections.Array<int> LowerDoors { get; set; } = new() { 2, 5 };
    [Export] public float LowerDoorDelay { get; set; } = 2.5f;

    [ExportGroup("Sala")]
    [Export] public Node DoorsRoot { get; set; }
    [Export] public ExitDoor Exit { get; set; }
    [Export] public string StageLabel { get; set; } = "ATO 1 — FASE 1/5";

    [Signal] public delegate void RoundStartedEventHandler(int round, bool boss);
    [Signal] public delegate void ClearedEventHandler();

    public int Round { get; private set; }
    /// <summary>Velocidade dos inimigos da fase atual (DifficultyRules); lida pelo Enemy no spawn.</summary>
    public float EnemySpeedMultiplier { get; private set; } = 1f;
    /// <summary>Liberados para as portas mas ainda não nascidos (contam no teto de vivos).</summary>
    int queued;
    float hordeClock;
    public int Rounds => Mathf.Max(1, EndStage - StartStage + 1);
    public bool IsSingleStage => StartStage >= EndStage;
    public StageSpec CurrentStageSpec => stageSpec;
    public bool IsBossRound => RoundRules.IsBossRound(Round);
    public bool InBreak => phase == Phase.Break;
    /// <summary>Inimigos que ainda faltam nesta fase (inclui Trocos pré-contados, fila de portas e boss).</summary>
    public int Remaining => Mathf.Max(0, roundTotal - roundKilled);
    public bool AllSpawned => phase != Phase.Break && roundSpawned >= roundTotal;
    public bool IsCleared => phase == Phase.Done;
    /// <summary>True em fases de chefão enquanto o chefão ainda não entrou ou segue vivo (pode invocar reforços).</summary>
    public bool HasLivingOrPendingBoss
    {
        get
        {
            if (!spec.Boss) return false;
            if (phase == Phase.Horde || phase == Phase.BossIncoming) return true;
            var spawner = EnemySpawner.Instance;
            if (spawner == null) return false;
            for (int i = 0; i < spawner.Active.Count; i++)
            {
                var e = spawner.Active[i];
                if (GodotObject.IsInstanceValid(e) && !e.IsDead && e.Data != null && e.Data.IsBoss)
                    return true;
            }
            return false;
        }
    }
    /// <summary>Setas vermelhas dos últimos inimigos só aparecem quando não há mais spawns/splits nem chefão ativo.</summary>
    public bool CanShowLastEnemyPointers(int maxPointers) =>
        phase != Phase.Break && phase != Phase.Done &&
        ShouldShowLastEnemyPointers(AllSpawned, Remaining, maxPointers, HasLivingOrPendingBoss);

    public static bool ShouldShowLastEnemyPointers(bool allSpawned, int remaining, int maxPointers, bool hasLivingOrPendingBoss) =>
        allSpawned && remaining > 0 && remaining <= maxPointers && !hasLivingOrPendingBoss;

    /// <summary>True quando uma fase específica (1..15) está sendo executada dentro do Modo Sandbox.</summary>
    public bool IsSandboxStageRunning => sandboxStageMode && phase != Phase.Done;

    bool sandboxStageMode;

    readonly struct PlannedSpawn
    {
        public readonly EnemyData Data;
        public readonly int SplitCount;
        public PlannedSpawn(EnemyData data, int splitCount)
        {
            Data = data;
            SplitCount = splitCount;
        }
    }

    readonly RandomNumberGenerator rng = new RandomNumberGenerator();
    readonly Dictionary<EnemyKind, EnemyData> kindLookup = new Dictionary<EnemyKind, EnemyData>();
    List<SpawnDoor> doors;
    List<HordeEntry> plan;
    List<PlannedSpawn> plannedSpawns;
    RoundSpec spec;
    StageSpec stageSpec;
    Phase phase = Phase.Break;
    int next, roundTotal, plannedHordeTotal, roundSpawned, roundKilled, extraSpawned;
    float timer, commonDollarRate, commonDollarAcc, stageFloorDropScale = 1f;

    public override void _Ready()
    {
        Instance = this;
        rng.Randomize();
        doors = DoorsRoot.GetChildren().OfType<SpawnDoor>().ToList();
        // PDF: comuns não soltam ficha (só Dourados e bosses). Mais drop de pontos.
        var commons = new Godot.Collections.Array<EnemyData>();
        if (CommonTypes != null)
        {
            foreach (var t in CommonTypes)
                commons.Add(NormalizeCommon(t));
        }
        CommonTypes = commons;

        RegisterKind(EnemyKind.Ficha, FichaType);
        RegisterKind(EnemyKind.Fichona, FichonaType);
        RegisterKind(EnemyKind.Champanhe, ChampanheType);
        RegisterKind(EnemyKind.CartaEspadas, EspadasType);
        RegisterKind(EnemyKind.CartaOuros, OurosType);
        RegisterKind(EnemyKind.CartaPaus, PausType);
        RegisterKind(EnemyKind.CartaCopas, CopasType);

        var gm = GameManager.Instance;
        if (gm != null && gm.EnemySandboxActive)
        {
            var sceneRoot = GetTree()?.CurrentScene;
            if (sceneRoot != null && sceneRoot.GetNodeOrNull("EnemySandboxUI") == null)
                sceneRoot.CallDeferred(Node.MethodName.AddChild, new EnemySandboxUI { Name = "EnemySandboxUI" });

            if (gm.SandboxStageToRun <= 0)
            {
                // Modo Sandbox livre (#23): mantém portas e catálogo registrados para reforços de Boss, mas sem horda automática.
                SetSandboxStageScale(1);
                StageLabel = "SANDBOX / DEBUG";
                SetProcess(false);
                AudioManager.Instance?.PlayMainMusic();
                return;
            }

            // Modo Sandbox executando fase real específica (1..15): roda horda/boss completo e permanece no mapa ao concluir.
            sandboxStageMode = true;
            StartStage = gm.SandboxStageToRun;
            EndStage = gm.SandboxStageToRun;
        }
        else if (gm != null)
        {
            if (!gm.CampaignActive && StartStage == 1 && EndStage == CampaignRules.TotalStages)
                gm.ActivateCampaignAt(1);
            if (gm.CampaignActive)
            {
                StartStage = gm.CurrentStage;
                EndStage = gm.CurrentStage;
            }
        }

        int initialStage = Mathf.Clamp(StartStage, 1, CampaignRules.TotalStages);
        EndStage = Mathf.Clamp(EndStage, initialStage, CampaignRules.TotalStages);
        StartStage = initialStage;
        Round = initialStage - 1;
        stageSpec = CampaignRules.ForStage(initialStage);
        StageLabel = sandboxStageMode ? $"SANDBOX · {stageSpec.StageLabel}" : stageSpec.StageLabel;

        AudioManager.Instance?.PlayMainMusic(); // reiniciar no meio de um boss volta à trilha normal
        if (!sandboxStageMode) gm?.SaveStageCheckpoint(); // checkpoint de entrada da fase; nada do combate é salvo depois
        EnemySpawner.Instance.EnemyRemoved += OnEnemyRemoved;
        EnemySpawner.Instance.ExtraEnemySpawned += OnExtraEnemySpawned;
        EnemySpawner.Instance.PrecountedEnemySpawned += OnPrecountedEnemySpawned;
        timer = 0.5f; // primeira fase começa quase de imediato
    }

    EnemyData NormalizeCommon(EnemyData source)
    {
        var c = source.CloneWithSharedFrames();
        c.ChipDropChance = 0f;
        c.PointsDropChance = CommonPointsDropChance;
        return c;
    }

    /// <summary>Sem export na cena, carrega o .tres padrão do tipo (as 4 cartas entram sem editar as arenas).</summary>
    void RegisterKind(EnemyKind kind, EnemyData source)
    {
        source ??= EnemyCatalog.Load(kind);
        if (source != null) kindLookup[kind] = NormalizeCommon(source);
    }

    /// <summary>Usado pelo Modo Sandbox (#23) para calibrar reforços de Boss pela escala da fase selecionada.</summary>
    public void SetSandboxStageScale(int stage)
    {
        int s = Mathf.Clamp(stage, 1, CampaignRules.TotalStages);
        stageSpec = CampaignRules.ForStage(s);
        spec = RoundRules.For(s);
        EnemySpeedMultiplier = 1f;
    }

    bool IsActiveCombatPhase() => phase == Phase.Horde || phase == Phase.BossIncoming || phase == Phase.BossFight;

    /// <summary>Cancela qualquer inimigo ainda na fila das portas laterais, desconta de roundTotal e fecha as portas.</summary>
    public int ClearPendingDoors()
    {
        int cancelledTotal = 0;
        int cancelledHorde = 0;
        if (doors != null)
        {
            for (int i = 0; i < doors.Count; i++)
            {
                if (doors[i] == null) continue;
                cancelledTotal += doors[i].ClearPending(out int horde);
                cancelledHorde += horde;
            }
        }
        queued = 0;
        if (cancelledTotal > 0 && IsActiveCombatPhase())
        {
            roundTotal = Mathf.Max(roundKilled, roundTotal - cancelledTotal);
            if (cancelledHorde > 0)
                plannedHordeTotal = Mathf.Max(0, plannedHordeTotal - cancelledHorde);
            EvaluateRoundProgress();
        }
        return cancelledTotal;
    }

    /// <summary>Cancela reforços pendentes nas portas pertencentes a <paramref name="owner"/> (ex.: Boss derrotado) e desconta de roundTotal.</summary>
    public int CancelDoorSummons(object owner)
    {
        if (owner == null || doors == null) return 0;
        int cancelledTotal = 0;
        for (int i = 0; i < doors.Count; i++)
        {
            if (doors[i] == null) continue;
            cancelledTotal += doors[i].CancelByTag(owner);
        }
        if (cancelledTotal > 0 && IsActiveCombatPhase())
        {
            roundTotal = Mathf.Max(roundKilled, roundTotal - cancelledTotal);
            EvaluateRoundProgress();
        }
        return cancelledTotal;
    }

    /// <summary>
    /// Reforços de boss pelas portas (Guarda da Corte, Decreto, Lacaios): $0, sem drop, nunca Dourados.
    /// Entram no total da fase já na fila, para a sala não fechar com porta pendente. Retorna false se o tipo não existe ou não há portas.
    /// </summary>
    public bool SummonAtDoors(EnemyKind kind, int count, System.Action<Enemy> onSpawned, object owner = null, System.Action onCancelled = null)
    {
        if (count <= 0 || doors == null || doors.Count == 0 || !kindLookup.TryGetValue(kind, out var source)) return false;
        var data = EnemyData.CreateSummon(source);
        bool activeCombat = IsActiveCombatPhase();
        for (int i = 0; i < count; i++)
        {
            int splitCount = RollPlannedSplitCount(data);
            int weight = 1 + splitCount;
            if (activeCombat) roundTotal += weight;
            var door = doors[rng.RandiRange(0, doors.Count - 1)];
            door.Enqueue(d =>
            {
                var e = EnemySpawner.Instance.Spawn(data, d.SpawnPosition, spec.HpMultiplier, damageMultiplier: spec.DamageMultiplier);
                if (splitCount > 0) e.SetPlannedSplit(splitCount, precountedInTotal: activeCombat);
                e.SetEntry(d.EntryPosition);
                if (activeCombat) roundSpawned++;
                onSpawned?.Invoke(e);
            }, countWeight: activeCombat ? weight : 0, tag: owner, countsAsQueued: false, onCancelled: onCancelled);
        }
        return true;
    }

    public override void _ExitTree()
    {
        if (EnemySpawner.Instance != null)
        {
            EnemySpawner.Instance.EnemyRemoved -= OnEnemyRemoved;
            EnemySpawner.Instance.ExtraEnemySpawned -= OnExtraEnemySpawned;
            EnemySpawner.Instance.PrecountedEnemySpawned -= OnPrecountedEnemySpawned;
        }
        if (Instance == this) Instance = null;
    }

    public override void _Process(double delta)
    {
        if (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused) return;
        float dt = (float)delta;

        switch (phase)
        {
            case Phase.Break:
                timer -= dt;
                if (timer <= 0f) StartRound(Round + 1);
                break;

            case Phase.Horde:
                ReleaseDue(dt);
                break;

            case Phase.BossIncoming:
                ReleaseDue(dt); // a horda continua chegando junto com o boss
                timer -= dt;
                if (timer <= 0f) SpawnBoss();
                break;

            case Phase.BossFight:
                ReleaseDue(dt);
                break;
        }
    }

    /// <summary>
    /// Solta a horda conforme o plano. Teto de vivos (DifficultyRules.MaxAlive): o atraso acumula e a
    /// fila sai assim que abrir vaga. Continua durante a luta contra o boss.
    /// </summary>
    void ReleaseDue(float dt)
    {
        hordeClock += dt;
        while (next < plan.Count && plan[next].Time <= hordeClock && EnemySpawner.Instance.Active.Count + queued < DifficultyRules.MaxAlive)
        {
            queued++;
            Release(next++);
        }
    }

    void StartRound(int round)
    {
        Round = round;
        AchievementEngine.ResetBossFightTracking();
        stageSpec = CampaignRules.ForStage(round);
        spec = DifficultyRules.Apply(RoundRules.For(round));
        EnemySpeedMultiplier = DifficultyRules.SpeedScale(round);
        if (!sandboxStageMode && !(GameManager.Instance?.TutorialActive ?? false))
        {
            var openBarDrink = GameManager.Instance?.ConsumePendingOpenBarAnnouncement();
            if (openBarDrink.HasValue && PlayerController.Instance != null && IsInstanceValid(PlayerController.Instance))
                GameFeel.FloatingText(PlayerController.Instance, PlayerController.Instance.GlobalPosition + new Vector2(0f, -32f),
                    $"+1 {DrinkRules.Name(openBarDrink.Value)} (Open Bar)!", GameFeel.Gold);
        }
        StageLabel = sandboxStageMode ? $"SANDBOX · {stageSpec.StageLabel}" : stageSpec.StageLabel;
        if (Arena.Instance != null && (Arena.Instance.IsBossArena || Arena.Instance.ActNumber != stageSpec.Act))
            Arena.Instance.ApplyActTheme(stageSpec.Act);

        plan = HordePlan.Build(spec.Count, spec.Duration, doors.Count, spec.Elites, LowerDoors.ToList(), LowerDoorDelay, rng);
        next = roundSpawned = roundKilled = extraSpawned = queued = 0;
        hordeClock = 0f;
        int commonCount = Mathf.Max(1, spec.Count - spec.Elites);
        commonDollarRate = (float)DifficultyRules.CommonDollarBudget(stageSpec) / commonCount;
        commonDollarAcc = 0f;
        stageFloorDropScale = DifficultyRules.FloorDropScale(stageSpec, spec.Count);

        // Pré-sorteia todos os inimigos e os "Trocos" (Fichonas) já no início da fase:
        // assim a contagem INIMIGOS começa exata e só decrementa (nunca sobe ao dividir Fichona).
        plannedSpawns = new List<PlannedSpawn>(plan.Count);
        int plannedSplits = 0;
        for (int i = 0; i < plan.Count; i++)
        {
            var data = BuildPlannedEnemyData(plan[i]);
            int splitCount = RollPlannedSplitCount(data);
            plannedSpawns.Add(new PlannedSpawn(data, splitCount));
            plannedSplits += splitCount;
        }
        plannedHordeTotal = spec.Count + plannedSplits;
        roundTotal = plannedHordeTotal + (spec.Boss ? 1 : 0);
        timer = 0f;
        phase = Phase.Horde;
        // Rainha e Rei Tigre: a trilha deles só entra quando aparecem (SpawnBoss).
        if (spec.Boss && stageSpec.Boss == BossKind.MaquinaCacaNiquel) AudioManager.Instance?.PlayBossMusic(stageSpec.Boss);
        else AudioManager.Instance?.PlayMainMusic();
        EmitSignal(SignalName.RoundStarted, round, spec.Boss);
    }

    int RollPlannedSplitCount(EnemyData data)
    {
        if (data == null || data.SplitEnemy == null || data.SplitMaxCount <= 0) return 0;
        int min = Mathf.Max(1, data.SplitMinCount);
        int max = Mathf.Max(min, data.SplitMaxCount);
        return rng.RandiRange(min, max);
    }

    EnemyData BuildPlannedEnemyData(HordeEntry entry)
    {
        var baseType = ResolveEnemyDataForStage(stageSpec);
        if (entry.Elite)
            return EnemyData.CreateGoldenVariant(baseType);

        var type = baseType.CloneWithSharedFrames();
        commonDollarAcc += commonDollarRate;
        if (commonDollarAcc >= 0.9999f)
        {
            commonDollarAcc -= 1f;
            type.Dollars = 1;
        }
        else
        {
            type.Dollars = 0;
        }
        type.HealDropChance *= stageFloorDropScale;
        type.DrinkDropChance *= stageFloorDropScale;
        type.PointsDropChance *= stageFloorDropScale;
        return type;
    }

    void Release(int index)
    {
        var entry = plan[index];
        var planned = plannedSpawns[index];
        int weight = 1 + planned.SplitCount;
        doors[entry.Door].Enqueue(door =>
        {
            var enemy = EnemySpawner.Instance.Spawn(planned.Data, door.SpawnPosition, spec.HpMultiplier, damageMultiplier: spec.DamageMultiplier);
            if (planned.SplitCount > 0) enemy.SetPlannedSplit(planned.SplitCount, precountedInTotal: true);
            enemy.SetEntry(door.EntryPosition);
            roundSpawned++;
            queued = Mathf.Max(0, queued - 1);
        }, countWeight: weight, tag: null, countsAsQueued: true);
    }

    EnemyData ResolveEnemyDataForStage(StageSpec s)
    {
        if (kindLookup.Count > 0 && s.SpawnWeights != null)
        {
            int availableTotal = 0;
            for (int i = 0; i < s.SpawnWeights.Count; i++)
            {
                if (kindLookup.ContainsKey(s.SpawnWeights[i].Kind))
                    availableTotal += Mathf.Max(0, s.SpawnWeights[i].Weight);
            }
            if (availableTotal > 0)
            {
                int roll = rng.RandiRange(0, availableTotal - 1);
                int acc = 0;
                for (int i = 0; i < s.SpawnWeights.Count; i++)
                {
                    var w = s.SpawnWeights[i];
                    if (!kindLookup.TryGetValue(w.Kind, out var candidate)) continue;
                    acc += Mathf.Max(0, w.Weight);
                    if (roll < acc) return candidate;
                }
            }
        }
        return CommonTypes[rng.RandiRange(0, CommonTypes.Count - 1)];
    }

    /// <summary>O boss entra pela porta mais longe do jogador, para dar tempo de ler a entrada.</summary>
    void SpawnBoss()
    {
        phase = Phase.BossFight;
        // Rainha (F5), Rei Tigre (F10) e Máquina de Caça-Níquel (F15, chefe final). BossType da cena é o fallback.
        var source = EnemyCatalog.LoadBoss(stageSpec.Boss) ?? BossType;
        var data = source.CloneWithSharedFrames();
        data.MaxHp = spec.BossHp;
        data.BossDpsCap = stageSpec.BossDpsCap;
        data.FixedHp = true;
        data.GuaranteedChip = spec.BossChips > 0;
        data.ChipDrops = spec.BossChips;
        data.Dollars = spec.BossDollars;

        // O boss sai diretamente pela porta superior (Saída) para entrar em campo imediatamente.
        float inset = data.Scale * 0.5f + 0.6f;
        Vector2 spawnPos = Exit != null
            ? Exit.GlobalPosition + new Vector2(0f, inset * Units.Px)
            : (BossSpawnPoint != null ? BossSpawnPoint.GlobalPosition : Vector2.Zero);
        Vector2 entryTarget = BossSpawnPoint != null
            ? BossSpawnPoint.GlobalPosition
            : spawnPos + new Vector2(0f, 2.5f * Units.Px);
        var boss = EnemySpawner.Instance.Spawn(data, spawnPos, 1f, damageMultiplier: spec.DamageMultiplier);
        boss.SetEntry(entryTarget);
        roundSpawned++;
        if (!sandboxStageMode) AchievementEngine.OnBossSpawned(stageSpec.Boss);
        EnemySpawner.Instance.AnnounceBoss(stageSpec.Boss);
    }

    void OnExtraEnemySpawned()
    {
        if (phase != Phase.Horde && phase != Phase.BossIncoming && phase != Phase.BossFight) return;
        roundTotal++;
        roundSpawned++;
        if (phase == Phase.Horde) extraSpawned++;
    }

    void OnPrecountedEnemySpawned()
    {
        if (phase != Phase.Horde && phase != Phase.BossIncoming && phase != Phase.BossFight) return;
        // Já incluído em roundTotal no início da fase: só avança roundSpawned para liberar AllSpawned no momento exato.
        roundSpawned++;
    }

    /// <summary>Desconta splits pré-contados caso uma Fichona seja removida silenciosamente sem se dividir.</summary>
    public void OnPrecountedSplitCancelled(int cancelledCount)
    {
        if (cancelledCount <= 0 || !IsActiveCombatPhase()) return;
        roundTotal = Mathf.Max(roundKilled, roundTotal - cancelledCount);
        if (phase == Phase.Horde)
            plannedHordeTotal = Mathf.Max(0, plannedHordeTotal - cancelledCount);
    }

    void OnEnemyRemoved()
    {
        if (!IsActiveCombatPhase()) return;
        roundKilled++;
        EvaluateRoundProgress();
    }

    void EvaluateRoundProgress()
    {
        if (!IsActiveCombatPhase()) return;

        // O boss entra no meio da horda (DifficultyRules.BossEntryFraction) e luta junto com o resto dela.
        if (phase == Phase.Horde && spec.Boss && roundKilled >= DifficultyRules.BossEntryKills(plannedHordeTotal))
        {
            phase = Phase.BossIncoming;
            timer = BossDelay;
            return;
        }
        if (phase == Phase.BossIncoming) return;
        if (roundKilled < roundTotal) return;
        // Na derrota do boss só a fanfarra toca; a própria trava devolve a música.
        bool bossFanfare = GameManager.Instance.IsBossIntro;
        if (!bossFanfare) AudioManager.Instance?.PlayStageClear();

        int clearDollars = spec.RoomClearDollars > 0 ? spec.RoomClearDollars : (spec.Boss ? 0 : RoundClearDollars);
        if (clearDollars > 0) GameManager.Instance.AddDollars(clearDollars);
        if (spec.Boss && !bossFanfare) AudioManager.Instance?.PlayMainMusic();

        if (Round >= EndStage)
        {
            phase = Phase.Done;
            Drop.StartCollectAllChips();
            if (sandboxStageMode)
            {
                // No Sandbox, concluir a fase mantém o jogador no mapa atual sem forçar saída.
                HUD.Instance?.ShowBanner($"FASE {Round} CONCLUÍDA (SANDBOX)\nVOCÊ PERMANECE NO MAPA", CasinoUiTheme.Emerald, 3.5f);
                return;
            }
            AchievementEngine.OnStageCleared(Round);
            Exit?.Open();
            EmitSignal(SignalName.Cleared);
            return;
        }
        phase = Phase.Break;
        timer = BreakTime;
    }

    /// <summary>Sandbox: encerra imediatamente a fase em andamento, limpando portas, inimigos (sem Troco) e permanecendo no mapa.</summary>
    public void DebugFinishStageNow()
    {
        phase = Phase.Done;
        plan = null;
        plannedSpawns = null;
        next = 0;
        GameManager.Instance?.AbortBossFreeze();
        ClearPendingDoors();
        roundKilled = roundTotal;
        SetProcess(false);

        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            int guard = 0;
            while (spawner.Active.Count > 0 && guard++ < 16)
            {
                var copy = new List<Enemy>(spawner.Active);
                for (int i = 0; i < copy.Count; i++)
                    if (IsInstanceValid(copy[i]) && !copy[i].IsDead) copy[i].Kill();
            }
        }
        var root = GetTree()?.CurrentScene;
        if (root != null)
        {
            foreach (Node child in root.GetChildren())
                if (child is EnemyProjectile || child is ChampagnePuddle || child is Telegraph) child.QueueFree();
        }
        Drop.StartCollectAllChips();
        AudioManager.Instance?.PlayMainMusic();
        AudioManager.Instance?.PlayStageClear();
        HUD.Instance?.ShowBanner("FASE ENCERRADA IMEDIATAMENTE (SANDBOX)", CasinoUiTheme.Cyan, 3.0f);
    }
}
