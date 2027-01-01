using System.Collections.Generic;
using Godot;

/// <summary>
/// Painel e atalhos de debug do Modo Sandbox (issue #23).
/// Aberto pelo botão SANDBOX do Menu Principal ou pela flag CLI --enemy-sandbox; 100% ausente na campanha normal.
/// Atalhos: [F1] mostra/oculta painel, [G] Dourado, [I] God Mode, [H] Cura, [F6] Trava, [F7] Fúria, [F8/Backspace] Limpar.
/// </summary>
public partial class EnemySandboxUI : CanvasLayer
{
    static EnemySandboxUI activeInstance;
    public static bool IsPanelVisible =>
        activeInstance != null && IsInstanceValid(activeInstance) && activeInstance.panel != null && activeInstance.panel.Visible;

    public static bool IsCollapsedPillVisible =>
        activeInstance != null && IsInstanceValid(activeInstance) && activeInstance.collapsedPill != null && activeInstance.collapsedPill.Visible;

    public static bool IsPointerOverUi()
    {
        if (activeInstance == null || !IsInstanceValid(activeInstance)) return false;
        var vp = activeInstance.GetViewport();
        if (vp == null) return false;
        Vector2 mouse = vp.GetMousePosition();
        if (activeInstance.panel != null && activeInstance.panel.Visible && activeInstance.panel.GetGlobalRect().HasPoint(mouse))
            return true;
        if (activeInstance.collapsedPill != null && activeInstance.collapsedPill.Visible && activeInstance.collapsedPill.GetGlobalRect().HasPoint(mouse))
            return true;
        return false;
    }

    PanelContainer panel;
    Button collapsedPill;
    Button goldenButton, godModeButton, pauseAllButton, pauseEnemiesButton, pauseWeaponsButton, forceLockButton, forceFuryButton, finishStageButton;
    Label statusLabel, stageLabel, bossInfoLabel, streakLabel, titlesLabel, achievementsSummaryLabel;

    const int StatStepPercent = 10;
    static readonly int[] SpawnMultipliers = { 1, 10, 50, 100 };
    readonly Button[] spawnMultButtons = new Button[4];
    int spawnMultiplier = 1;

    readonly List<VBoxContainer> pages = new List<VBoxContainer>();
    readonly List<Button> pageTabs = new List<Button>();
    readonly Button[] passiveButtons = new Button[PassiveCatalog.Count];
    readonly Label[] passiveLabels = new Label[PassiveCatalog.Count];
    readonly Label[] statLabels = new Label[System.Enum.GetValues(typeof(UpgradeStat)).Length];
    readonly Dictionary<string, Texture2D> frameCache = new Dictionary<string, Texture2D>();

    bool goldenMode;
    bool godMode;
    int stageScale = 1;
    float refreshTimer;

    public override void _Ready()
    {
        bool allowed = (GameManager.Instance != null && GameManager.Instance.EnemySandboxActive) ||
                       GameManager.HasEnemySandboxFlag(OS.GetCmdlineUserArgs());
        if (!allowed)
        {
            QueueFree();
            return;
        }

        activeInstance = this;
        Layer = 8;
        int runningStage = GameManager.Instance?.SandboxStageToRun ?? 0;
        if (runningStage > 0)
            stageScale = Mathf.Clamp(runningStage, 1, CampaignRules.TotalStages);
        BuildUi();
        RefreshStateLabels();
        RefreshStreak();
    }

    public override void _ExitTree()
    {
        if (activeInstance == this) activeInstance = null;
    }

    static WeaponSystem CurrentWeapons() => PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");

    public override void _Process(double delta)
    {
        refreshTimer -= (float)delta;
        if (refreshTimer > 0f) return;
        refreshTimer = 0.15f;
        RefreshBossInfo();
        RefreshStreak();
        RefreshAchievementsInfo();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;
        if (e is not InputEventKey key || !key.Pressed || key.Echo) return;

        switch (key.Keycode)
        {
            case Key.F1:
                TogglePanel();
                GetViewport().SetInputAsHandled();
                break;
            case Key.G:
                ToggleGolden();
                GetViewport().SetInputAsHandled();
                break;
            case Key.I:
                ToggleGodMode();
                GetViewport().SetInputAsHandled();
                break;
            case Key.H:
                HealPlayer();
                GetViewport().SetInputAsHandled();
                break;
            case Key.P:
                TogglePauseAll();
                GetViewport().SetInputAsHandled();
                break;
            case Key.F6:
                ForceBossLock();
                GetViewport().SetInputAsHandled();
                break;
            case Key.F7:
                ForceBossFury();
                GetViewport().SetInputAsHandled();
                break;
            case Key.F8:
            case Key.Backspace:
                ClearArena();
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    void BuildUi()
    {
        collapsedPill = new Button
        {
            Text = "SANDBOX [F1]",
            AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = -232f, OffsetRight = -16f, OffsetTop = 148f, OffsetBottom = 188f,
            FocusMode = Control.FocusModeEnum.None,
            Visible = false,
        };
        CasinoUiTheme.StyleButton(collapsedPill, UiTone.Cyan, fontSize: 15, minHeight: 40f);
        collapsedPill.Pressed += TogglePanel;
        AddChild(collapsedPill);

        panel = new PanelContainer
        {
            AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 0f, AnchorBottom = 1f,
            OffsetLeft = -376f, OffsetRight = -16f, OffsetTop = 148f, OffsetBottom = -140f,
            GrowHorizontal = Control.GrowDirection.Begin,
            ClipContents = true,
        };
        CasinoUiTheme.StylePanel(panel, CasinoUiTheme.Cyan, marginH: 10, marginV: 10, bgAlpha: 0.95f);
        AddChild(panel);

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel.AddChild(scroll);

        var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(col);

        var headerRow = new HBoxContainer();
        headerRow.AddThemeConstantOverride("separation", 6);
        col.AddChild(headerRow);
        var title = CasinoUiTheme.MakeSectionHeader("SANDBOX / DEBUG", CasinoUiTheme.Cyan, 18);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        headerRow.AddChild(title);
        var hideBtn = MakeSmallButton("F1 −", TogglePanel, UiTone.Slate);
        headerRow.AddChild(hideBtn);

        statusLabel = MakeLabel("Pronto · [1-2/Scroll] troca de arma", 13, CasinoUiTheme.TextSecondary);
        col.AddChild(statusLabel);

        // Opções de spawn e jogador
        var optRow = new HBoxContainer();
        optRow.AddThemeConstantOverride("separation", 6);
        col.AddChild(optRow);
        goldenButton = MakeButton("DOURADO: OFF [G]", ToggleGolden, UiTone.Slate, 12);
        godModeButton = MakeButton("GOD: OFF [I]", ToggleGodMode, UiTone.Slate, 12);
        optRow.AddChild(goldenButton);
        optRow.AddChild(godModeButton);

        pauseAllButton = MakeButton("PAUSAR TUDO [P]", TogglePauseAll, UiTone.Slate, 12);
        col.AddChild(pauseAllButton);

        var pauseSplitRow = new HBoxContainer();
        pauseSplitRow.AddThemeConstantOverride("separation", 6);
        col.AddChild(pauseSplitRow);
        pauseEnemiesButton = MakeButton("INIMIGOS: ATIVOS", TogglePauseEnemies, UiTone.Slate, 11);
        pauseWeaponsButton = MakeButton("ARMAS: ATIVAS", TogglePauseWeapons, UiTone.Slate, 11);
        pauseSplitRow.AddChild(pauseEnemiesButton);
        pauseSplitRow.AddChild(pauseWeaponsButton);

        var stageRow = new HBoxContainer();
        stageRow.AddThemeConstantOverride("separation", 6);
        col.AddChild(stageRow);
        stageRow.AddChild(MakeSmallButton("-", () => ChangeStage(-1), UiTone.Slate));
        stageLabel = MakeLabel("Escala F1 (1,00x)", 13, CasinoUiTheme.TextPrimary);
        stageLabel.HorizontalAlignment = HorizontalAlignment.Center;
        stageLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        stageRow.AddChild(stageLabel);
        stageRow.AddChild(MakeSmallButton("+", () => ChangeStage(1), UiTone.Slate));
        stageRow.AddChild(MakeSmallButton("CURAR [H]", HealPlayer, UiTone.Emerald));

        var chipsRow = new HBoxContainer();
        chipsRow.AddThemeConstantOverride("separation", 6);
        col.AddChild(chipsRow);
        chipsRow.AddChild(MakeButton("+10 FICHAS", () => GiveChips(10), UiTone.Gold, 13));
        chipsRow.AddChild(MakeButton("+50 FICHAS", () => GiveChips(50), UiTone.Gold, 13));

        var tabRow = new GridContainer { Columns = 3 };
        tabRow.AddThemeConstantOverride("h_separation", 5);
        tabRow.AddThemeConstantOverride("v_separation", 5);
        col.AddChild(tabRow);
        var enemiesPage = AddPage(col, tabRow, "INIMIGOS");
        var weaponsPage = AddPage(col, tabRow, "ARMAS");
        var passivesPage = AddPage(col, tabRow, "PASSIVAS");
        var statsPage = AddPage(col, tabRow, "ATRIBUTOS");
        var roomsPage = AddPage(col, tabRow, "FASES");
        var achievementsPage = AddPage(col, tabRow, "CONQUISTAS");
        BuildPassivesPage(passivesPage);
        BuildStatsPage(statsPage);
        BuildRoomsPage(roomsPage);
        BuildAchievementsPage(achievementsPage);
        ShowPage(0);

        // Card dedicado e limpo no topo para controle rápido da arma atualmente equipada na mão (sem precisar rolar 13 armas)
        var handCard = new PanelContainer();
        CasinoUiTheme.StyleCard(handCard, WeaponEvolutionCatalog.DiamondColor, WeaponEvolutionCatalog.DiamondDarkBg, padH: 8, padV: 7, radius: 9);
        weaponsPage.AddChild(handCard);

        var handCol = new VBoxContainer();
        handCol.AddThemeConstantOverride("separation", 6);
        handCard.AddChild(handCol);

        var handHeader = CasinoUiTheme.MakeSectionHeader("ARMA NA MÃO (AJUSTE RÁPIDO)", WeaponEvolutionCatalog.DiamondBright, 12);
        handCol.AddChild(handHeader);

        var levelRow = new HBoxContainer();
        levelRow.AddThemeConstantOverride("separation", 4);
        handCol.AddChild(levelRow);
        levelRow.AddChild(MakeCompactButton("Nv 1", () => SetSelectedWeaponLevel(1), UiTone.Slate));
        levelRow.AddChild(MakeCompactButton("-1", () => AdjustSelectedLevelInSandbox(-1), UiTone.Slate));
        levelRow.AddChild(MakeCompactButton("+1", () => AdjustSelectedLevelInSandbox(1), UiTone.Purple));
        levelRow.AddChild(MakeCompactButton("Nv 5", () => SetSelectedWeaponLevel(5), UiTone.Cyan));
        levelRow.AddChild(MakeCompactButton("Nv 10", () => SetSelectedWeaponLevel(10), UiTone.Gold));

        var evolveHandBtn = MakeButton("◆ EVOLUIR NA MÃO (1 CLIQUE)", EvolveSelectedInSandbox, UiTone.Cyan, 12);
        PrestigeCardOverlay.Attach(evolveHandBtn, WeaponPrestigeTier.Diamond, compact: true);
        handCol.AddChild(evolveHandBtn);

        weaponsPage.AddChild(MakeSectionHeader("ARMAS (2 SLOTS · PEGAR TROCA A DA MÃO)"));
        foreach (string path in WeaponSystem.OfficialWeaponPaths)
        {
            var data = GD.Load<WeaponData>(path);
            if (data == null) continue;
            var card = new PanelContainer();
            CasinoUiTheme.StyleCard(card, new Color(0.42f, 0.34f, 0.65f, 0.72f), CasinoUiTheme.CardBgDark, padH: 8, padV: 5, radius: 8);
            weaponsPage.AddChild(card);

            var cardCol = new VBoxContainer();
            cardCol.AddThemeConstantOverride("separation", 4);
            card.AddChild(cardCol);

            var titleRow = new HBoxContainer();
            titleRow.AddThemeConstantOverride("separation", 6);
            cardCol.AddChild(titleRow);
            titleRow.AddChild(MakeThumb(CasinoUiTheme.LoadTexture(SlotMachineUI.WeaponFramePath(data)), 24));
            var name = MakeLabel(data.WeaponName, 13, CasinoUiTheme.TextPrimary);
            name.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
            name.AutowrapMode = TextServer.AutowrapMode.Off;
            name.ClipText = true;
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            name.VerticalAlignment = VerticalAlignment.Center;
            titleRow.AddChild(name);

            var btnRow = new HBoxContainer();
            btnRow.AddThemeConstantOverride("separation", 4);
            cardCol.AddChild(btnRow);
            btnRow.AddChild(MakeCompactButton("Pegar", () => GiveWeapon(data, 0), UiTone.Cyan));
            btnRow.AddChild(MakeCompactButton("-1", () => AdjustWeaponLevelInSandbox(data, -1), UiTone.Slate));
            btnRow.AddChild(MakeCompactButton("+1", () => GiveWeapon(data, 1), UiTone.Purple));
            btnRow.AddChild(MakeCompactButton("Nv 10", () => GiveWeapon(data, WeaponInstance.MaxLevel), UiTone.Gold));
            btnRow.AddChild(MakeCompactButton("Evo", () => EvolveWeaponInSandbox(data), UiTone.Emerald));
        }

        // 7 arquétipos de inimigos com seletor de quantidade (1x, 10x, 50x, 100x) e ícones reais
        enemiesPage.AddChild(MakeSectionHeader("INIMIGOS (QUANTIDADE POR CLIQUE)"));
        var multRow = new HBoxContainer();
        multRow.AddThemeConstantOverride("separation", 5);
        enemiesPage.AddChild(multRow);
        for (int i = 0; i < SpawnMultipliers.Length; i++)
        {
            int mult = SpawnMultipliers[i];
            var mb = MakeButton($"{mult}×", () => SetSpawnMultiplier(mult), mult == spawnMultiplier ? UiTone.Gold : UiTone.Slate, 13);
            multRow.AddChild(mb);
            spawnMultButtons[i] = mb;
        }

        var enemyGrid = new GridContainer { Columns = 2 };
        enemyGrid.AddThemeConstantOverride("h_separation", 6);
        enemyGrid.AddThemeConstantOverride("v_separation", 6);
        enemiesPage.AddChild(enemyGrid);
        foreach (var opt in EnemySandboxRules.Enemies)
        {
            var captured = opt;
            enemyGrid.AddChild(MakeEntityButton(captured.Label, EnemyIcon(captured.Kind), () => SpawnEnemy(captured), UiTone.Slate, 28));
        }

        // 3 Bosses com ícones reais
        enemiesPage.AddChild(MakeSectionHeader("BOSSES (OFICIAIS)"));
        foreach (var bossOpt in EnemySandboxRules.Bosses)
        {
            var captured = bossOpt;
            enemiesPage.AddChild(MakeEntityButton($"Invocar {captured.Label}", BossIcon(captured.Boss), () => SpawnBoss(captured), UiTone.Purple, 32));
        }

        // Transições de Trava de Fase / Fúria
        enemiesPage.AddChild(MakeSectionHeader("TRANSIÇÕES DO BOSS"));
        bossInfoLabel = MakeLabel("Nenhum boss ativo", 13, CasinoUiTheme.TextSecondary);
        enemiesPage.AddChild(bossInfoLabel);

        var bossCtrlRow = new HBoxContainer();
        bossCtrlRow.AddThemeConstantOverride("separation", 6);
        enemiesPage.AddChild(bossCtrlRow);
        forceLockButton = MakeButton("TRAVA [F6]", ForceBossLock, UiTone.Gold, 13);
        forceFuryButton = MakeButton("FÚRIA [F7]", ForceBossFury, UiTone.Crimson, 13);
        bossCtrlRow.AddChild(forceLockButton);
        bossCtrlRow.AddChild(forceFuryButton);

        // Encerrar fase (quando rodando fase real) + Limpar arena
        finishStageButton = MakeButton("ENCERRAR FASE AGORA", FinishStageNow, UiTone.Gold, 13);
        finishStageButton.Visible = HordeDirector.Instance?.IsSandboxStageRunning == true;
        enemiesPage.AddChild(finishStageButton);
        enemiesPage.AddChild(MakeButton("LIMPAR ARENA [F8 / Backspace]", ClearArena, UiTone.Crimson, 13));
    }

    VBoxContainer AddPage(VBoxContainer parent, GridContainer tabRow, string title)
    {
        int index = pages.Count;
        var page = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", 8);
        parent.AddChild(page);
        pages.Add(page);

        var tab = MakeButton(title, () => ShowPage(index), UiTone.Tab, 12);
        tabRow.AddChild(tab);
        pageTabs.Add(tab);
        return page;
    }

    void ShowPage(int index)
    {
        for (int i = 0; i < pages.Count; i++)
        {
            bool active = i == index;
            pages[i].Visible = active;
            CasinoUiTheme.StyleButton(pageTabs[i], active ? UiTone.TabActive : UiTone.Tab, fontSize: 12, minHeight: 32f, padH: 8, padV: 4);
        }
        RefreshPassives();
        RefreshStats();
        RefreshAchievementsInfo();
    }

    void BuildPassivesPage(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader("PASSIVAS DA ROLETA (CLIQUE LIGA/DESLIGA)"));
        for (int i = 0; i < PassiveCatalog.Count; i++)
        {
            var passive = (Passive)i;
            var (button, lbl) = MakeEntityButtonWithLabel(
                PassiveCatalog.Name(passive),
                CasinoUiTheme.LoadTexture(LoungeModalUI.PassiveFramePath(passive)),
                () => TogglePassive(passive),
                UiTone.Slate,
                30);
            page.AddChild(button);
            passiveButtons[i] = button;
            passiveLabels[i] = lbl;
            var evoLines = WeaponEvolutionCatalog.DescribeRecipeLinesForPassive(passive);
            for (int r = 0; r < evoLines.Count; r++)
            {
                var evoLabel = MakeLabel($"◆ Evolui: {evoLines[r]}", 11, WeaponEvolutionCatalog.DiamondBright);
                evoLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
                page.AddChild(evoLabel);
            }
            var description = MakeLabel(PassiveCatalog.Description(passive), 11, CasinoUiTheme.TextSecondary);
            page.AddChild(description);
        }
    }

    void BuildStatsPage(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader($"ATRIBUTOS DA RUN (±{StatStepPercent}% POR CLIQUE)"));
        foreach (UpgradeStat stat in System.Enum.GetValues(typeof(UpgradeStat)))
        {
            var captured = stat;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            page.AddChild(row);
            var label = MakeLabel("", 13, CasinoUiTheme.TextPrimary);
            label.AutowrapMode = TextServer.AutowrapMode.Off;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(label);
            statLabels[(int)stat] = label;
            row.AddChild(MakeSmallButton($"-{StatStepPercent}%", () => ChangeStat(captured, -StatStepPercent), UiTone.Slate));
            row.AddChild(MakeSmallButton($"+{StatStepPercent}%", () => ChangeStat(captured, StatStepPercent), UiTone.Cyan));
        }

        page.AddChild(MakeSectionHeader("BEBIDAS"));
        foreach (DrinkType drink in System.Enum.GetValues(typeof(DrinkType)))
        {
            var captured = drink;
            string iconPath = captured switch
            {
                DrinkType.Heal => "res://assets/molduras/bar/cura.png",
                DrinkType.Damage => "res://assets/molduras/bar/dano.png",
                _ => "res://assets/molduras/bar/velocidade.png",
            };
            page.AddChild(MakeEntityButton($"Tomar Bebida de {DrinkRules.Name(captured)}", CasinoUiTheme.LoadTexture(iconPath), () =>
            {
                RunState.Consume(captured);
                SetStatus($"Bebida: {DrinkRules.Name(captured)}");
            }, UiTone.Purple, 26));
        }

        // Card compacto de Streak e Títulos (apenas Sandbox: não grava conquista nem título).
        var streakCard = new PanelContainer();
        CasinoUiTheme.StyleCard(streakCard, CasinoUiTheme.Gold, new Color(0.10f, 0.06f, 0.16f, 0.92f), padH: 8, padV: 7, radius: 9);
        page.AddChild(streakCard);

        var streakCol = new VBoxContainer();
        streakCol.AddThemeConstantOverride("separation", 5);
        streakCard.AddChild(streakCol);

        var streakHeaderRow = new HBoxContainer();
        streakHeaderRow.AddThemeConstantOverride("separation", 6);
        streakCol.AddChild(streakHeaderRow);
        streakHeaderRow.AddChild(MakeSectionHeader("STREAK / MÃO QUENTE"));
        streakLabel = MakeLabel("0  ·  ×1,00", 12, CasinoUiTheme.TextPrimary);
        streakLabel.HorizontalAlignment = HorizontalAlignment.Right;
        streakLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        streakHeaderRow.AddChild(streakLabel);

        var streakBtnGrid = new GridContainer { Columns = 2 };
        streakBtnGrid.AddThemeConstantOverride("h_separation", 5);
        streakBtnGrid.AddThemeConstantOverride("v_separation", 4);
        streakCol.AddChild(streakBtnGrid);
        streakBtnGrid.AddChild(MakeCompactButton("0 (×1,00)", () => SetStreak(0), UiTone.Slate));
        streakBtnGrid.AddChild(MakeCompactButton("15 (×1,25)", () => SetStreak(15), UiTone.Cyan));
        streakBtnGrid.AddChild(MakeCompactButton("30 (×1,50)", () => SetStreak(30), UiTone.Purple));
        streakBtnGrid.AddChild(MakeCompactButton("50 · JACKPOT (×2,00)", () => SetStreak(50), UiTone.Gold));

        titlesLabel = MakeLabel("TÍTULOS: —", 11, CasinoUiTheme.TextSecondary);
        titlesLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        streakCol.AddChild(titlesLabel);
    }

    void BuildRoomsPage(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader("EXECUTAR FASE REAL (1 A 15, COM SANDBOX)"));
        var stageGrid = new GridContainer { Columns = 5 };
        stageGrid.AddThemeConstantOverride("h_separation", 5);
        stageGrid.AddThemeConstantOverride("v_separation", 5);
        page.AddChild(stageGrid);
        for (int s = 1; s <= CampaignRules.TotalStages; s++)
        {
            int capturedStage = s;
            bool isBoss = RoundRules.IsBossRound(s);
            var btn = MakeButton(isBoss ? $"F{s}★" : $"F{s}", () => GameManager.Instance?.SandboxRunStage(capturedStage),
                isBoss ? UiTone.Crimson : UiTone.Cyan, 12);
            btn.CustomMinimumSize = new Vector2(0f, 34f);
            stageGrid.AddChild(btn);
        }
        page.AddChild(MakeButton("ENCERRAR FASE AGORA", FinishStageNow, UiTone.Gold, 13));
        page.AddChild(MakeLabel("Ao concluir ou encerrar, você permanece livre no mapa escolhido.", 11, CasinoUiTheme.TextSecondary));

        page.AddChild(MakeSectionHeader("SALAS LIVRES (SEM HORDA, MANTÉM A BUILD)"));
        for (int act = 1; act <= 3; act++)
        {
            var theme = CampaignRules.GetActTheme(act);
            page.AddChild(MakeButton($"Ato {act}: {theme.Name}", () => GoToRoom(theme.NormalScenePath), UiTone.Slate, 13));
        }
        page.AddChild(MakeButton("Arena do Boss (Livre)", () => GoToRoom(CampaignRules.BossScenePath), UiTone.Purple, 13));
        page.AddChild(MakeButton("Sala de Descanso", () => GoToRoom(GameManager.LoungeScenePath), UiTone.Emerald, 13));
        page.AddChild(MakeButton("Sala de Desafio (Livre)", () => GoToRoom(GameManager.ChallengeScenePath), UiTone.Crimson, 13));
        page.AddChild(MakeButton("Sala VIP Clandestina", () => GoToRoom(GameManager.VipClandestineScenePath), UiTone.Gold, 13));

        page.AddChild(MakeSectionHeader("RECURSOS (PARA AS ESTAÇÕES DA SALA)"));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        page.AddChild(row);
        row.AddChild(MakeButton("+10 fichas", () => GiveChips(10), UiTone.Gold, 13));
        row.AddChild(MakeButton("+$100", () =>
        {
            GameManager.Instance?.AddDollars(100);
            SetStatus($"$ da run: {GameManager.Instance?.RunDollars}");
        }, UiTone.Emerald, 13));
    }

    void BuildAchievementsPage(VBoxContainer page)
    {
        var isoCard = new PanelContainer();
        CasinoUiTheme.StyleCard(isoCard, new Color(0.42f, 0.34f, 0.65f, 0.85f), new Color(0.08f, 0.05f, 0.14f, 0.94f), padH: 10, padV: 8, radius: 9);
        page.AddChild(isoCard);
        var isoCol = new VBoxContainer();
        isoCol.AddThemeConstantOverride("separation", 4);
        isoCard.AddChild(isoCol);
        isoCol.AddChild(CasinoUiTheme.MakeSectionHeader("ISOLAMENTO DO SANDBOX ATIVO", CasinoUiTheme.Cyan, 13));
        var isoBody = MakeLabel(
            "Previews são 100% simulados: nunca gravam conquistas, Vouchers, Lore ou $ no save real.",
            13, new Color(0.86f, 0.84f, 0.94f));
        isoBody.AddThemeConstantOverride("line_spacing", 3);
        isoCol.AddChild(isoBody);

        page.AddChild(MakeSectionHeader("PREVIEW DE TOASTS & ÁUDIO (#130)"));
        page.AddChild(MakeButton("Conquista Normal (+$150)", () =>
        {
            var def = AchievementCatalog.Get("ach_alquimista_do_cassino");
            AchievementToastOverlay.Instance?.ShowPreviewAchievement(def);
            SetStatus("Preview: Conquista Normal (sem gravar save)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Conquista Secreta (??? + Voucher)", () =>
        {
            var def = AchievementCatalog.Get("ach_casa_sempre_vence");
            AchievementToastOverlay.Instance?.ShowPreviewAchievement(def);
            SetStatus("Preview: Conquista Secreta (sem gravar save)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Voucher Grátis da Loja", () =>
        {
            AchievementToastOverlay.Instance?.ShowPreviewVoucher(VoucherKind.General, convertedToDollars: false);
            SetStatus("Preview: Voucher Grátis da Loja");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Voucher Convertido (+$300)", () =>
        {
            AchievementToastOverlay.Instance?.ShowPreviewVoucher(VoucherKind.CharacterPassive, convertedToDollars: true);
            SetStatus("Preview: Conversão automática de Voucher (+$300)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Missão de Personagem (50/50)", () =>
        {
            var mission = AchievementCatalog.GetUnlockMission("unlock_barman_cliente_recorrente");
            AchievementToastOverlay.Instance?.ShowPreviewUnlockMission(mission);
            SetStatus("Preview: Missão de Desbloqueio Gratuito (#125)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Fila Múltipla (3 Toasts em sequência)", () =>
        {
            var overlay = AchievementToastOverlay.Instance;
            if (overlay == null) return;
            overlay.ShowPreviewAchievement(AchievementCatalog.Get("ach_cortem_a_cabeca"));
            overlay.ShowPreviewAchievement(AchievementCatalog.Get("ach_cara_e_a_coragem"));
            overlay.ShowPreviewVoucher(VoucherKind.General, convertedToDollars: true);
            SetStatus("Preview: fila de 3 toasts em sequência");
        }, UiTone.Purple, 13));

        var infoCard = new PanelContainer();
        CasinoUiTheme.StyleCard(infoCard, new Color(0.48f, 0.38f, 0.72f, 0.85f), new Color(0.08f, 0.05f, 0.14f, 0.94f), padH: 10, padV: 8, radius: 9);
        page.AddChild(infoCard);
        var infoCol = new VBoxContainer();
        infoCol.AddThemeConstantOverride("separation", 5);
        infoCard.AddChild(infoCol);
        infoCol.AddChild(MakeSectionHeader("TELEMETRIA & SAVE REAL (SOMENTE LEITURA)"));
        achievementsSummaryLabel = MakeLabel("Carregando...", 13, CasinoUiTheme.TextPrimary);
        achievementsSummaryLabel.AddThemeConstantOverride("line_spacing", 4);
        infoCol.AddChild(achievementsSummaryLabel);
    }

    void SetSpawnMultiplier(int mult)
    {
        spawnMultiplier = mult;
        for (int i = 0; i < SpawnMultipliers.Length; i++)
            if (spawnMultButtons[i] != null)
                CasinoUiTheme.StyleButton(spawnMultButtons[i], SpawnMultipliers[i] == mult ? UiTone.Gold : UiTone.Slate, fontSize: 13, minHeight: 34f, padH: 8, padV: 5);
        SetStatus($"Multiplicador de spawn: {mult}×");
    }

    void FinishStageNow()
    {
        if (HordeDirector.Instance != null)
        {
            HordeDirector.Instance.DebugFinishStageNow();
            SetStatus("Fase encerrada imediatamente!");
        }
        else
        {
            ClearArena();
        }
    }

    void GiveChips(int amount)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.AddChips(amount);
        SetStatus($"Fichas: {gm.Chips}");
    }

    void GoToRoom(string scenePath)
    {
        GameManager.Instance?.SandboxGoTo(scenePath);
    }

    static string StatName(UpgradeStat stat) => stat switch
    {
        UpgradeStat.MaxHp => "Vida máx",
        UpgradeStat.MoveSpeed => "Velocidade",
        UpgradeStat.DashCooldown => "Recarga dash",
        UpgradeStat.Damage => "Dano",
        UpgradeStat.Magazine => "Pente",
        UpgradeStat.Reload => "Recarga arma",
        _ => stat.ToString(),
    };

    void TogglePassive(Passive passive)
    {
        bool had = RunState.Has(passive);
        if (had) RunState.RemovePassive(passive);
        else RunState.AddPassive(passive);
        RefreshPassives();
        SetStatus($"{PassiveCatalog.Name(passive)} {(had ? "desligada" : "ligada")}");
    }

    void ChangeStat(UpgradeStat stat, int percent)
    {
        int current = Mathf.RoundToInt(RunState.Bonus(stat) * 100f);
        int delta = Mathf.Max(percent, -current);
        if (delta == 0) return;
        RunState.AddRawBonus(stat, delta / 100f);
        RefreshStats();
        int updated = Mathf.RoundToInt(RunState.Bonus(stat) * 100f);
        SetStatus($"{StatName(stat)}: +{updated}%");
    }

    void RefreshPassives()
    {
        for (int i = 0; i < passiveButtons.Length; i++)
        {
            var button = passiveButtons[i];
            if (button == null) continue;
            bool on = RunState.Has((Passive)i);
            CasinoUiTheme.StyleOptionCardButton(button, on ? CasinoUiTheme.Gold : new Color(0.42f, 0.34f, 0.65f, 0.78f), highlighted: on);
            if (passiveLabels[i] != null)
            {
                passiveLabels[i].Text = on ? $"✓ {PassiveCatalog.Name((Passive)i)}" : PassiveCatalog.Name((Passive)i);
                passiveLabels[i].AddThemeColorOverride("font_color", on ? CasinoUiTheme.GoldBright : CasinoUiTheme.TextPrimary);
            }
        }
    }

    void RefreshStats()
    {
        foreach (UpgradeStat stat in System.Enum.GetValues(typeof(UpgradeStat)))
        {
            var label = statLabels[(int)stat];
            if (label != null) label.Text = $"{StatName(stat)}: +{Mathf.RoundToInt(RunState.Bonus(stat) * 100f)}%";
        }
    }

    static Label MakeLabel(string text, int size, Color color)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }

    static Label MakeSectionHeader(string text) => CasinoUiTheme.MakeSectionHeader(text, CasinoUiTheme.Gold, 13);

    static Button MakeButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate, int fontSize = 13)
    {
        var b = new Button
        {
            Text = text,
            ClipText = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, 34f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(b, tone, fontSize: fontSize, minHeight: 34f, padH: 8, padV: 5);
        b.Pressed += onPressed;
        return b;
    }

    static Button MakeSmallButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate)
    {
        var b = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(32f, 30f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(b, tone, fontSize: 12, minHeight: 30f, padH: 8, padV: 4);
        b.Pressed += onPressed;
        return b;
    }

    static Button MakeCompactButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate)
    {
        var b = new Button
        {
            Text = text,
            ClipText = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, 26f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(b, tone, fontSize: 11, minHeight: 26f, padH: 5, padV: 3);
        b.Pressed += onPressed;
        return b;
    }

    static TextureRect MakeThumb(Texture2D tex, int size) => new TextureRect
    {
        Texture = tex,
        CustomMinimumSize = new Vector2(size, size),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    static Button MakeEntityButton(string text, Texture2D icon, System.Action onPressed, UiTone tone, int iconSize)
    {
        var (btn, _) = MakeEntityButtonWithLabel(text, icon, onPressed, tone, iconSize);
        return btn;
    }

    static (Button Button, Label Label) MakeEntityButtonWithLabel(string text, Texture2D icon, System.Action onPressed, UiTone tone, int iconSize)
    {
        var b = new Button
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, iconSize + 12f),
            FocusMode = Control.FocusModeEnum.None,
        };
        Color border = tone switch
        {
            UiTone.Purple => CasinoUiTheme.PurpleAccent,
            UiTone.Gold => CasinoUiTheme.Gold,
            UiTone.Cyan => CasinoUiTheme.Cyan,
            _ => new Color(0.48f, 0.38f, 0.72f, 0.85f),
        };
        CasinoUiTheme.StyleOptionCardButton(b, border, highlighted: tone == UiTone.Purple || tone == UiTone.Gold);
        b.Pressed += onPressed;

        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        row.OffsetLeft = 8f; row.OffsetRight = -8f;
        row.OffsetTop = 4f; row.OffsetBottom = -6f;
        row.AddThemeConstantOverride("separation", 8);
        b.AddChild(row);

        if (icon != null) row.AddChild(MakeThumb(icon, iconSize));

        var lbl = new Label
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        lbl.AddThemeFontSizeOverride("font_size", 13);
        lbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        lbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        CasinoUiTheme.ApplyOutline(lbl, 3, shadow: false);
        row.AddChild(lbl);

        return (b, lbl);
    }

    Texture2D LoadFirstFrame(string path, int fw, int fh)
    {
        string key = $"{path}|{fw}x{fh}";
        if (frameCache.TryGetValue(key, out var cached)) return cached;
        var raw = CasinoUiTheme.LoadTexture(path);
        if (raw == null) return null;
        Texture2D result = raw;
        if (fw > 0 && fh > 0 && raw.GetWidth() >= fw && raw.GetHeight() >= fh)
            result = new AtlasTexture { Atlas = raw, Region = new Rect2(0, 0, fw, fh) };
        frameCache[key] = result;
        return result;
    }

    Texture2D EnemyIcon(EnemyKind kind) => kind switch
    {
        EnemyKind.Ficha => LoadFirstFrame("res://assets/Dicehead and Casino Asset Pack/Enemies/Poker_Chip/Poker_Chip_Chase.png", 32, 32),
        EnemyKind.Fichona => LoadFirstFrame("res://assets/Dicehead and Casino Asset Pack/Enemies/Poker_Chip_Boss/Boss_Chase.png", 64, 64),
        EnemyKind.Champanhe => LoadFirstFrame("res://assets/Dicehead and Casino Asset Pack/Enemies/Bottle/Bottle_Chase.png", 32, 32),
        EnemyKind.CartaEspadas => LoadFirstFrame("res://assets/sprites/spritesheet_encapuzado_frente.png", 40, 40),
        EnemyKind.CartaOuros => LoadFirstFrame("res://assets/sprites/spritesheet_losango_frente.png", 40, 40),
        EnemyKind.CartaPaus => LoadFirstFrame("res://assets/sprites/spritesheet_chefe_paus_frente.png", 32, 51),
        EnemyKind.CartaCopas => LoadFirstFrame("res://assets/sprites/spritesheet_coracao_grande_frente.png", 40, 40),
        _ => null,
    };

    Texture2D BossIcon(BossKind boss) => boss switch
    {
        BossKind.Rainha => LoadFirstFrame("res://assets/sprites/spritesheet_rainha_frente.png", 32, 51),
        BossKind.Rei => LoadFirstFrame("res://assets/sprites/spritesheet_tigre_frente.png", 32, 51),
        BossKind.MaquinaCacaNiquel => LoadFirstFrame("res://assets/sprites/spritesheet_niquel_frente.png", 32, 61),
        _ => null,
    };

    void TogglePanel()
    {
        panel.Visible = !panel.Visible;
        collapsedPill.Visible = !panel.Visible;
    }

    void ToggleGolden()
    {
        goldenMode = !goldenMode;
        RefreshStateLabels();
        SetStatus(goldenMode ? "Variante Dourada ATIVADA" : "Variante Dourada DESATIVADA");
    }

    void ToggleGodMode()
    {
        godMode = !godMode;
        if (PlayerController.Instance != null && IsInstanceValid(PlayerController.Instance))
            PlayerController.Instance.DebugGodMode = godMode;
        RefreshStateLabels();
        SetStatus(godMode ? "God Mode ATIVADO (sem dano)" : "God Mode DESATIVADO");
    }

    void TogglePauseAll()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        bool bothPaused = gm.IsSandboxEnemiesPaused && gm.IsSandboxWeaponsPaused;
        bool next = !bothPaused;
        gm.SetSandboxPause(next, next);
        RefreshStateLabels();
        SetStatus(next ? "TUDO PAUSADO (inimigos, spawns e armas)" : "Inimigos e armas RETOMADOS");
    }

    void TogglePauseEnemies()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        bool next = !gm.IsSandboxEnemiesPaused;
        gm.SetSandboxPause(next, gm.IsSandboxWeaponsPaused);
        RefreshStateLabels();
        SetStatus(next ? "Inimigos e spawns PAUSADOS" : "Inimigos e spawns RETOMADOS");
    }

    void TogglePauseWeapons()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        bool next = !gm.IsSandboxWeaponsPaused;
        gm.SetSandboxPause(gm.IsSandboxEnemiesPaused, next);
        RefreshStateLabels();
        SetStatus(next ? "Armas do jogador PAUSADAS" : "Armas do jogador RETOMADAS");
    }

    void ChangeStage(int delta)
    {
        stageScale = Mathf.Clamp(stageScale + delta, 1, CampaignRules.TotalStages);
        HordeDirector.Instance?.SetSandboxStageScale(stageScale);
        RefreshStateLabels();
    }

    void HealPlayer()
    {
        var p = PlayerController.Instance;
        if (p == null || !IsInstanceValid(p)) return;
        p.Heal(p.MaxHp);
        SetStatus("HP restaurado (100%)");
    }

    void GiveWeapon(WeaponData data, int extraLevels)
    {
        var ws = CurrentWeapons();
        if (ws == null) return;
        var owned = ws.Find(data);
        if (owned != null)
        {
            if (extraLevels > 0) ws.AddOrUpgrade(data, extraLevels);
            SetStatus($"{owned.DisplayName} Nv {owned.Level}");
            return;
        }
        int level = Mathf.Max(1, extraLevels);
        if (ws.NeedsSlotReplacement(data)) ws.ReplaceSlot(ws.Selected, data, level, inheritLevel: false);
        else ws.AddOrUpgrade(data, level);
        var equipped = ws.Find(data);
        SetStatus($"Pegou {equipped?.DisplayName ?? data.WeaponName} (Nv {equipped?.Level ?? level})");
    }

    void SetSelectedWeaponLevel(int level)
    {
        var ws = CurrentWeapons();
        if (ws == null || ws.Weapons.Count == 0) return;
        int idx = Mathf.Clamp(ws.Selected, 0, ws.Weapons.Count - 1);
        var current = ws.Weapons[idx];
        var keepEvo = level >= WeaponEvolutionCatalog.MinEvolutionLevel ? current.Evolution : WeaponEvolutionId.None;
        ws.ReplaceSlot(idx, current.Data, level, inheritLevel: false, preserveEvolution: keepEvo);
        SetStatus($"{ws.Weapons[idx].DisplayName} ajustada para Nv {level}");
    }

    void AdjustWeaponLevelInSandbox(WeaponData data, int delta)
    {
        var ws = CurrentWeapons();
        if (ws == null || data == null) return;
        var owned = ws.Find(data);
        if (owned == null)
        {
            SetStatus($"Equipe {data.WeaponName} primeiro para ajustar o nível");
            return;
        }
        if (!ws.SandboxAdjustWeaponLevel(data, delta, out int nextLv))
        {
            SetStatus($"{owned.DisplayName} já está no Nv {nextLv}");
            return;
        }
        var updated = ws.Find(data);
        SetStatus($"{updated?.DisplayName ?? data.WeaponName} → Nv {nextLv}");
    }

    void AdjustSelectedLevelInSandbox(int delta)
    {
        var ws = CurrentWeapons();
        if (ws == null || ws.Weapons.Count == 0) return;
        int idx = Mathf.Clamp(ws.Selected, 0, ws.Weapons.Count - 1);
        AdjustWeaponLevelInSandbox(ws.Weapons[idx].Data, delta);
    }

    void EvolveSelectedInSandbox()
    {
        var ws = CurrentWeapons();
        if (ws == null || !ws.SandboxEvolveSelected(out var spec))
        {
            SetStatus("Arma na mão não possui evolução cadastrada");
            return;
        }
        SetStatus($"Evoluída: {spec.BaseWeaponDisplayName} → {spec.EvolvedName}");
    }

    void EvolveWeaponInSandbox(WeaponData data)
    {
        var ws = CurrentWeapons();
        if (ws == null || !ws.SandboxEvolveWeapon(data, out var spec))
        {
            SetStatus($"{data?.WeaponName ?? "Arma"} não possui evolução cadastrada");
            return;
        }
        SetStatus($"Evoluída (1 clique): {spec.BaseWeaponDisplayName} → {spec.EvolvedName}");
    }

    void SpawnEnemy(EnemySandboxRules.EnemyOption opt)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;
        var data = EnemySandboxRules.BuildEnemyData(opt.Kind, goldenMode);
        if (data == null) return;

        var (hpScale, dmgScale) = EnemySandboxRules.StageScaling(stageScale);
        int count = Mathf.Max(1, spawnMultiplier);
        int spawned = 0;
        for (int i = 0; i < count; i++)
        {
            if (spawner.Active.Count >= spawner.MaxAlive) break;
            Vector2 pos = FindSafeSpawnPosition();
            spawner.Spawn(data, pos, hpScale, isExtra: false, damageMultiplier: dmgScale);
            spawned++;
        }
        SetStatus($"Invocado: {spawned}× {data.EnemyName} (F{stageScale})");
    }

    void SpawnBoss(EnemySandboxRules.BossOption opt)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        // Substitui boss anterior se já houver um em campo para manter barra/controles limpos.
        var existingBoss = FindActiveBoss();
        if (existingBoss != null) existingBoss.Kill();

        var data = EnemySandboxRules.BuildBossData(opt.Boss, out StageSpec stageSpec);
        if (data == null) return;

        Arena.Instance?.ApplyActTheme(stageSpec.Act);
        HordeDirector.Instance?.SetSandboxStageScale(stageSpec.Stage);

        Vector2 pos = FindBossSpawnPosition();
        spawner.Spawn(data, pos, 1f, isExtra: false, damageMultiplier: stageSpec.DamageScale);
        AchievementEngine.OnBossSpawned(opt.Boss);
        spawner.AnnounceBoss(opt.Boss);
        RefreshBossInfo();
        RefreshAchievementsInfo();
        SetStatus($"Boss: {data.EnemyName} ({data.MaxHp:0} HP | cap {data.BossDpsCap:0})");
    }

    void ForceBossLock()
    {
        var boss = FindActiveBoss();
        if (boss?.Brain is not BossBrain brain)
        {
            SetStatus("Nenhum boss ativo para travar");
            return;
        }
        bool ok = brain.DebugForceNextLock();
        RefreshBossInfo();
        SetStatus(ok ? $"Trava de Fase disparada em {boss.Data.EnemyName}!" : "Boss já em trava ou sem travas restantes");
    }

    void ForceBossFury()
    {
        var boss = FindActiveBoss();
        if (boss?.Brain is not BossBrain brain)
        {
            SetStatus("Nenhum boss ativo para Fúria");
            return;
        }
        brain.DebugForceFury();
        RefreshBossInfo();
        SetStatus($"Fúria ativada em {boss.Data.EnemyName} (<40% HP)!");
    }

    void ClearArena()
    {
        GameManager.Instance?.AbortBossFreeze();
        HordeDirector.Instance?.ClearPendingDoors();
        int removed = 0;
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            int guard = 0;
            while (spawner.Active.Count > 0 && guard++ < 16)
            {
                var copy = new List<Enemy>(spawner.Active);
                for (int i = 0; i < copy.Count; i++)
                {
                    if (!IsInstanceValid(copy[i]) || copy[i].IsDead) continue;
                    copy[i].Kill();
                    removed++;
                }
            }
        }

        var root = GetTree()?.CurrentScene;
        if (root != null)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is EnemyProjectile || child is ChampagnePuddle || child is Telegraph)
                    child.QueueFree();
            }
        }

        AudioManager.Instance?.StopCombatLoops();
        AudioManager.Instance?.PlayMainMusic();
        AchievementEngine.ResetBossFightTracking();
        RefreshBossInfo();
        RefreshAchievementsInfo();
        SetStatus($"Arena limpa ({removed} inimigo(s) removidos)");
    }

    Enemy FindActiveBoss()
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return null;
        foreach (var e in spawner.Active)
            if (IsInstanceValid(e) && !e.IsDead && e.Data != null && e.Data.IsBoss) return e;
        return null;
    }

    Vector2 FindBossSpawnPosition()
    {
        var root = GetTree()?.CurrentScene;
        var marker = root?.GetNodeOrNull<Node2D>("BossSpawn");
        if (marker != null) return marker.GlobalPosition;
        if (Arena.Instance != null)
            return new Vector2(Arena.Instance.Bounds.GetCenter().X, Arena.Instance.Bounds.Position.Y + 3.2f * Units.Px);
        return (PlayerController.Instance?.GlobalPosition ?? Vector2.Zero) + new Vector2(0f, -5f * Units.Px);
    }

    Vector2 FindSafeSpawnPosition()
    {
        Vector2 origin = PlayerController.Instance != null && IsInstanceValid(PlayerController.Instance)
            ? PlayerController.Instance.GlobalPosition
            : Vector2.Zero;
        var arena = Arena.Instance;
        float dist = 4.5f * Units.Px;

        for (int attempt = 0; attempt < 16; attempt++)
        {
            float angle = GD.Randf() * Mathf.Tau;
            Vector2 candidate = origin + Vector2.FromAngle(angle) * dist;
            if (arena != null)
            {
                Rect2 inner = arena.Bounds.Grow(-1.4f * Units.Px);
                candidate = candidate.Clamp(inner.Position, inner.End);
                if (arena.IsSolid(candidate)) continue;
            }
            if ((candidate - origin).LengthSquared() >= (2.2f * Units.Px) * (2.2f * Units.Px))
                return candidate;
        }
        return arena != null ? arena.Bounds.GetCenter() : origin + new Vector2(dist, 0f);
    }

    void RefreshStateLabels()
    {
        goldenButton.Text = goldenMode ? "DOURADO: ON ★ [G]" : "DOURADO: OFF [G]";
        CasinoUiTheme.StyleButton(goldenButton, goldenMode ? UiTone.Gold : UiTone.Slate, fontSize: 12, minHeight: 34f, padH: 8, padV: 5);

        godModeButton.Text = godMode ? "GOD: ON [I]" : "GOD: OFF [I]";
        CasinoUiTheme.StyleButton(godModeButton, godMode ? UiTone.Cyan : UiTone.Slate, fontSize: 12, minHeight: 34f, padH: 8, padV: 5);

        var gm = GameManager.Instance;
        bool enemiesPaused = gm?.IsSandboxEnemiesPaused == true;
        bool weaponsPaused = gm?.IsSandboxWeaponsPaused == true;
        bool allPaused = enemiesPaused && weaponsPaused;
        bool anyPaused = enemiesPaused || weaponsPaused;

        pauseAllButton.Text = allPaused ? "RETOMAR TUDO [P]" : "PAUSAR TUDO [P]";
        CasinoUiTheme.StyleButton(pauseAllButton, allPaused ? UiTone.Gold : UiTone.Slate, fontSize: 12, minHeight: 34f, padH: 8, padV: 5);

        pauseEnemiesButton.Text = enemiesPaused ? "INIMIGOS: PAUSA" : "INIMIGOS: ATIVOS";
        CasinoUiTheme.StyleButton(pauseEnemiesButton, enemiesPaused ? UiTone.Crimson : UiTone.Slate, fontSize: 11, minHeight: 32f, padH: 8, padV: 5);

        pauseWeaponsButton.Text = weaponsPaused ? "ARMAS: PAUSA" : "ARMAS: ATIVAS";
        CasinoUiTheme.StyleButton(pauseWeaponsButton, weaponsPaused ? UiTone.Crimson : UiTone.Slate, fontSize: 11, minHeight: 32f, padH: 8, padV: 5);

        if (collapsedPill != null)
            collapsedPill.Text = anyPaused ? "SANDBOX [PAUSA] [F1]" : "SANDBOX [F1]";

        var (hpScale, dmgScale) = EnemySandboxRules.StageScaling(stageScale);
        stageLabel.Text = $"F{stageScale} (HP {hpScale:0.00}x · Dano {dmgScale:0.00}x)";

        RefreshStreak();
        RefreshAchievementsInfo();
    }

    void RefreshAchievementsInfo()
    {
        if (achievementsSummaryLabel == null) return;
        var gm = GameManager.Instance;
        string charId = gm?.SelectedCharacterId ?? "dicehead";
        string bossState = AchievementEngine.ActiveBossKind == BossKind.None
            ? "Nenhum"
            : $"{AchievementEngine.ActiveBossKind} ({(AchievementEngine.TookDamageDuringBossFight ? "sofreu dano" : "intocável")})";
        int cp8Unlocked = CodexProgress.AchievementUnlockedCount("8");
        int totalUnlocked = CodexProgress.AchievementUnlockedCount();
        int drinksTotal = CodexProgress.GetGlobalCounter("drinks_bought_total");
        int shopTotal = CodexProgress.GetGlobalCounter("shop_dollars_spent_total");
        int killsTotal = CodexProgress.GetGlobalCounter("enemies_killed_total");

        achievementsSummaryLabel.Text =
            $"Personagem: {charId}\n" +
            $"Sessão (Sandbox): {AchievementEngine.RunDrinksUsed} bebidas · {AchievementEngine.RunRecycleCount} reciclagens\n" +
            $"Boss ativo: {bossState}\n" +
            $"Save real CP8: {cp8Unlocked}/{AchievementCatalog.Checkpoint8Count} (Total {totalUnlocked}/{AchievementCatalog.TotalCount})\n" +
            $"Vouchers no save: {MetaProgress.GeneralVouchers} Geral · {MetaProgress.CharacterPassiveVouchers} Passiva\n" +
            $"Missões #125: Bar {drinksTotal}/50 · Loja ${shopTotal}/3000 · Abates {killsTotal}/3000";
    }

    void SetStreak(int streak)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.SetStreak(streak);
        RefreshStreak();
        SetStatus($"Streak definido como {gm.StreakCount} (×{gm.StreakMultiplier:0.00}) — Sandbox não grava");
    }

    void RefreshStreak()
    {
        var gm = GameManager.Instance;
        if (gm == null || streakLabel == null) return;
        streakLabel.Text = $"{gm.StreakCount}  ·  ×{gm.StreakMultiplier:0.00}";

        // Preview de títulos de perfil já concedidos (somente leitura).
        var sb = new System.Text.StringBuilder();
        sb.Append("TÍTULOS: ");
        bool first = true;
        foreach (var t in CodexProgress.GrantedTitles)
        {
            if (!first) sb.Append("  ·  ");
            first = false;
            sb.Append(t);
        }
        if (first) sb.Append("—");
        titlesLabel.Text = sb.ToString();
    }

    void RefreshBossInfo()
    {
        if (finishStageButton != null)
            finishStageButton.Visible = HordeDirector.Instance?.IsSandboxStageRunning == true;

        var boss = FindActiveBoss();
        if (boss == null)
        {
            bossInfoLabel.Text = "Nenhum boss ativo";
            bossInfoLabel.AddThemeColorOverride("font_color", new Color(0.68f, 0.68f, 0.76f));
            forceLockButton.Disabled = true;
            forceFuryButton.Disabled = true;
            return;
        }

        var brain = boss.Brain as BossBrain;
        float pct = boss.MaxHp > 0f ? boss.Hp / boss.MaxHp * 100f : 0f;
        string tags = "";
        if (brain != null && brain.Invulnerable) tags += " [TRAVA]";
        if (brain != null && brain.Fury) tags += " [FÚRIA]";
        if (brain != null && brain.HasPendingLock) tags += $" (próx: {brain.NextLockFraction * 100f:0}%)";

        bossInfoLabel.Text = $"{boss.Data.EnemyName}: {boss.Hp:0}/{boss.MaxHp:0} ({pct:0}%){tags}";
        bossInfoLabel.AddThemeColorOverride("font_color", brain != null && brain.Invulnerable ? GameFeel.Gold : new Color(1f, 0.55f, 0.45f));
        forceLockButton.Disabled = brain == null || !brain.HasPendingLock || brain.Invulnerable;
        forceFuryButton.Disabled = brain == null || brain.Fury;
    }

    void SetStatus(string msg) => statusLabel.Text = msg;
}
