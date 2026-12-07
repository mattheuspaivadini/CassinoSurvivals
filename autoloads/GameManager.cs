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

    public static GameManager Instance { get; private set; }

    CanvasLayer transitionLayer;
    ColorRect transitionRect;
    bool transitioning;

    /// <summary>Segundos de partida até o Tigrinho aparecer.</summary>
    [Export] public float BossSpawnTime { get; set; } = 300f;
    /// <summary>Pontos que também chamam o Tigrinho antes do tempo (0 = desativado).</summary>
    [Export] public int BossScoreThreshold { get; set; } = 25000;

    [Signal] public delegate void ScoreChangedEventHandler(int score);
    [Signal] public delegate void ChipsChangedEventHandler(int chips);
    [Signal] public delegate void DollarsChangedEventHandler(int dollars);
    [Signal] public delegate void StateChangedEventHandler(int state); // GameState

    public int Score { get; private set; }
    public int Chips { get; private set; }
    /// <summary>$ ganhos nesta partida (vão para o saldo da Loja Externa no fim).</summary>
    public int RunDollars { get; private set; }
    /// <summary>Fichas convertidas em $ no fim da partida (Cash Out, $10 cada).</summary>
    public int CashedOutChips { get; private set; }
    public const int CashOutPerChip = 10;
    public float Elapsed { get; private set; }
    public GameState State { get; private set; }
    public int CurrentStage { get; private set; } = 1;
    public bool InLounge { get; private set; }
    public bool CampaignActive { get; private set; }
    /// <summary>Modo Sandbox/Debug (#23): 100% desativado por padrão; só liga com a flag CLI --enemy-sandbox.</summary>
    public bool EnemySandboxActive { get; private set; }
    /// <summary>Modo Hardcore (issue #30): desativa a Loja Externa, trava a Sorte em Nv 0 e remove a Imortalidade.</summary>
    public bool IsHardcoreMode => MetaProgress.HardcoreRun;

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
            try { SelfCheck.Run(); GD.Print("selfcheck OK"); GetTree().Quit(); }
            catch (Exception e) { GD.PrintErr(e.Message); GetTree().Quit(1); }
            return;
        }
        if (HasEnemySandboxFlag(args))
            CallDeferred(nameof(StartEnemySandbox));
    }

    public override void _Process(double delta)
    {
        if (State != GameState.Playing || transitioning) return;
        Elapsed += (float)delta;
        RunState.Tick((float)delta);
    }

    public void AddScore(int amount)
    {
        Score += amount;
        EmitSignal(SignalName.ScoreChanged, Score);
    }

    public void AddChips(int amount)
    {
        Chips += amount;
        EmitSignal(SignalName.ChipsChanged, Chips);
    }

    public void AddDollars(int amount)
    {
        if (amount <= 0 || State == GameState.GameOver || State == GameState.Victory) return;
        RunDollars += amount;
        EmitSignal(SignalName.DollarsChanged, RunDollars);
    }

    public bool TrySpendChip()
    {
        if (Chips <= 0) return false;
        Chips--;
        EmitSignal(SignalName.ChipsChanged, Chips);
        return true;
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
        if (End(GameState.Victory)) AudioManager.Instance?.PlayVictory();
    }

    bool End(GameState s)
    {
        if (State == GameState.GameOver || State == GameState.Victory) return false;
        if (!EnemySandboxActive) RunCheckpoint.Delete(); // fim da run: não há o que continuar
        State = s;
        GetTree().Paused = true;
        // Cash Out (PDF): fichas não gastas viram $ e o total da partida entra no saldo.
        CashedOutChips = Chips;
        RunDollars += Chips * CashOutPerChip;
        MetaProgress.Bank(RunDollars);
        EmitSignal(SignalName.StateChanged, (int)State);
        return true;
    }

    public void ActivateCampaignAt(int stage)
    {
        CurrentStage = Mathf.Clamp(stage, 1, CampaignRules.TotalStages);
        InLounge = false;
        CampaignActive = true;
    }

    public void StartNewRun(bool showCutscene = true, bool hardcore = false)
    {
        if (transitioning) return;
        if (!EnemySandboxActive) RunCheckpoint.Delete(); // Nova Partida descarta o checkpoint anterior
        MetaProgress.HardcoreRun = hardcore;
        Score = Chips = RunDollars = CashedOutChips = 0;
        Elapsed = 0f;
        CurrentStage = 1;
        InLounge = false;
        CampaignActive = true;
        EnemySandboxActive = false;
        LoungeStation.RouletteUsesInRun = 0;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.Reset();
        State = GameState.Playing;
        GetTree().Paused = false;
        string target = showCutscene ? CutsceneScenePath : CampaignRules.ForStage(1).ScenePath;
        TransitionTo(target);
    }

    /// <summary>Inicia a arena de testes do Modo Sandbox/Debug (--enemy-sandbox).</summary>
    public void StartEnemySandbox()
    {
        if (transitioning) return;
        MetaProgress.HardcoreRun = false;
        Score = Chips = RunDollars = CashedOutChips = 0;
        Elapsed = 0f;
        CurrentStage = 1;
        InLounge = false;
        CampaignActive = false;
        EnemySandboxActive = true;
        LoungeStation.RouletteUsesInRun = 0;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.Reset();
        State = GameState.Playing;
        GetTree().Paused = false;
        TransitionTo(CampaignRules.BossScenePath);
    }

    /// <summary>Sandbox: troca de sala mantendo o modo de testes e a build do jogador
    /// (armas e HP salvos; passivas e atributos já vivem no RunState).</summary>
    public void SandboxGoTo(string scenePath)
    {
        if (!EnemySandboxActive || transitioning) return;
        RunState.SavePlayerBuild();
        InLounge = scenePath == LoungeScenePath;
        State = GameState.Playing;
        GetTree().Paused = false;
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
        Score = Chips = RunDollars = CashedOutChips = 0;
        Elapsed = 0f;
        CurrentStage = 1;
        InLounge = false;
        CampaignActive = false;
        EnemySandboxActive = false;
        LoungeStation.RouletteUsesInRun = 0;
        LoungeStation.RouletteUsesInCurrentLounge = 0;
        RunState.Reset();
        State = GameState.Playing;
        GetTree().Paused = false;
        TransitionTo(MainMenuScenePath);
    }

    public void AdvanceFromExit()
    {
        if (transitioning) return;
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
        SaveLoungeCheckpoint(); // checkpoint consolidado ao entrar na Sala de Descanso
        TransitionTo(LoungeScenePath);
    }

    /// <summary>Regra única de quando é permitido gravar checkpoint: campanha ativa, fora do Sandbox e no contexto certo.</summary>
    public static bool CanPersistCheckpoint(bool campaignActive, bool enemySandboxActive, bool inLounge, bool forLounge) =>
        campaignActive && !enemySandboxActive && inLounge == forLounge;

    /// <summary>
    /// Salva o checkpoint de entrada da fase atual. Só vale para a campanha fora do Sandbox e
    /// nunca durante o combate: chamado no _Ready da arena e ao sair da Sala de Descanso.
    /// </summary>
    public void SaveStageCheckpoint(string path = null)
    {
        if (!CanPersistCheckpoint(CampaignActive, EnemySandboxActive, InLounge, forLounge: false)) return;
        RunState.SavePlayerBuild();
        RunCheckpoint.Save(CreateCheckpoint(), path);
    }

    /// <summary>
    /// Salva a Sala de Descanso (entrada ou imediatamente após uma compra/giro). O guard de
    /// InLounge impede que uma interação no combate grave o estado da arena.
    /// </summary>
    public void SaveLoungeCheckpoint(string path = null)
    {
        if (!CanPersistCheckpoint(CampaignActive, EnemySandboxActive, InLounge, forLounge: true)) return;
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
        };

        foreach (UpgradeStat stat in Enum.GetValues(typeof(UpgradeStat)))
            data.Bonuses[(int)stat] = RunState.Bonus(stat);
        foreach (var passive in RunState.Passives) data.Passives.Add(passive);
        foreach (DrinkType drink in Enum.GetValues(typeof(DrinkType)))
            data.DrinkTimers[(int)drink] = RunState.TimeLeft(drink);
        foreach (var (path, level) in RunState.SavedWeapons) data.Weapons.Add((path, level));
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
        CashedOutChips = 0;
        Elapsed = data.Elapsed;
        CurrentStage = Mathf.Clamp(data.CurrentStage, 1, CampaignRules.TotalStages);
        InLounge = data.InLounge;
        CampaignActive = true;
        EnemySandboxActive = false;
        LoungeStation.RouletteUsesInRun = data.RouletteUsesInRun;
        LoungeStation.RouletteUsesInCurrentLounge = InLounge ? data.RouletteUsesInRoom : 0;
        RunState.Restore(data);
        State = GameState.Playing;
        GetTree().Paused = false;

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
        if (string.IsNullOrEmpty(path)) return;
        if (transitionRect == null || !IsInsideTree())
        {
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, path);
            return;
        }
        if (transitioning) return;
        transitioning = true;
        TransitionAsync(path);
    }

    async void TransitionAsync(string path)
    {
        try
        {
            transitionRect.Visible = true;
            transitionRect.Modulate = new Color(1f, 1f, 1f, 0f);
            var fadeOut = CreateTween();
            fadeOut.SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
            fadeOut.TweenProperty(transitionRect, "modulate:a", 1f, 0.16f);
            await ToSignal(fadeOut, Tween.SignalName.Finished);

            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, path);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            var fadeIn = CreateTween();
            fadeIn.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
            fadeIn.TweenProperty(transitionRect, "modulate:a", 0f, 0.22f);
            await ToSignal(fadeIn, Tween.SignalName.Finished);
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
        if (EnemySandboxActive)
        {
            StartEnemySandbox();
            return;
        }
        string scene = GetTree().CurrentScene?.SceneFilePath;
        if (!CampaignActive && scene == "res://scenes/Main.tscn")
        {
            Score = Chips = 0;
            RunDollars = CashedOutChips = 0;
            Elapsed = 0f;
            RunState.Reset();
            State = GameState.Playing;
            GetTree().Paused = false;
            GetTree().ReloadCurrentScene();
            return;
        }
        StartNewRun(showCutscene: false, hardcore: MetaProgress.HardcoreRun);
    }
}
