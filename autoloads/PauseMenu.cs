using Godot;

/// <summary>
/// Menu de pausa no ESC (autoload, vale em qualquer cena): volumes Geral/Música/Efeitos, continuar,
/// guia de controles, Pular Tutorial (quando na Fase 0) e reiniciar.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    Control root;
    Control mainRow;
    Control guidePanel;
    BuildSummaryPanel buildSummary;
    bool open;
    Label hardcoreTag;
    Label mainMenuHint;
    Button skipTutorialButton;
    CheckButton shakeToggle;
    Button codexButton;
    NotificationBadge codexBadge;

    public override void _Ready()
    {
        Layer = 30;
        ProcessMode = ProcessModeEnum.Always;
        DisplaySettings.Apply();
        Build();
        root.Visible = false;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        if (CodexUI.IsOpen) return; // deixa o Almanaque consumir o ESC primeiro
        var gm = GameManager.Instance;
        if (open)
        {
            if (guidePanel != null && guidePanel.Visible) HideGuide();
            else Close();
        }
        else if (gm.State == GameState.Playing) Open();
        else return; // pausado por outra tela (caça-níquel) ou fim de jogo
        GetViewport().SetInputAsHandled();
    }

    void Open()
    {
        open = true;
        var gm = GameManager.Instance;
        hardcoreTag.Visible = gm?.IsHardcoreMode == true;
        if (skipTutorialButton != null)
            skipTutorialButton.Visible = gm?.TutorialActive == true;
        shakeToggle?.SetPressedNoSignal(GameFeel.ShakeEnabled);
        if (mainMenuHint != null)
        {
            string hint = MainMenuCheckpointHint(gm?.CampaignActive == true, gm?.InLounge == true, gm?.EnemySandboxActive == true);
            mainMenuHint.Text = hint;
            mainMenuHint.Visible = !string.IsNullOrEmpty(hint);
        }
        bool showBuild = PlayerController.Instance != null && IsInstanceValid(PlayerController.Instance);
        if (buildSummary != null)
        {
            buildSummary.Visible = showBuild;
            if (showBuild) buildSummary.Refresh();
        }
        if (mainRow != null) mainRow.Visible = true;
        if (guidePanel != null) guidePanel.Visible = false;
        RefreshCodexButton();
        root.Visible = true;
        gm.SetPaused(true);
    }

    void RefreshCodexButton()
    {
        if (codexBadge != null) codexBadge.SetCount(CodexProgress.UnreadCount);
    }

    void ShowGuide()
    {
        if (mainRow != null) mainRow.Visible = false;
        if (guidePanel != null) guidePanel.Visible = true;
    }

    void HideGuide()
    {
        if (guidePanel != null) guidePanel.Visible = false;
        if (mainRow != null) mainRow.Visible = true;
    }

    /// <summary>Texto de apoio sob MENU PRINCIPAL coerente com a regra de checkpoint (#55).</summary>
    public static string MainMenuCheckpointHint(bool campaignActive, bool inLounge, bool sandboxActive)
    {
        if (sandboxActive || !campaignActive) return string.Empty;
        return inLounge
            ? "Progresso da Sala de Descanso salvo; use CONTINUAR ao voltar."
            : "Descarta a fase atual; CONTINUAR retoma do início da fase.";
    }

    void Close()
    {
        open = false;
        if (guidePanel != null) guidePanel.Visible = false;
        if (mainRow != null) mainRow.Visible = true;
        root.Visible = false;
        GameManager.Instance.SetPaused(false);
    }

    void Build()
    {
        root = new ColorRect { Color = new Color(0.03f, 0.01f, 0.06f, 0.88f), MouseFilter = Control.MouseFilterEnum.Stop };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.SetAnchorsPreset(Control.LayoutPreset.Center);
        row.OffsetLeft = -660f;
        row.OffsetRight = 660f;
        row.OffsetTop = -385f;
        row.OffsetBottom = 385f;
        row.AddThemeConstantOverride("separation", 26);
        root.AddChild(row);
        mainRow = row;

        var leftPanel = new PanelContainer { CustomMinimumSize = new Vector2(580f, 0f) };
        CasinoUiTheme.StylePanel(leftPanel, CasinoUiTheme.Gold, marginH: 28, marginV: 22, bgAlpha: 0.96f);
        row.AddChild(leftPanel);

        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        box.AddThemeConstantOverride("separation", 11);
        leftPanel.AddChild(box);

        box.AddChild(CasinoUiTheme.MakeTitle("PAUSADO", 50, CasinoUiTheme.Gold));

        hardcoreTag = new Label { Text = "★ MODO HARDCORE", HorizontalAlignment = HorizontalAlignment.Center };
        hardcoreTag.AddThemeFontSizeOverride("font_size", 20);
        hardcoreTag.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        hardcoreTag.AddThemeColorOverride("font_color", CasinoUiTheme.Crimson);
        CasinoUiTheme.ApplyOutline(hardcoreTag, 4);
        hardcoreTag.Visible = false;
        box.AddChild(hardcoreTag);

        AddVolumeRow(box, "Geral", "Master");
        AddVolumeRow(box, "Música", AudioManager.MusicBus);
        AddVolumeRow(box, "Efeitos", AudioManager.SfxBus);
        shakeToggle = AddShakeToggle(box);
        AddFullscreenToggle(box);

        box.AddChild(MakeButton("CONTINUAR  (ESC)", Close, UiTone.Gold, fontSize: 24));
        skipTutorialButton = MakeButton("PULAR TUTORIAL", () =>
        {
            open = false;
            root.Visible = false;
            GameManager.Instance.FinishTutorial(skipped: true);
        }, UiTone.Emerald, fontSize: 22);
        skipTutorialButton.Visible = false;
        box.AddChild(skipTutorialButton);

        var infoRow = new HBoxContainer();
        infoRow.AddThemeConstantOverride("separation", 12);
        var guideBtn = MakeButton("MANUAL", ShowGuide, UiTone.Cyan, fontSize: 21);
        guideBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        codexButton = MakeButton("ALMANAQUE", () => CodexUI.Open(this, pauseWhileOpen: false, onClosed: RefreshCodexButton), UiTone.Purple, fontSize: 21);
        codexButton.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        codexBadge = CasinoUiTheme.AttachNotificationBadge(codexButton);
        infoRow.AddChild(guideBtn);
        infoRow.AddChild(codexButton);
        box.AddChild(infoRow);
        box.AddChild(MakeButton("REINICIAR", () =>
        {
            open = false;
            root.Visible = false;
            GameManager.Instance.Restart();
        }, UiTone.Purple, fontSize: 22));
        box.AddChild(MakeButton("MENU PRINCIPAL", () =>
        {
            open = false;
            root.Visible = false;
            GameManager.Instance.GoToMainMenu();
        }, UiTone.Slate, fontSize: 22));

        mainMenuHint = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Visible = false,
        };
        mainMenuHint.AddThemeFontSizeOverride("font_size", 15);
        mainMenuHint.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        mainMenuHint.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        box.AddChild(mainMenuHint);

        buildSummary = new BuildSummaryPanel { CustomMinimumSize = new Vector2(580f, 0f) };
        row.AddChild(buildSummary);

        var gPanel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -570f, OffsetRight = 570f, OffsetTop = -385f, OffsetBottom = 385f,
            Visible = false,
        };
        CasinoUiTheme.StylePanel(gPanel, CasinoUiTheme.Cyan, marginH: 28, marginV: 22, bgAlpha: 0.97f);
        gPanel.AddChild(ControlsGuideUI.Build(HideGuide, "VOLTAR À PAUSA  (ESC)", showResetTutorial: true));
        root.AddChild(gPanel);
        guidePanel = gPanel;
    }

    /// <summary>Liga/desliga a tremida de tela (salvo em user://settings.cfg). Também usado no Menu Principal.</summary>
    public static CheckButton AddShakeToggle(Container parent)
    {
        var toggle = new CheckButton { Text = "Tremer a tela", ButtonPressed = GameFeel.ShakeEnabled, FocusMode = Control.FocusModeEnum.None };
        toggle.AddThemeFontSizeOverride("font_size", 26);
        toggle.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        toggle.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        toggle.AddThemeColorOverride("font_hover_color", Colors.White);
        toggle.Toggled += on => GameFeel.ShakeEnabled = on;
        parent.AddChild(toggle);

        var hint = new Label { Text = "Impactos, explosões, 777 e jackpots.", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        hint.AddThemeFontSizeOverride("font_size", 15);
        hint.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        parent.AddChild(hint);
        return toggle;
    }

    public static void AddFullscreenToggle(Container parent)
    {
        var toggle = new CheckButton { Text = "Tela cheia", ButtonPressed = DisplaySettings.Fullscreen, FocusMode = Control.FocusModeEnum.None };
        toggle.AddThemeFontSizeOverride("font_size", 26);
        toggle.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        toggle.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        toggle.AddThemeColorOverride("font_hover_color", Colors.White);
        toggle.Toggled += on => DisplaySettings.Fullscreen = on;
        parent.AddChild(toggle);
    }

    /// <summary>Linha de volume (rótulo, slider 0–100% e valor). Também usada nas Configurações do Menu Principal.</summary>
    public static void AddVolumeRow(Container parent, string label, string bus)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        parent.AddChild(row);

        var name = new Label { Text = label, CustomMinimumSize = new Vector2(140f, 0f) };
        name.AddThemeFontSizeOverride("font_size", 26);
        name.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        name.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        CasinoUiTheme.ApplyOutline(name, 3, shadow: false);
        row.AddChild(name);

        var slider = new HSlider
        {
            MinValue = 0, MaxValue = 100, Step = 5,
            Value = Mathf.Round(AudioManager.GetVolume(bus) * 100f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(0f, 32f),
            FocusMode = Control.FocusModeEnum.None,
        };
        row.AddChild(slider);

        var value = new Label { Text = $"{slider.Value}%", CustomMinimumSize = new Vector2(86f, 0f), HorizontalAlignment = HorizontalAlignment.Right };
        value.AddThemeFontSizeOverride("font_size", 26);
        value.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        value.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(value, 3, shadow: false);
        row.AddChild(value);

        slider.ValueChanged += v =>
        {
            AudioManager.SetVolume(bus, (float)v / 100f);
            value.Text = $"{v}%";
        };
    }

    static Button MakeButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate, int fontSize = 22)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0f, 50f), FocusMode = Control.FocusModeEnum.None };
        CasinoUiTheme.StyleButton(b, tone, fontSize: fontSize, minHeight: 50f);
        b.Pressed += onPressed;
        return b;
    }
}
