using Godot;

/// <summary>Etapas sequenciais da Fase 0 — Tutorial interativo com delay de 2s entre missões (#60).</summary>
public enum TutorialStep
{
    Move = 0,
    Dash = 1,
    DefeatFichona = 2,
    Streak = 3,          // NOVO: explica o multiplicador de Streak (Mão Quente)
    Reload = 4,
    ToggleAim = 5,
    GoldenAndChips = 6,
    UseBar = 7,
    UseDrink = 8,
    UseWeaponSlot = 9,
    SwitchWeapon = 10,
    UseRoulette = 11,
    DefeatWithNewWeapon = 12,
    ExitDoor = 13,
}

/// <summary>
/// Controlador da Fase 0 (Tutorial jogável, #60): guia o jogador em tempo real com delay de 2s
/// entre missões, dica posicionada diretamente abaixo da missão ativa, Fichona + Troco com HP real,
/// Elite Dourado (7 Fichas), Balcão do Bar, uso de bebida [Z/X/C], Caça-níquel de Armas,
/// troca de arma, Mesa de Roleta e proteção anti-morte.
/// </summary>
public partial class TutorialController : Node
{
    public const float StepTransitionDelay = 2.0f;

    [Export] public EnemyData FichaType { get; set; }
    [Export] public EnemyData FichonaType { get; set; }
    [Export] public NodePath ExitPath { get; set; }

    public static TutorialController Instance { get; private set; }

    public TutorialStep Step { get; private set; } = TutorialStep.Move;

    /// <summary>Estação exigida pela etapa atual do Tutorial (para o Wayfinder priorizar).</summary>
    public LoungeStationType? RequiredStation => Step switch
    {
        TutorialStep.UseBar => LoungeStationType.Bar,
        TutorialStep.UseWeaponSlot => LoungeStationType.WeaponSlot,
        TutorialStep.UseRoulette => LoungeStationType.Roulette,
        _ => null,
    };

    const float RequiredMoveDistance = 240f;
    const int RequiredNewWeaponKills = 2;
    const int RequiredStreakKills = 2;

    CanvasLayer uiLayer;
    PanelContainer trackerCard;
    Label headerCounterLabel;
    PanelContainer activeCard;
    Label activeTitleLabel;
    Label activeHintLabel;
    ColorRect progressBg;
    ColorRect progressFill;
    VBoxContainer miniListCol;

    Vector2 lastPlayerPos;
    bool hasLastPlayerPos;
    float movedDistance;
    float transitionTimer;
    bool waitingTransition;

    bool fichonaSpawned;
    bool initialAutoAim;
    bool goldenSpawned;
    bool goldenDead;
    int storedDrinksAtStepStart;
    int prevSelectedWeapon;
    bool newWeaponMobsSpawned;
    int newWeaponKills;
    int streakKills;
    bool exitOpened;

    static readonly string[] StepTitles =
    {
        "Mova-se pela arena [WASD ou Setas]",
        "Faça 1 Dash para esquivar [Espaço]",
        "Derrote a Fichona e o Troco",
        "Domine o Streak (Mão Quente): abates seguidos sem dano direto à vida dão bônus de pontos",
        "Recarregue sua arma manualmente [R]",
        "Alterne a Mira Automática / Manual [T]",
        "Derrote o Elite Dourado e pegue as Fichas",
        "Compre e guarde uma Bebida no Bar [E]",
        "Use sua bebida guardada [Z / X / C]",
        "Pegue uma nova arma no Caça-níquel [E]",
        "Troque para a nova arma [1 / 2 ou Scroll]",
        "Escolha 1 Passiva na Mesa de Roleta [E]",
        "Derrote 2 Fichas com a nova build",
        "Atravesse a porta superior!",
    };

    public static TutorialStep AdvanceStep(TutorialStep current) =>
        current < TutorialStep.ExitDoor ? current + 1 : TutorialStep.ExitDoor;

    public override void _Ready()
    {
        Instance = this;
        FichaType ??= GD.Load<EnemyData>("res://resources/enemies/CrupieVeloz.tres");
        FichonaType ??= GD.Load<EnemyData>("res://resources/enemies/Capanga.tres");

        // Contorno preto nítido no rótulo da saída do tutorial
        var exit = !string.IsNullOrEmpty(ExitPath) ? GetNodeOrNull<ExitDoor>(ExitPath) : ExitDoor.Instance;
        if (exit?.GetNodeOrNull<Label>("Label") is Label exitLbl)
        {
            exitLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            CasinoUiTheme.ApplyOutline(exitLbl, 5);
        }

        BuildTrackerUi();
        RefreshTrackerUi();

        if (EnemySpawner.Instance != null)
            EnemySpawner.Instance.EnemyRemoved += OnEnemyRemoved;

        CallDeferred(nameof(ShowWelcomeBanner));
    }

    void ShowWelcomeBanner()
    {
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        HUD.Instance?.ShowBanner("BEM-VINDO À FASE 0 — TUTORIAL!\nSIGA AS MISSÕES NO CANTO SUPERIOR ESQUERDO", CasinoUiTheme.Cyan, 3.8f);
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        if (EnemySpawner.Instance != null && IsInstanceValid(EnemySpawner.Instance))
            EnemySpawner.Instance.EnemyRemoved -= OnEnemyRemoved;
    }

    void BuildTrackerUi()
    {
        uiLayer = new CanvasLayer { Layer = 5, ProcessMode = ProcessModeEnum.Pausable };
        AddChild(uiLayer);

        // Cartão compacto no canto superior esquerdo (livre das estações e da barra de HP)
        trackerCard = new PanelContainer
        {
            AnchorLeft = 0f, AnchorRight = 0f,
            AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = 14f, OffsetRight = 434f,
            OffsetTop = 88f, OffsetBottom = 314f,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        CasinoUiTheme.StylePanel(trackerCard, CasinoUiTheme.Gold, marginH: 14, marginV: 11, bgAlpha: 0.92f);
        uiLayer.AddChild(trackerCard);

        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 8);
        trackerCard.AddChild(col);

        var headerRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        headerRow.AddThemeConstantOverride("separation", 8);
        col.AddChild(headerRow);

        headerCounterLabel = CasinoUiTheme.MakeSectionHeader("MISSÃO 1/11 · FASE 0", CasinoUiTheme.Gold, 15);
        headerCounterLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        headerCounterLabel.VerticalAlignment = VerticalAlignment.Center;
        headerRow.AddChild(headerCounterLabel);

        var skipBtn = new Button
        {
            Text = "PULAR",
            CustomMinimumSize = new Vector2(80f, 30f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(skipBtn, UiTone.Slate, fontSize: 12, minHeight: 30f);
        skipBtn.Pressed += () =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            if (SlotMachineUI.IsOpen || LoungeModalUI.IsOpen || GetTree().Paused) return;
            GameManager.Instance?.FinishTutorial(skipped: true);
        };
        headerRow.AddChild(skipBtn);

        // Cartão da missão ATIVA com a dica imediatamente abaixo do título!
        activeCard = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        CasinoUiTheme.StyleCard(activeCard, CasinoUiTheme.Cyan, new Color(0.14f, 0.08f, 0.28f, 0.96f), padH: 12, padV: 9, radius: 10);
        col.AddChild(activeCard);

        var activeCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        activeCol.AddThemeConstantOverride("separation", 5);
        activeCard.AddChild(activeCol);

        activeTitleLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        activeTitleLabel.AddThemeFontSizeOverride("font_size", 16);
        activeTitleLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        activeTitleLabel.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(activeTitleLabel, 3, shadow: false);
        activeCol.AddChild(activeTitleLabel);

        activeHintLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        activeHintLabel.AddThemeFontSizeOverride("font_size", 13);
        activeHintLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        activeHintLabel.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        activeCol.AddChild(activeHintLabel);

        progressBg = new ColorRect
        {
            CustomMinimumSize = new Vector2(0f, 8f),
            Color = new Color(0.08f, 0.04f, 0.16f, 0.95f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        progressFill = new ColorRect
        {
            AnchorLeft = 0f, AnchorRight = 0f, AnchorTop = 0f, AnchorBottom = 1f,
            OffsetLeft = 0f, OffsetRight = 0f, OffsetTop = 0f, OffsetBottom = 0f,
            Color = CasinoUiTheme.Cyan,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        progressBg.AddChild(progressFill);
        activeCol.AddChild(progressBg);

        // Mini lista das missões vizinhas (anterior concluída + próxima) para contexto sem poluir a arena
        miniListCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        miniListCol.AddThemeConstantOverride("separation", 3);
        col.AddChild(miniListCol);
    }

    void UpdateTrackerVerticalOffset()
    {
        if (trackerCard == null || !IsInstanceValid(trackerCard)) return;
        float topLeftBottom = HUD.Instance != null && IsInstanceValid(HUD.Instance)
            ? HUD.Instance.TopLeftPanelBottom
            : 76f;
        float desiredTop = Mathf.Max(88f, topLeftBottom + 12f);
        if (Mathf.IsEqualApprox(trackerCard.OffsetTop, desiredTop)) return;
        float height = Mathf.Max(226f, trackerCard.OffsetBottom - trackerCard.OffsetTop);
        trackerCard.OffsetTop = desiredTop;
        trackerCard.OffsetBottom = desiredTop + height;
    }

    public override void _Process(double delta)
    {
        UpdateTrackerVerticalOffset();
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing || GetTree().Paused) return;

        var player = PlayerController.Instance;
        if (player == null || !IsInstanceValid(player)) return;

        // Proteção anti-morte no tutorial: nunca deixa o jogador perder na Fase 0.
        if (player.CurrentHp < player.MaxHp * 0.28f)
        {
            player.Heal(player.MaxHp * 0.65f);
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -38f), "TREINO: HP RESTAURADO!", CasinoUiTheme.Emerald, 20);
        }

        // Delay de 2s entre concluir uma missão e iniciar a próxima
        if (waitingTransition)
        {
            transitionTimer -= (float)delta;
            UpdateProgressBar(1f - Mathf.Clamp(transitionTimer / StepTransitionDelay, 0f, 1f));
            if (transitionTimer <= 0f)
            {
                waitingTransition = false;
                BeginStep(AdvanceStep(Step));
            }
            return;
        }

        switch (Step)
        {
            case TutorialStep.Move:
                TickMove(player);
                break;
            case TutorialStep.Dash:
                if (player.IsRolling) CompleteCurrentStep();
                break;
            case TutorialStep.DefeatFichona:
                if (!fichonaSpawned) SpawnTrainingFichona();
                TickFichonaWave();
                break;
            case TutorialStep.Streak:
                UpdateProgressBar((float)streakKills / RequiredStreakKills);
                if (streakKills >= RequiredStreakKills)
                    CompleteCurrentStep();
                break;
            case TutorialStep.Reload:
                TickReload(player);
                break;
            case TutorialStep.ToggleAim:
                if (AimSettings.Auto != initialAutoAim || Input.IsActionJustPressed("toggle_aim"))
                    CompleteCurrentStep();
                break;
            case TutorialStep.GoldenAndChips:
                if (!goldenSpawned) SpawnTrainingGolden();
                if (goldenDead && DropManager.CountPendingChips() == 0) CompleteCurrentStep();
                break;
            case TutorialStep.UseBar:
                TickUseBar(player, gm);
                break;
            case TutorialStep.UseDrink:
                TickUseDrink();
                break;
            case TutorialStep.UseWeaponSlot:
                TickUseWeaponSlot(player, gm);
                break;
            case TutorialStep.SwitchWeapon:
                TickSwitchWeapon(player);
                break;
            case TutorialStep.UseRoulette:
                TickUseRoulette(player, gm);
                break;
            case TutorialStep.DefeatWithNewWeapon:
                if (!newWeaponMobsSpawned) SpawnNewWeaponMobs();
                UpdateProgressBar((float)newWeaponKills / RequiredNewWeaponKills);
                break;
            case TutorialStep.ExitDoor:
                if (!exitOpened) OpenTutorialExit();
                break;
        }
    }

    void BeginStep(TutorialStep next)
    {
        Step = next;
        var player = PlayerController.Instance;
        var ws = player?.GetNodeOrNull<WeaponSystem>("WeaponSystem");

        if (Step == TutorialStep.ToggleAim)
            initialAutoAim = AimSettings.Auto;
        else if (Step == TutorialStep.UseDrink)
        {
            if (CountStoredDrinks() == 0)
                RunState.StoreDrink(DrinkType.Damage);
            storedDrinksAtStepStart = CountStoredDrinks();
        }
        else if (Step == TutorialStep.SwitchWeapon && ws != null)
            prevSelectedWeapon = ws.Selected;
        else if (Step == TutorialStep.ExitDoor)
            OpenTutorialExit();
        else if (Step == TutorialStep.Streak)
        {
            streakKills = 0;
            SpawnTrainingFichas(2);
        }

        RefreshTrackerUi();
    }

    void TickMove(PlayerController player)
    {
        if (!hasLastPlayerPos)
        {
            lastPlayerPos = player.GlobalPosition;
            hasLastPlayerPos = true;
            return;
        }
        float moved = player.GlobalPosition.DistanceTo(lastPlayerPos);
        lastPlayerPos = player.GlobalPosition;
        if (moved > 0.5f && moved < 200f)
        {
            movedDistance += moved;
            UpdateProgressBar(movedDistance / RequiredMoveDistance);
            if (movedDistance >= RequiredMoveDistance)
                CompleteCurrentStep();
        }
    }

    /// <summary>Cria cópia em memória de EnemyData sem drop aleatório de fichas (sem mutar o .tres em disco).</summary>
    static EnemyData CreateTrainingEnemy(EnemyData source)
    {
        var clone = source.CloneWithSharedFrames();
        clone.GuaranteedChip = false;
        clone.ChipDrops = 0;
        clone.ChipDropChance = 0f;
        return clone;
    }

    void SpawnTrainingFichona()
    {
        fichonaSpawned = true;
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichonaType == null) return;
        // HP 100% real para o jogador acompanhar a barra de vida e ver o Troco ao abater!
        spawner.Spawn(CreateTrainingEnemy(FichonaType), new Vector2(80f, -150f), hpMultiplier: 1.0f, isExtra: false, damageMultiplier: 0.50f);
        HUD.Instance?.ShowBanner("UMA FICHONA APARECEU!\nAO MORRER ELA SE DIVIDE EM FICHAS MENORES", CasinoUiTheme.Gold, 3.0f);
    }

    void SpawnTrainingFichas(int count)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;
        float x = -140f;
        for (int i = 0; i < count; i++)
        {
            spawner.Spawn(CreateTrainingEnemy(FichaType), new Vector2(x, -140f), hpMultiplier: 1.0f, isExtra: false, damageMultiplier: 0.50f);
            x += 140f;
        }
        HUD.Instance?.ShowBanner("STREAK EM JOGO!\nABATE OS INIMIGOS SEGUIDOS SEM LEVAR DANO DIRETO À VIDA", CasinoUiTheme.Cyan, 3.0f);
    }

    void TickFichonaWave()
    {
        int alive = EnemySpawner.Instance?.Active.Count ?? 0;
        activeTitleLabel.Text = alive > 0
            ? $"▶ Derrote a Fichona e o Troco (restam {alive})"
            : "▶ Derrote a Fichona e o Troco";
        if (fichonaSpawned && alive == 0)
            CompleteCurrentStep();
    }

    void TickReload(PlayerController player)
    {
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        bool reloadingNow = ws != null && ws.Weapons.Count > 0
            && ws.Weapons[Mathf.Clamp(ws.Selected, 0, ws.Weapons.Count - 1)].IsReloading;
        if (reloadingNow || Input.IsActionJustPressed("reload"))
            CompleteCurrentStep();
    }

    void SpawnTrainingGolden()
    {
        goldenSpawned = true;
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;

        var golden = EnemyData.CreateGoldenVariant(FichaType);
        golden.ChipDrops = 7; // 1 Ficha Bar + 2 Fichas Armas + 4 Fichas Roleta
        spawner.Spawn(golden, new Vector2(0f, -130f), hpMultiplier: 1.0f, isExtra: false, damageMultiplier: 0.50f);
        HUD.Instance?.ShowBanner("ELITE DOURADO EM CAMPO!\nABATA-O PARA GANHAR 7 FICHAS DE CASSINO", CasinoUiTheme.Gold, 3.2f);
    }

    static bool HasUsedStation(LoungeStationType type)
    {
        for (int i = 0; i < LoungeStation.All.Count; i++)
        {
            var s = LoungeStation.All[i];
            if (s != null && IsInstanceValid(s) && s.StationType == type && s.UsesInRoom > 0)
                return true;
        }
        return false;
    }

    void TickUseBar(PlayerController player, GameManager gm)
    {
        if (HasUsedStation(LoungeStationType.Bar) && !LoungeModalUI.IsOpen)
        {
            CompleteCurrentStep();
            return;
        }
        // Proteção anti-softlock caso o jogador fique sem fichas antes de usar o Bar (ex.: gastou no Caça-níquel)
        if (!LoungeModalUI.IsOpen && !SlotMachineUI.IsOpen && gm.Chips < LoungeRules.BarCost && DropManager.CountPendingChips() == 0)
        {
            int missing = LoungeRules.BarCost - gm.Chips;
            gm.AddChips(missing);
            string label = missing == 1 ? "TREINO: +1 FICHA!" : $"TREINO: +{missing} FICHAS!";
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -42f), label, CasinoUiTheme.Gold, 18);
        }
    }

    static int CountStoredDrinks()
    {
        int count = 0;
        for (int i = 0; i < DrinkRules.Count; i++)
            if (RunState.HasStoredDrink((DrinkType)i)) count++;
        return count;
    }

    void TickUseDrink()
    {
        int current = CountStoredDrinks();
        if (current == 0 || current < storedDrinksAtStepStart)
            CompleteCurrentStep();
    }

    void TickUseRoulette(PlayerController player, GameManager gm)
    {
        if (HasUsedStation(LoungeStationType.Roulette) && !LoungeModalUI.IsOpen)
        {
            CompleteCurrentStep();
            return;
        }
        int cost = LoungeRules.GetCost(LoungeStationType.Roulette, 1);
        if (!LoungeModalUI.IsOpen && !SlotMachineUI.IsOpen && gm.Chips < cost && DropManager.CountPendingChips() == 0)
        {
            int missing = cost - gm.Chips;
            gm.AddChips(missing);
            string label = missing == 1 ? "TREINO: +1 FICHA!" : $"TREINO: +{missing} FICHAS!";
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -42f), label, CasinoUiTheme.Gold, 18);
        }
    }

    void TickUseWeaponSlot(PlayerController player, GameManager gm)
    {
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        if (ws != null && ws.Weapons.Count >= 2 && !SlotMachineUI.IsOpen)
        {
            CompleteCurrentStep();
            return;
        }
        // Proteção anti-softlock caso o jogador recuse o giro do Caça-níquel de Armas
        if (!SlotMachineUI.IsOpen && !LoungeModalUI.IsOpen && gm.Chips < LoungeRules.WeaponSlotCost
            && (ws == null || ws.Weapons.Count < 2) && DropManager.CountPendingChips() == 0)
        {
            int missing = LoungeRules.WeaponSlotCost - gm.Chips;
            gm.AddChips(missing);
            string label = missing == 1 ? "TREINO: +1 FICHA!" : $"TREINO: +{missing} FICHAS!";
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -42f), label, CasinoUiTheme.Gold, 18);
        }
    }

    void TickSwitchWeapon(PlayerController player)
    {
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        if (ws != null && ws.Selected != prevSelectedWeapon)
            CompleteCurrentStep();
    }

    void SpawnNewWeaponMobs()
    {
        newWeaponMobsSpawned = true;
        newWeaponKills = 0;
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;

        var trainingFicha = CreateTrainingEnemy(FichaType);
        spawner.Spawn(trainingFicha, new Vector2(-180f, -140f), hpMultiplier: 1.0f, isExtra: false, damageMultiplier: 0.50f);
        spawner.Spawn(trainingFicha, new Vector2(180f, -140f), hpMultiplier: 1.0f, isExtra: false, damageMultiplier: 0.50f);
    }

    void OpenTutorialExit()
    {
        exitOpened = true;
        var exit = !string.IsNullOrEmpty(ExitPath) ? GetNodeOrNull<ExitDoor>(ExitPath) : ExitDoor.Instance;
        exit?.Open();
        AudioManager.Instance?.PlayStageClear();
        HUD.Instance?.ShowBanner("TUTORIAL CONCLUÍDO!\nATRAVESSE A PORTA SUPERIOR PARA COMEÇAR", CasinoUiTheme.Emerald, 5.0f);
    }

    void OnEnemyRemoved()
    {
        if (waitingTransition) return;

        if (Step == TutorialStep.GoldenAndChips && goldenSpawned && (EnemySpawner.Instance?.Active.Count ?? 0) == 0)
        {
            goldenDead = true;
            Drop.StartCollectAllChips();
        }
        else if (Step == TutorialStep.DefeatWithNewWeapon && newWeaponMobsSpawned)
        {
            newWeaponKills++;
            activeTitleLabel.Text = $"▶ Derrote 2 Fichas com a nova arma ({Mathf.Min(newWeaponKills, RequiredNewWeaponKills)}/{RequiredNewWeaponKills})";
            UpdateProgressBar((float)newWeaponKills / RequiredNewWeaponKills);
            if (newWeaponKills >= RequiredNewWeaponKills)
                CompleteCurrentStep();
        }
        else if (Step == TutorialStep.Streak)
        {
            streakKills++;
            activeTitleLabel.Text = $"▶ Derrote {streakKills}/{RequiredStreakKills} inimigos seguidos";
            UpdateProgressBar((float)streakKills / RequiredStreakKills);
            if (streakKills >= RequiredStreakKills)
                CompleteCurrentStep();
        }
    }

    void CompleteCurrentStep()
    {
        if (waitingTransition) return;
        AudioManager.Instance?.PlayPickup();
        var player = PlayerController.Instance;
        if (player != null && IsInstanceValid(player))
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f), "MISSÃO CONCLUÍDA ✓", CasinoUiTheme.Emerald, 20);

        if (Step == TutorialStep.ExitDoor) return;

        waitingTransition = true;
        transitionTimer = StepTransitionDelay;
        CasinoUiTheme.StyleCard(activeCard, CasinoUiTheme.Emerald, new Color(0.08f, 0.22f, 0.14f, 0.96f), padH: 12, padV: 9, radius: 10);
        activeTitleLabel.Text = $"✓ {StepTitles[(int)Step]}";
        activeTitleLabel.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        activeHintLabel.Text = "Mandou bem! Preparando a próxima missão...";
        progressBg.Visible = true;
        progressFill.Color = CasinoUiTheme.Emerald;
        UpdateProgressBar(0f);
    }

    void UpdateProgressBar(float frac)
    {
        if (progressBg == null || progressFill == null) return;
        float w = progressBg.Size.X > 1f ? progressBg.Size.X : 368f;
        progressFill.OffsetRight = w * Mathf.Clamp(frac, 0f, 1f);
    }

    void RefreshTrackerUi()
    {
        if (activeCard == null) return;
        int cur = (int)Step;
        headerCounterLabel.Text = $"MISSÃO {cur + 1}/{StepTitles.Length} · FASE 0";

        CasinoUiTheme.StyleCard(activeCard, CasinoUiTheme.Cyan, new Color(0.14f, 0.08f, 0.28f, 0.96f), padH: 12, padV: 9, radius: 10);
        activeTitleLabel.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        activeTitleLabel.Text = Step == TutorialStep.DefeatWithNewWeapon
            ? $"▶ Derrote 2 Fichas com a nova arma ({Mathf.Min(newWeaponKills, RequiredNewWeaponKills)}/{RequiredNewWeaponKills})"
            : $"▶ {StepTitles[cur]}";

        activeHintLabel.Text = Step switch
        {
            TutorialStep.Move => "Use WASD ou as Setas. Deslize suavemente pelas bordas e obstáculos.",
            TutorialStep.Dash => "Aperte [Espaço]: o Dash atravessa inimigos sem travar!",
            TutorialStep.DefeatFichona => "Sua arma atira sozinha na Mira Automática. Observe a barra de vida e o Troco!",
            TutorialStep.Streak => "Abates seguidos sem levar dano direto à vida geram Streak: 15 = ×1,25, 30 = ×1,50, 50 = ×2,00 (JACKPOT) nos pontos!",
            TutorialStep.Reload => "Aperte [R] para recarregar sua arma antes do pente zerar.",
            TutorialStep.ToggleAim => "Aperte [T] para alternar entre Mira Automática e Mira do Mouse (clique atira).",
            TutorialStep.GoldenAndChips => "Elites Dourados brilham em ouro e soltam Fichas usadas nas estações!",
            TutorialStep.UseBar => "Vá ao Balcão do Bar [E] e guarde uma bebida (aparece acima do Dash)!",
            TutorialStep.UseDrink => "Pressione [Z] (Cura), [X] (Dano) ou [C] (Velocidade) para consumir a bebida guardada!",
            TutorialStep.UseWeaponSlot => "Vá até o Caça-níquel de Armas (à esquerda, 2 Fichas), aperte [E] e escolha uma arma.",
            TutorialStep.SwitchWeapon => "Aperte [2] (ou use o Scroll do mouse) para equipar sua nova arma.",
            TutorialStep.UseRoulette => "Vá até a Mesa de Roleta (canto superior esquerdo, 4 Fichas) [E] e escolha 1 Passiva!",
            TutorialStep.DefeatWithNewWeapon => "Teste o poder de fogo da nova arma e passiva derrotando estas 2 Fichas!",
            _ => "Tudo pronto! Atravesse a porta superior para entrar no Cassino.",
        };

        bool showBar = Step == TutorialStep.Move || Step == TutorialStep.Streak || Step == TutorialStep.DefeatWithNewWeapon;
        progressBg.Visible = showBar;
        progressFill.Color = CasinoUiTheme.Cyan;
        if (!showBar) UpdateProgressBar(0f);

        foreach (Node child in miniListCol.GetChildren())
            child.QueueFree();

        // Mostra a última concluída (se houver) e a próxima missão para contexto limpo
        if (cur > 0)
            miniListCol.AddChild(MakeMiniLine($"✓ {StepTitles[cur - 1]}", CasinoUiTheme.Emerald));
        if (cur + 1 < StepTitles.Length)
            miniListCol.AddChild(MakeMiniLine($"○ Próxima: {StepTitles[cur + 1]}", CasinoUiTheme.TextMuted));
    }

    static Label MakeMiniLine(string text, Color color)
    {
        var l = new Label
        {
            Text = text,
            ClipText = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        l.AddThemeFontSizeOverride("font_size", 12);
        l.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }
}
