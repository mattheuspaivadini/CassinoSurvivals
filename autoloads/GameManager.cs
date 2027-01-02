using System;
using System.Linq;
using Godot;

public enum GameState { Playing, Paused, GameOver, Victory }

/// <summary>Estado global da partida: pontos, fichas, tempo, pausa e fim de jogo. A UI só escuta os signals.</summary>
public partial class GameManager : Node
{
    public const string CutsceneScenePath = "res://scenes/Cutscene.tscn";
    public const string MainMenuScenePath = "res://scenes/MainMenu.tscn";
    public const string LoungeScenePath = "res://scenes/levels/SalaDescanso.tscn";
    public const string TutorialScenePath = "res://scenes/levels/Tutorial.tscn";
    public const string ChallengeScenePath = "res://scenes/levels/SalaDesafio.tscn";
    public const string VipClandestineScenePath = "res://scenes/levels/SalaVipClandestina.tscn";

    public static bool IsLoungeScenePath(string path) =>
        path == LoungeScenePath || path == VipClandestineScenePath;

    public static GameManager Instance { get; private set; }

    CanvasLayer transitionLayer;
    ColorRect transitionRect;
    bool transitioning;
    public bool IsTransitioning => transitioning;

    /// <summary>Segundos de partida até o Boss aparecer.</summary>
    [Export] public float BossSpawnTime { get; set; } = 300f;
    /// <summary>Pontos que também chamam o Boss antes do tempo (0 = desativado).</summary>
    [Export] public int BossScoreThreshold { get; set; } = 25000;

    [Signal] public delegate void ScoreChangedEventHandler(int score);
    [Signal] public delegate void ChipsChangedEventHandler(int chips);
    [Signal] public delegate void DollarsChangedEventHandler(int dollars);
    [Signal] public delegate void StreakChangedEventHandler(int streak);
    [Signal] public delegate void StateChangedEventHandler(int state); // GameState

    public int Score { get; private set; }
    /// <summary>Pontuação base sem multiplicador de dificuldade (sempre usada nos marcos de Fichas para justiça no Hardcore).</summary>
    public int ScoreBase => Score;
    public int Chips { get; private set; }
    /// <summary>$ ganhos nesta partida (vão para o saldo da Loja Externa no fim).</summary>
    public int RunDollars { get; private set; }
    /// <summary>Fichas convertidas em $ no fim da partida (Cash Out, $15 cada).</summary>
    public int CashedOutChips { get; private set; }
    public const int CashOutPerChip = 15;
    public int ScoreDollarBonus { get; private set; }
    public int HardcoreDollarBonus { get; private set; }
    public int ScoreMilestoneIndex { get; private set; }
    public const int ScorePerDollar = 100;
    public const float HardcoreDollarBonusFraction = 0.30f;
    public static readonly int[] ScoreChipMilestones = { 1500, 3500, 6500, 10500, 16000, 23000, 32000, 43000 };

    /// <summary>
    /// Retorna a pontuação necessária para o marco <paramref name="index"/> (base 0).
    /// Índices 0–7 cobrem os 3 Atos da campanha; acima de 43.000 pts o intervalo cresce ×1,25 (múltiplos de 500).
    /// </summary>
    public static int ScoreMilestoneAt(int index)
    {
        if (index < 0) return ScoreChipMilestones[0];
        if (index < ScoreChipMilestones.Length) return ScoreChipMilestones[index];
        int value = ScoreChipMilestones[ScoreChipMilestones.Length - 1];
        int interval = value - ScoreChipMilestones[ScoreChipMilestones.Length - 2]; // 11000
        for (int i = ScoreChipMilestones.Length; i <= index; i++)
        {
            interval = (int)Math.Round(interval * 1.25 / 500.0, MidpointRounding.AwayFromZero) * 500;
            value += interval;
        }
        return value;
    }
    DrinkType? pendingOpenBarDrinkAnnouncement;
    public int CommonKills { get; private set; }
    public int GoldenKills { get; private set; }
    public int BossKills { get; private set; }
    public int TotalKills => CommonKills + GoldenKills + BossKills;
    /// <summary>Abates consecutivos sem sofrer dano direto à vida (Streak "Mão Quente"). Zerado ao iniciar run e ao sofrer dano ao HP.</summary>
    public int StreakCount { get; private set; }
    /// <summary>Multiplicador de pontuação da fase com base no Streak: 0–14 = 1,00×; 15–29 = 1,25×; 30–49 = 1,50×; 50+ = 2,00× (JACKPOT).</summary>
    public float StreakMultiplier => GetStreakMultiplier(StreakCount);

    /// <summary>Faixas exatas do multiplicador de Streak (issue #146, Seção 13).</summary>
    public static float GetStreakMultiplier(int streak) =>
        streak >= 50 ? 2.00f : streak >= 30 ? 1.50f : streak >= 15 ? 1.25f : 1.00f;
    public float Elapsed { get; private set; }
    public GameState State { get; private set; }
    public int CurrentStage { get; private set; } = 1;
    public bool InLounge { get; private set; }
    public bool CampaignActive { get; private set; }
    /// <summary>Fase 0 — Tutorial jogável (#60): isolado de $, checkpoints e Almanaque; nunca roda no Hardcore.</summary>
    public bool TutorialActive { get; private set; }
    bool tutorialReturnToMenu;
    /// <summary>Modo Sandbox/Debug (#23): 100% desativado por padrão; só liga com a flag CLI --enemy-sandbox.</summary>
    public bool EnemySandboxActive { get; private set; }

    /// <summary>Exclusivo para testes isolados do --selfcheck (#116): valida travas reais de Sandbox e Tutorial.</summary>
    internal void SetTestIsolationFlags(bool sandbox, bool tutorial)
    {
        EnemySandboxActive = sandbox;
        TutorialActive = tutorial;
    }
    /// <summary>Fase (1..15) executada dentro do Modo Sandbox (0 = arena livre sem horda).</summary>
    public int SandboxStageToRun { get; private set; }
    /// <summary>Sandbox: pausa independente de inimigos/spawns/ataques e de armas do jogador (persiste entre salas do Sandbox).</summary>
    public bool SandboxPauseEnemies { get; private set; }
    public bool SandboxPauseWeapons { get; private set; }
    public bool IsSandboxEnemiesPaused => EnemySandboxActive && SandboxPauseEnemies;
    public bool IsSandboxWeaponsPaused => EnemySandboxActive && SandboxPauseWeapons;

    public void SetSandboxPause(bool enemies, bool weapons)
    {
        SandboxPauseEnemies = EnemySandboxActive && enemies;
        SandboxPauseWeapons = EnemySandboxActive && weapons;
        if (SandboxPauseEnemies) AudioManager.Instance?.StopCombatLoops();
    }
    /// <summary>Modo Hardcore (issue #30): desativa a Loja Externa, trava a Sorte em Nv 0 e remove a Imortalidade.</summary>
    public bool IsHardcoreMode => MetaProgress.HardcoreRun;
    /// <summary>ID do personagem selecionado para a próxima run (issue #126). Default: Dicehead.</summary>
    public string SelectedCharacterId { get; set; } = "dicehead";
    /// <summary>Indica se a cutscene deve levar à Fase 0 (Tutorial) antes da Fase 1 na 1ª run normal.</summary>
    public bool ShouldLaunchTutorialAfterCutscene => OnboardingGuide.ShouldStartTutorialPhase(OnboardingGuide.Completed, IsHardcoreMode);

    public static bool HasEnemySandboxFlag(string[] args) =>
        args != null && args.Contains("--enemy-sandbox");

    public bool IsBossTime =>
        Elapsed >= BossSpawnTime || (BossScoreThreshold > 0 && Score >= BossScoreThreshold);

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always; // o jogo pausa via SceneTree.Paused; o manager não
        BuildTransitionOverlay();

        string[] args = OS.GetCmdlineUserArgs();
        if (args.Contains("--selfcheck"))
        {
            CodexProgress.SuppressDefaultDiskSave = true;
            MetaProgress.SuppressDefaultDiskSave = true;
            DeveloperSettings.SuppressDefaultDiskSave = true;
            try { SelfCheck.Run(); GD.Print("selfcheck OK"); GetTree().Quit(); }
            catch (Exception e) { GD.PrintErr(e.Message); GetTree().Quit(1); }
            finally { EnemyCatalog.ClearCache(); }
            return;
        }
        AddChild(new AchievementToastOverlay { Name = "AchievementToastOverlay" });
        if (HasEnemySandboxFlag(args) && !args.Contains("--nosandbox"))
            CallDeferred(nameof(StartEnemySandbox));
    }

    public override void _ExitTree()
    {
        EnemyCatalog.ClearCache();
        CasinoUiTheme.ClearTextureCache();
        HUD.ClearTextureCache();
        GameFeel.ClearTextureCache();
        MaquinaCacaNiquelBrain.ClearTextureCache();
        RainhaBrain.ClearTextureCache();
        if (Instance == this) Instance = null;
    }

    public override void _Process(double delta)
    {
        if (State != GameState.Playing || transitioning) return;
        Elapsed += (float)delta;
        RunState.Tick((float)delta, tickDrinks: !InLounge);
    }

    public DrinkType? ConsumePendingOpenBarAnnouncement()
    {
        var d = pendingOpenBarDrinkAnnouncement;
        pendingOpenBarDrinkAnnouncement = null;
        return d;
    }

    public void AddScore(int amount, float multiplier = 1f)
    {
        if (amount <= 0) return;
        // Bônus de contexto (#117: Zona de Roleta Dourada, Holofote VIP) + Multiplicador de Streak (#146).
        // Arredonda para cima, nunca abaixo do valor base.
        int final = Mathf.CeilToInt(amount * multiplier * StreakMultiplier);
        Score += final;
        if (!TutorialActive && !EnemySandboxActive && State != GameState.GameOver && State != GameState.Victory)
        {
            while (ScoreBase >= ScoreMilestoneAt(ScoreMilestoneIndex))
            {
                ScoreMilestoneIndex++;
                AddChips(1);
                var p = PlayerController.Instance;
                if (p != null && GodotObject.IsInstanceValid(p))
                    GameFeel.FloatingText(p, p.GlobalPosition + new Vector2(0f, -34f), "JACKPOT DE PONTOS! +1 FICHA", GameFeel.Gold);
                AudioManager.Instance?.PlayJackpot();
            }
        }
        EmitSignal(SignalName.ScoreChanged, Score);
    }

    void SyncScoreMilestoneIndex()
    {
        ScoreMilestoneIndex = StreakCount = 0;
        while (ScoreBase >= ScoreMilestoneAt(ScoreMilestoneIndex))
            ScoreMilestoneIndex++;
    }

    public void AddChips(int amount)
    {
        Chips += amount;
        EmitSignal(SignalName.ChipsChanged, Chips);
    }

    public void AddDollars(int amount)
    {
        if (amount <= 0 || State == GameState.GameOver || State == GameState.Victory) return;
        if (CampaignActive && !TutorialActive && !EnemySandboxActive)
            amount = ExclusivePassiveRules.ApplyPatricinhaDollars(amount, SelectedCharacterId, MetaProgress.HardcoreRun);
        RunDollars += amount;
        AchievementEngine.OnRunDollarsChanged(RunDollars);
        EmitSignal(SignalName.DollarsChanged, RunDollars);
    }

    /// <summary>Registra um abate do jogador na run atual para o resumo da tela final (#60).</summary>
    /// <param name="underSpotlight">Se o abate ocorreu sob Holofote VIP, conta 2× no ganho de Streak.</param>
    public void RegisterKill(bool isGolden, bool isBoss, bool underSpotlight = false)
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        if (isBoss) BossKills++;
        else if (isGolden) GoldenKills++;
        else CommonKills++;
        // Streak "Mão Quente": sobe também no Tutorial para feedback visual no HUD, mas nunca grava conquistas no Tutorial/Sandbox.
        if (!EnemySandboxActive)
        {
            StreakCount += underSpotlight ? 2 : 1;
            if (!TutorialActive && StreakCount >= 50)
                CodexProgress.RecordAchievement("ach_mao_quente");
            EmitSignal(SignalName.StreakChanged, StreakCount);
        }
    }

    /// <summary>
    /// Incrementa o Streak em partida válida (ignorado no Sandbox/Tutorial).
    /// Quando <paramref name="allowAchievement"/> é true, verifica o marco de 50 abates (Mão Quente).
    /// </summary>
    public void AddStreakKill(int amount = 1, bool allowAchievement = true)
    {
        if (amount <= 0 || TutorialActive || EnemySandboxActive) return;
        StreakCount += amount;
        if (allowAchievement && StreakCount >= 50)
            CodexProgress.RecordAchievement("ach_mao_quente");
        EmitSignal(SignalName.StreakChanged, StreakCount);
    }

    /// <summary>Reseta o Streak para 1,00× (dano direto ao HP ou início/nova run).</summary>
    public void ResetStreak()
    {
        StreakCount = 0;
        EmitSignal(SignalName.StreakChanged, 0);
    }

    /// <summary>Define o Streak diretamente (uso do Sandbox/preview). Não grava conquista nem título.</summary>
    public void SetStreak(int streak)
    {
        StreakCount = Mathf.Max(0, streak);
        EmitSignal(SignalName.StreakChanged, StreakCount);
    }

    public bool TrySpendChip()
    {
        if (Chips <= 0) return false;
        Chips--;
        EmitSignal(SignalName.ChipsChanged, Chips);
        return true;
    }

    int bossIntroId;
    bool inBossIntro;
    public bool IsBossIntro => inBossIntro;

    /// <summary>Trava o jogo enquanto toca a entrada do boss e só então solta a trilha dele.</summary>
    public void BossIntro(BossKind kind)
    {
        var audio = AudioManager.Instance;
        if (audio != null) FreezeFor(audio.BossSpawn, () => audio.PlayBossMusic(kind));
    }

    /// <summary>Mesma trava ao derrotar um boss, com a fanfarra de vitória.</summary>
    public void BossDefeated()
    {
        var audio = AudioManager.Instance;
        if (audio == null || State != GameState.Playing) return;
        bossFanfarePlayed = true;
        FreezeFor(audio.Victory, audio.PlayMainMusic);
    }

    bool bossFanfarePlayed; // a tela de vitória da Fase 15 não repete a fanfarra que já tocou na morte do boss

    /// <summary>Sandbox: limpar a arena no meio da trava solta o jogo sem tocar a trilha do boss removido.</summary>
    public void AbortBossFreeze()
    {
        if (!inBossIntro) return;
        CancelBossIntro();
        SetPaused(false);
    }

    async void FreezeFor(AudioStream jingle, Action then)
    {
        var audio = AudioManager.Instance;
        double seconds = audio.JingleSeconds(jingle);
        if (seconds <= 0 || (State != GameState.Playing && !inBossIntro))
        {
            then();
            return;
        }
        int id = ++bossIntroId;
        inBossIntro = true;
        State = GameState.Paused; // o ESC só abre o menu em Playing, então não despausa a trava
        GetTree().Paused = true;
        EmitSignal(SignalName.StateChanged, (int)State);
        audio.PlayBossJingle(jingle);
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(this) || id != bossIntroId) return; // cancelada por troca de sala ou outro boss
        inBossIntro = false;
        if (State == GameState.GameOver || State == GameState.Victory) return;
        SetPaused(false);
        then();
    }

    void CancelBossIntro()
    {
        bossIntroId++;
        inBossIntro = false;
        AudioManager.Instance?.StopBossIntro();
    }

    public void SetPaused(bool paused)
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        State = paused ? GameState.Paused : GameState.Playing;
        GetTree().Paused = paused;
        EmitSignal(SignalName.StateChanged, (int)State);
    }

    public void GameOver()
    {
        if (End(GameState.GameOver)) AudioManager.Instance?.PlayGameOver();
    }

    public void Victory()
    {
        if (!End(GameState.Victory)) return;
        if (bossFanfarePlayed) AudioManager.Instance?.StopMusic();
        else AudioManager.Instance?.PlayVictory();
    }

    bool End(GameState s)
    {
        if (transitioning || State == GameState.GameOver || State == GameState.Victory) return false;
        bool isolated = TutorialActive || EnemySandboxActive;
        if (!isolated) RunCheckpoint.Delete(); // fim da run: não há o que continuar
        AudioManager.Instance?.StopCombatLoops();
        CancelBossIntro();
        State = s;
        GetTree().Paused = true;
        // Cash Out (PDF): fichas não gastas viram $ e o total da partida entra no saldo (nunca no Tutorial nem no Sandbox).
        CashedOutChips = isolated ? 0 : Chips;
        ScoreDollarBonus = isolated ? 0 : Score / ScorePerDollar;
        if (!isolated)
        {
            RunDollars += Chips * CashOutPerChip + ScoreDollarBonus;
            HardcoreDollarBonus = IsHardcoreMode ? Mathf.RoundToInt(RunDollars * HardcoreDollarBonusFraction) : 0;
            RunDollars += HardcoreDollarBonus;
            MetaProgress.Bank(RunDollars);
            AchievementEngine.OnRunDollarsChanged(RunDollars);
            if (s == GameState.Victory)
                AchievementEngine.OnRunVictory(CurrentStage, IsHardcoreMode);
        }
        EmitSignal(SignalName.StateChanged, (int)State);
        return true;
    }

    public void ActivateCampaignAt(int stage)
    {
        TutorialActive = false;
        CurrentStage = Mathf.Clamp(stage, 1, CampaignRules.TotalStages);
        InLounge = false;
        CampaignActive = true;
    }

    public void StartNewRun(bool showCutscene = true, bool hardcore = false)
    {
        if (transitioning) return;
        if (!EnemySandboxActive && !TutorialActive) RunCheckpoint.Delete(); // Nova Partida descarta o checkpoint anterior
        MetaProgress.HardcoreRun = hardcore;
        Score = Chips = RunDollars = CashedOutChips = ScoreDollarBonus = HardcoreDollarBonus = ScoreMilestoneIndex = StreakCount = 0;
        pendingOpenBarDrinkAnnouncement = null;
        CommonKills = GoldenKills = BossKills = 0;
        Elapsed = 0f;
        CurrentStage = 1;
        InLounge = false;
        CampaignActive = true;
        TutorialActive = false;
        tutorialReturnToMenu = false;
        EnemySandboxActive = false;
        SandboxStageToRun = 0;
        SandboxPauseEnemies = SandboxPauseWeapons = false;
        LoungeStation.RouletteUsesInRun = 0;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.Reset();
        AchievementEngine.ResetRunState();
        AchievementToastOverlay.Instance?.ClearPreviews();
        // Issue #126: equipa a arma inicial do personagem selecionado antes de carregar a cena.
        var charData = GD.Load<CharacterData>($"res://resources/characters/{SelectedCharacterId}.tres");
        if (charData != null && !string.IsNullOrEmpty(charData.StarterWeaponPath))
        {
            RunState.SavedWeapons.Clear();
            RunState.SavedWeapons.Add((charData.StarterWeaponPath, 1));
        }
        // Issue #127: Barman Nv 3+ inicia a run de campanha com 1 bebida aleatória em [Z/X/C].
        if (CampaignActive && !TutorialActive && !EnemySandboxActive &&
            ExclusivePassiveRules.BarmanStartsWithDrink(SelectedCharacterId, MetaProgress.HardcoreRun))
        {
            RunState.GrantRandomMissingDrink();
        }
        string target = showCutscene
            ? CutsceneScenePath
            : CampaignRules.ForStage(1).ScenePath;
        TransitionTo(target);
    }

    /// <summary>
    /// Inicia a Fase 0 (Tutorial interativo jogável, #60), 100% isolada de $ permanente, checkpoints e Almanaque.
    /// </summary>
    public void StartTutorial(bool returnToMenuOnFinish = false)
    {
        if (transitioning) return;
        MetaProgress.HardcoreRun = false;
        Score = Chips = RunDollars = CashedOutChips = ScoreDollarBonus = HardcoreDollarBonus = ScoreMilestoneIndex = StreakCount = 0;
        pendingOpenBarDrinkAnnouncement = null;
        CommonKills = GoldenKills = BossKills = 0;
        Elapsed = 0f;
        CurrentStage = 0;
        InLounge = false;
        CampaignActive = false;
        EnemySandboxActive = false;
        SandboxStageToRun = 0;
        SandboxPauseEnemies = SandboxPauseWeapons = false;
        TutorialActive = true;
        tutorialReturnToMenu = returnToMenuOnFinish;
        SelectedCharacterId = "dicehead";
        LoungeStation.RouletteUsesInRun = 0;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.Reset();
        AchievementEngine.ResetRunState();
        AchievementToastOverlay.Instance?.ClearPreviews();
        EmitSignal(SignalName.ScoreChanged, Score);
        EmitSignal(SignalName.ChipsChanged, Chips);
        EmitSignal(SignalName.DollarsChanged, RunDollars);
        TransitionTo(TutorialScenePath);
    }

    /// <summary>Encerra a Fase 0 (concluída ou pulada), descarta ganhos temporários e segue para a Fase 1 ou Menu.</summary>
    public void FinishTutorial(bool skipped = false)
    {
        if (transitioning) return;
        OnboardingGuide.MarkCompleted();
        bool returnMenu = tutorialReturnToMenu;
        TutorialActive = false;
        tutorialReturnToMenu = false;
        Score = Chips = RunDollars = CashedOutChips = ScoreDollarBonus = HardcoreDollarBonus = ScoreMilestoneIndex = StreakCount = 0;
        pendingOpenBarDrinkAnnouncement = null;
        CommonKills = GoldenKills = BossKills = 0;
        Elapsed = 0f;
        RunState.Reset();
        EmitSignal(SignalName.ScoreChanged, 0);
        EmitSignal(SignalName.ChipsChanged, 0);
        EmitSignal(SignalName.DollarsChanged, 0);

        if (returnMenu) GoToMainMenu();
        else StartNewRun(showCutscene: false, hardcore: false);
    }

    /// <summary>Inicia a arena de testes do Modo Sandbox/Debug (--enemy-sandbox).</summary>
    public void StartEnemySandbox()
    {
        if (transitioning) return;
        MetaProgress.HardcoreRun = false;
        Score = Chips = RunDollars = CashedOutChips = ScoreDollarBonus = HardcoreDollarBonus = ScoreMilestoneIndex = StreakCount = 0;
        pendingOpenBarDrinkAnnouncement = null;
        CommonKills = GoldenKills = BossKills = 0;
        Elapsed = 0f;
        CurrentStage = 1;
        InLounge = false;
        CampaignActive = false;
        TutorialActive = false;
        tutorialReturnToMenu = false;
        EnemySandboxActive = true;
        SandboxStageToRun = 0;
        SandboxPauseEnemies = SandboxPauseWeapons = false;
        LoungeStation.RouletteUsesInRun = 0;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.Reset();
        AchievementEngine.ResetRunState();
        TransitionTo(CampaignRules.BossScenePath);
    }

    /// <summary>Sandbox: troca de sala livre mantendo o modo de testes e a build do jogador.</summary>
    public void SandboxGoTo(string scenePath) => SandboxGoToInternal(scenePath, stageToRun: 0);

    /// <summary>Sandbox: executa uma fase real (1..15) com horda/boss mantendo todos os controles do Sandbox.</summary>
    public void SandboxRunStage(int stage)
    {
        int s = Mathf.Clamp(stage, 1, CampaignRules.TotalStages);
        SandboxGoToInternal(CampaignRules.ForStage(s).ScenePath, stageToRun: s);
    }

    void SandboxGoToInternal(string scenePath, int stageToRun)
    {
        if (!EnemySandboxActive || transitioning) return;
        RunState.SavePlayerBuild();
        SandboxStageToRun = stageToRun;
        InLounge = IsLoungeScenePath(scenePath);
        TransitionTo(scenePath);
    }

    /// <summary>
    /// Volta ao Menu Principal. Da tela final os $ já foram pagos; durante a campanha,
    /// o último checkpoint consolidado em disco (user://run_save.cfg) é preservado para CONTINUAR.
    /// </summary>
    public void GoToMainMenu()
    {
        if (transitioning) return;
        MetaProgress.HardcoreRun = false;
        Score = Chips = RunDollars = CashedOutChips = ScoreDollarBonus = HardcoreDollarBonus = ScoreMilestoneIndex = StreakCount = 0;
        pendingOpenBarDrinkAnnouncement = null;
        CommonKills = GoldenKills = BossKills = 0;
        Elapsed = 0f;
        CurrentStage = 1;
        InLounge = false;
        CampaignActive = false;
        TutorialActive = false;
        tutorialReturnToMenu = false;
        EnemySandboxActive = false;
        SandboxStageToRun = 0;
        SandboxPauseEnemies = SandboxPauseWeapons = false;
        LoungeStation.RouletteUsesInRun = 0;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.Reset();
        AchievementEngine.ResetRunState();
        AchievementToastOverlay.Instance?.ClearPreviews();
        SelectedCharacterId = "dicehead";
        TransitionTo(MainMenuScenePath);
    }

    public void AdvanceFromExit()
    {
        if (transitioning || State == GameState.GameOver || State == GameState.Victory) return;
        if (TutorialActive)
        {
            FinishTutorial(skipped: false);
            return;
        }
        if (EnemySandboxActive)
        {
            SandboxGoTo(CampaignRules.BossScenePath);
            return;
        }
        if (!CampaignActive)
        {
            Victory();
            return;
        }
        if (!InLounge) Drop.CollectRemainingChipsImmediate(); // garante que fichas magnéticas ainda em voo sejam creditadas antes do checkpoint/Cash Out
        if (InLounge)
        {
            CurrentStage = Mathf.Clamp(CurrentStage + 1, 1, CampaignRules.TotalStages);
            InLounge = false;
            LoungeStation.RouletteUsesInCurrentLounge = 0;
            // Open Bar: sorteia 1 bebida aleatória antes do checkpoint da próxima fase (impede re-rolagem via CONTINUAR).
            pendingOpenBarDrinkAnnouncement = RunState.GrantRandomOpenBarDrink();
            SaveStageCheckpoint(); // snapshot exato de entrada da próxima fase
            TransitionTo(CampaignRules.ForStage(CurrentStage).ScenePath);
            return;
        }
        if (CurrentStage >= CampaignRules.TotalStages)
        {
            Victory();
            return;
        }
        InLounge = true;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.ResetExclusiveRoomCounters();
        SaveLoungeCheckpoint(); // checkpoint consolidado ao entrar na Sala de Descanso
        TransitionTo(LoungeScenePath);
    }

    /// <summary>Regra única de quando é permitido gravar checkpoint: campanha ativa, fora do Sandbox e do Tutorial, e no contexto certo.</summary>
    public static bool CanPersistCheckpoint(bool campaignActive, bool enemySandboxActive, bool inLounge, bool forLounge, bool tutorialActive = false) =>
        campaignActive && !enemySandboxActive && !tutorialActive && inLounge == forLounge;

    /// <summary>
    /// Salva o checkpoint de entrada da fase atual. Só vale para a campanha fora do Sandbox/Tutorial e
    /// nunca durante o combate: chamado no _Ready da arena e ao sair da Sala de Descanso.
    /// </summary>
    public void SaveStageCheckpoint(string path = null)
    {
        if (!CanPersistCheckpoint(CampaignActive, EnemySandboxActive, InLounge, forLounge: false, TutorialActive)) return;
        RunState.SavePlayerBuild();
        RunCheckpoint.Save(CreateCheckpoint(), path);
    }

    /// <summary>
    /// Salva a Sala de Descanso (entrada ou imediatamente após uma compra/giro). O guard de
    /// InLounge impede que uma interação no combate grave o estado da arena.
    /// </summary>
    public void SaveLoungeCheckpoint(string path = null)
    {
        if (!CanPersistCheckpoint(CampaignActive, EnemySandboxActive, InLounge, forLounge: true, TutorialActive)) return;
        RunState.SavePlayerBuild();
        RunCheckpoint.Save(CreateCheckpoint(), path);
    }

    /// <summary>Retira o snapshot do estado atual; o chamador decide quando persistir.</summary>
    public RunCheckpointData CreateCheckpoint()
    {
        var data = new RunCheckpointData
        {
            CurrentStage = CurrentStage,
            InLounge = InLounge,
            Hardcore = MetaProgress.HardcoreRun,
            Score = Score,
            Chips = Chips,
            RunDollars = RunDollars,
            Elapsed = Elapsed,
            RouletteUsesInRun = LoungeStation.RouletteUsesInRun,
            RouletteUsesInRoom = InLounge ? LoungeStation.RouletteUsesInCurrentLounge : 0,
            SavedHp = RunState.SavedHp ?? -1f,
            SelectedWeapon = RunState.SavedSelectedWeapon,
            PerfectBluffCooldownLeft = RunState.PerfectBluffCooldownLeft,
            BloodChangeKillCount = RunState.BloodChangeKillCount,
            ReviveUsed = RunState.ReviveUsed,
            CommonKills = CommonKills,
            GoldenKills = GoldenKills,
            BossKills = BossKills,
            RunDrinksUsed = AchievementEngine.RunDrinksUsed,
            RunRecycleCount = AchievementEngine.RunRecycleCount,
        };

        foreach (UpgradeStat stat in Enum.GetValues(typeof(UpgradeStat)))
            data.Bonuses[(int)stat] = RunState.Bonus(stat);
        for (int slot = 0; slot < 2; slot++)
        {
            for (int idx = 0; idx < UpgradeRoll.StatsPerTarget; idx++)
            {
                var weaponStat = UpgradeRoll.StatFor(slot == 0 ? UpgradeTarget.WeaponSlot1 : UpgradeTarget.WeaponSlot2, idx);
                data.SlotBonuses[slot * UpgradeRoll.StatsPerTarget + idx] = RunState.RawSlotBonus(slot, weaponStat);
            }
        }
        foreach (var passive in RunState.Passives) data.Passives.Add(passive);
        foreach (DrinkType drink in Enum.GetValues(typeof(DrinkType)))
        {
            data.DrinkTimers[(int)drink] = RunState.TimeLeft(drink);
            data.StoredDrinks[(int)drink] = RunState.HasStoredDrink(drink);
        }
        foreach (var (path, level) in RunState.SavedWeapons) data.Weapons.Add((path, level));
        for (int i = 0; i < RunState.SavedWeapons.Count; i++)
            data.WeaponEvolutions.Add(RunState.SavedWeaponEvolutionAt(i));
        data.CharacterId = SelectedCharacterId;
        return data;
    }

    /// <summary>
    /// Retoma a run a partir de <c>user://run_save.cfg</c>. Restaura fase, modo Hardcore/Normal,
    /// $, fichas, armas, passivas e melhorias sem recompensar a fase novamente. Retorna false se o
    /// save não existe/está corrompido (o Menu mantém o botão CONTINUAR oculto nesse caso).
    /// </summary>
    public bool ContinueSavedRun()
    {
        if (EnemySandboxActive || transitioning) return false; // Sandbox nunca interfere na campanha
        RunCheckpointData data = RunCheckpoint.Load();
        if (data == null) return false;

        MetaProgress.HardcoreRun = data.Hardcore;
        Score = data.Score;
        Chips = data.Chips;
        RunDollars = data.RunDollars;
        CashedOutChips = ScoreDollarBonus = HardcoreDollarBonus = 0;
        pendingOpenBarDrinkAnnouncement = null;
        SyncScoreMilestoneIndex();
        CommonKills = data.CommonKills;
        GoldenKills = data.GoldenKills;
        BossKills = data.BossKills;
        Elapsed = data.Elapsed;
        CurrentStage = Mathf.Clamp(data.CurrentStage, 1, CampaignRules.TotalStages);
        InLounge = data.InLounge;
        CampaignActive = true;
        TutorialActive = false;
        tutorialReturnToMenu = false;
        EnemySandboxActive = false;
        SandboxStageToRun = 0;
        SandboxPauseEnemies = SandboxPauseWeapons = false;
        LoungeStation.RouletteUsesInRun = data.RouletteUsesInRun;
        LoungeStation.RouletteUsesInCurrentLounge = InLounge ? data.RouletteUsesInRoom : 0;
        RunState.Restore(data);
        AchievementEngine.RestoreFromCheckpoint(data.RunDrinksUsed, data.RunRecycleCount);
        SelectedCharacterId = data.CharacterId;

        EmitSignal(SignalName.ScoreChanged, Score);
        EmitSignal(SignalName.ChipsChanged, Chips);
        EmitSignal(SignalName.DollarsChanged, RunDollars);

        string target = InLounge ? LoungeScenePath : CampaignRules.ForStage(CurrentStage).ScenePath;
        TransitionTo(target);
        return true;
    }

    void BuildTransitionOverlay()
    {
        transitionLayer = new CanvasLayer { Name = "SceneTransition", Layer = 100, ProcessMode = ProcessModeEnum.Always };
        AddChild(transitionLayer);
        transitionRect = new ColorRect
        {
            Color = new Color(0.02f, 0.01f, 0.04f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = new Color(1f, 1f, 1f, 0f),
            Visible = false,
        };
        transitionRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        transitionLayer.AddChild(transitionRect);
    }

    /// <summary>Troca de sala com um fade neon rápido. Todas as transições da campanha passam por aqui.</summary>
    public void TransitionTo(string path)
    {
        if (string.IsNullOrEmpty(path) || transitioning) return;
        PauseMenu.Instance?.ForceClose();
        AudioManager.Instance?.StopCombatLoops();
        CancelBossIntro();
        bossFanfarePlayed = false;
        if (IsLoungeScenePath(path) || path == MainMenuScenePath) AudioManager.Instance?.PlayLoungeMusic();
        else if (path != CutsceneScenePath) AudioManager.Instance?.PlayMainMusic();
        bool pausedDestination = path == MainMenuScenePath || path == CutsceneScenePath;
        if (transitionRect == null || !IsInsideTree())
        {
            State = pausedDestination ? GameState.Paused : GameState.Playing;
            GetTree().Paused = pausedDestination;
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, path);
            return;
        }
        transitioning = true;
        State = GameState.Paused;
        GetTree().Paused = true;
        AudioManager.Instance?.PlayEnterRoom();
        TransitionAsync(path, pausedDestination);
    }

    async void TransitionAsync(string path, bool pausedDestination)
    {
        try
        {
            transitionRect.Visible = true;
            transitionRect.Modulate = new Color(1f, 1f, 1f, 0f);
            var fadeOut = CreateTween();
            fadeOut.SetPauseMode(Tween.TweenPauseMode.Process);
            fadeOut.SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
            fadeOut.TweenProperty(transitionRect, "modulate:a", 1f, 0.16f);
            await ToSignal(fadeOut, Tween.SignalName.Finished);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;

            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, path);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;

            State = pausedDestination ? GameState.Paused : GameState.Playing;
            GetTree().Paused = pausedDestination;
            EmitSignal(SignalName.StateChanged, (int)State);

            var fadeIn = CreateTween();
            fadeIn.SetPauseMode(Tween.TweenPauseMode.Process);
            fadeIn.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
            fadeIn.TweenProperty(transitionRect, "modulate:a", 0f, 0.22f);
            await ToSignal(fadeIn, Tween.SignalName.Finished);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            transitionRect.Visible = false;
        }
        finally
        {
            transitioning = false;
        }
    }

    /// <summary>Este nó sobrevive ao reload da cena (autoload), então o estado é zerado à mão.</summary>
    public void Restart()
    {
        if (transitioning) return;
        if (TutorialActive)
        {
            StartTutorial(tutorialReturnToMenu);
            return;
        }
        if (EnemySandboxActive)
        {
            StartEnemySandbox();
            return;
        }
        string scene = GetTree().CurrentScene?.SceneFilePath;
        if (!CampaignActive && scene == "res://scenes/Main.tscn")
        {
            PauseMenu.Instance?.ForceClose();
            AudioManager.Instance?.StopCombatLoops();
            Score = Chips = 0;
            RunDollars = CashedOutChips = ScoreDollarBonus = HardcoreDollarBonus = ScoreMilestoneIndex = StreakCount = 0;
            CommonKills = GoldenKills = BossKills = 0;
            Elapsed = 0f;
            RunState.Reset();
            AchievementEngine.ResetRunState();
            CancelBossIntro();
            bossFanfarePlayed = false;
            AudioManager.Instance?.PlayMainMusic();
            State = GameState.Playing;
            GetTree().Paused = false;
            GetTree().ReloadCurrentScene();
            return;
        }
        StartNewRun(showCutscene: false, hardcore: MetaProgress.HardcoreRun);
    }
}
