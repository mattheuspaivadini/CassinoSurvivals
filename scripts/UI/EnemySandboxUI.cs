using System.Collections.Generic;
using Godot;
using static SandboxWidgets;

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
    Button goldenButton, godModeButton, pauseAllButton, pauseEnemiesButton, pauseWeaponsButton;
    Label statusLabel, stageLabel;

    static readonly System.Func<SandboxTab>[] TabFactories =
    {
        () => new SandboxEnemiesTab(),
        () => new SandboxWeaponsTab(),
        () => new SandboxPlayerTab(),
        () => new SandboxPassivesTab(),
        () => new SandboxStatsTab(),
        () => new SandboxRoomsTab(),
        () => new SandboxAchievementsTab(),
        () => new SandboxAudioTab(),
        () => new SandboxDevTab(),
    };

    readonly List<SandboxTab> tabs = new List<SandboxTab>();
    readonly List<Button> tabButtons = new List<Button>();
    int activeTab;

    public IReadOnlyList<SandboxTab> Tabs => tabs;
    public int StageScale => stageScale;
    public bool GoldenMode => goldenMode;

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
        SandboxHitboxOverlay.Sync(GetTree()?.CurrentScene);
    }

    public override void _ExitTree()
    {
        if (activeInstance == this) activeInstance = null;
    }

    public override void _Process(double delta)
    {
        refreshTimer -= (float)delta;
        if (refreshTimer > 0f) return;
        refreshTimer = 0.15f;
        if (panel.Visible) tabs[activeTab].Tick();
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
            default:
                if (tabs.Exists(tab => tab.HandleKey(key.Keycode))) GetViewport().SetInputAsHandled();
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
        foreach (var createTab in TabFactories) AddTab(col, tabRow, createTab());
        ShowPage(0);
    }

    public void GiveChips(int amount)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.AddChips(amount);
        SetStatus($"Fichas: {gm.Chips}");
    }

    void AddTab(VBoxContainer parent, GridContainer tabRow, SandboxTab tab)
    {
        int index = tabs.Count;
        var page = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", 8);
        parent.AddChild(page);
        tab.Attach(this, page);
        tabs.Add(tab);

        var button = MakeButton(tab.Title, () => ShowPage(index), UiTone.Tab, 12);
        tabRow.AddChild(button);
        tabButtons.Add(button);
    }

    void ShowPage(int index)
    {
        activeTab = index;
        for (int i = 0; i < tabs.Count; i++)
        {
            bool active = i == index;
            tabs[i].Page.Visible = active;
            CasinoUiTheme.StyleButton(tabButtons[i], active ? UiTone.TabActive : UiTone.Tab, fontSize: 12, minHeight: 32f, padH: 8, padV: 4);
        }
        tabs[index].Refresh();
        tabs[index].Tick();
    }

    public void FinishStageNow()
    {
        foreach (var tab in tabs)
            if (tab is SandboxEnemiesTab enemies) enemies.FinishStageNow();
    }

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
    }

    public void SetStatus(string msg) => statusLabel.Text = msg;
}
