using System.Collections.Generic;
using Godot;

/// <summary>
/// Menu Principal (issue #24 / #60): JOGAR, CONTINUAR, COMO JOGAR, TUTORIAL (FASE 0),
/// LOJA, SANDBOX, MODO HARDCORE, CONFIGURAÇÕES e SAIR com estética Cassino Neon 3D.
/// </summary>
public partial class MainMenu : Control
{
    [Export] public Texture2D Background { get; set; }

    Control mainPage, howToPlayPage, shopPage, settingsPage, hardcoreModal;
    ShopPanel shop;
    Label dollars;
    readonly List<PauseMenu.VolumeControlBinding> volumeControls = new List<PauseMenu.VolumeControlBinding>();
    CheckButton shakeToggle;
    CheckButton fullscreenToggle;
    CheckButton developerToggle;
    Button continueButton;
    Button playButton;
    Button sandboxButton;
    Button codexButton;
    NotificationBadge codexBadge;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GameManager.Instance?.SetPaused(true); // ESC aqui não abre a pausa e o tempo da partida não conta
        AudioManager.Instance?.PlayLoungeMusic();
        SetAnchorsPreset(LayoutPreset.FullRect);

        AddChild(new ColorRect { Color = new Color(0.04f, 0.02f, 0.06f), AnchorRight = 1f, AnchorBottom = 1f, MouseFilter = MouseFilterEnum.Ignore });
        if (Background != null)
        {
            AddChild(new TextureRect
            {
                Texture = Background, AnchorRight = 1f, AnchorBottom = 1f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                Modulate = new Color(0.32f, 0.28f, 0.38f), MouseFilter = MouseFilterEnum.Ignore,
            });
        }
        AddChild(new ColorRect { Color = new Color(0.03f, 0.01f, 0.06f, 0.62f), AnchorRight = 1f, AnchorBottom = 1f, MouseFilter = MouseFilterEnum.Ignore });

        mainPage = BuildMainPage();
        howToPlayPage = BuildHowToPlayPage();
        shopPage = BuildShopPage();
        settingsPage = BuildSettingsPage();
        hardcoreModal = BuildHardcoreModal();
        DeveloperSettings.Changed += OnDeveloperModeChanged;
        ShowPage(mainPage);
    }

    public override void _ExitTree()
    {
        DeveloperSettings.Changed -= OnDeveloperModeChanged;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        if (CodexUI.IsOpen) return; // deixa o Almanaque consumir o ESC primeiro
        if (hardcoreModal != null && hardcoreModal.Visible)
        {
            hardcoreModal.Visible = false;
            SetCodexBadgeVisible(true);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mainPage.IsVisibleInTree()) return;
        ShowPage(mainPage);
        GetViewport().SetInputAsHandled();
    }

    Control BuildMainPage()
    {
        var col = Page(-420f, 420f, -470f, 470f, CasinoUiTheme.Gold);
        col.AddThemeConstantOverride("separation", 10);

        var title = CasinoUiTheme.MakeTitle("CASSINO\nSURVIVALS", 68, CasinoUiTheme.Gold, new Color(0.55f, 0.05f, 0.35f), 12);
        col.AddChild(title);

        var balancePill = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        CasinoUiTheme.StyleCard(balancePill, CasinoUiTheme.Emerald, new Color(0.07f, 0.16f, 0.12f, 0.94f), padH: 22, padV: 6, radius: 20);
        dollars = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        dollars.AddThemeFontSizeOverride("font_size", 21);
        dollars.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        dollars.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        CasinoUiTheme.ApplyOutline(dollars, 4);
        balancePill.AddChild(dollars);
        col.AddChild(balancePill);

        col.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });

        // Nível 1 (Herói): ação principal bem maior e de destaque imediato
        continueButton = MakeButton("CONTINUAR", () =>
        {
            if (!GameManager.Instance.ContinueSavedRun()) RefreshContinueButton();
        }, UiTone.Emerald, fontSize: 22, height: 74f);
        continueButton.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(continueButton);

        playButton = MakeButton("▶  JOGAR", () => GameManager.Instance.StartNewRun(showCutscene: true, hardcore: false), UiTone.Gold, fontSize: 32, height: 74f);
        col.AddChild(playButton);

        // Nível 2 (Desafio): Modo Hardcore separado com destaque carmesim
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 4f) });
        col.AddChild(MakeButton("★  MODO HARDCORE", () => { if (hardcoreModal != null) { hardcoreModal.Visible = true; SetCodexBadgeVisible(false); } }, UiTone.Crimson, fontSize: 21, height: 48f));

        // Divisor sutil separando modos de jogo das telas de progressão/consulta
        col.AddChild(MakeSectionDivider());

        // Nível 3 (Progressão e Apoio): botões médios bem organizados
        codexButton = MakeButton("ALMANAQUE", () => CodexUI.Open(this, pauseWhileOpen: false, onClosed: RefreshCodexButton), UiTone.Purple, fontSize: 19, height: 48f);
        codexBadge = CasinoUiTheme.AttachNotificationBadge(codexButton);
        col.AddChild(MakeButtonRow(
            MakeButton("LOJA EXTERNA", () => { shop.Refresh(); ShowPage(shopPage); }, UiTone.Purple, fontSize: 19, height: 48f),
            codexButton));
        col.AddChild(MakeButtonRow(
            MakeButton("TUTORIAL (FASE 0)", () => GameManager.Instance.StartTutorial(returnToMenuOnFinish: true), UiTone.Emerald, fontSize: 18, height: 44f),
            MakeButton("MANUAL", () => ShowPage(howToPlayPage), UiTone.Cyan, fontSize: 18, height: 44f)));

        // Nível 4 (Utilitários): rodapé compacto de baixa ênfase visual
        col.AddChild(MakeSectionDivider());
        var utilRow = new HBoxContainer();
        utilRow.AddThemeConstantOverride("separation", 10);
        sandboxButton = MakeButton("Sandbox", () =>
        {
            if (!DeveloperSettings.Enabled) return;
            GameManager.Instance?.StartEnemySandbox();
        }, UiTone.Slate, fontSize: 15, height: 38f);
        sandboxButton.Name = "SandboxButton";
        sandboxButton.Visible = ShouldShowSandboxButton(DeveloperSettings.Enabled);
        var cfgBtn = MakeButton("Opções", () => ShowPage(settingsPage), UiTone.Slate, fontSize: 15, height: 38f);
        var quitBtn = MakeButton("Sair", () => GetTree().Quit(), UiTone.Slate, fontSize: 15, height: 38f);
        sandboxButton.SizeFlagsHorizontal = cfgBtn.SizeFlagsHorizontal = quitBtn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        utilRow.AddChild(sandboxButton);
        utilRow.AddChild(cfgBtn);
        utilRow.AddChild(quitBtn);
        col.AddChild(utilRow);
        return col;
    }

    static Control MakeSectionDivider()
    {
        var box = new Control { CustomMinimumSize = new Vector2(0f, 8f) };
        var line = new ColorRect
        {
            Color = new Color(1f, 0.84f, 0.20f, 0.24f),
            AnchorLeft = 0.08f, AnchorRight = 0.92f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetTop = -1f, OffsetBottom = 1f,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        box.AddChild(line);
        return box;
    }

    static HBoxContainer MakeButtonRow(Button left, Button right)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(left);
        row.AddChild(right);
        return row;
    }

    Control BuildHowToPlayPage()
    {
        var col = Page(-570f, 570f, -385f, 385f, CasinoUiTheme.Cyan);
        col.AddChild(ControlsGuideUI.Build(
            () => ShowPage(mainPage),
            "VOLTAR  (ESC)",
            showResetTutorial: false,
            onPlayTutorial: () => GameManager.Instance.StartTutorial(returnToMenuOnFinish: true)));
        return col;
    }

    Control BuildHardcoreModal()
    {
        var backdrop = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.80f),
            MouseFilter = MouseFilterEnum.Stop,
            Visible = false,
        };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        var panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -460f, OffsetRight = 460f, OffsetTop = -315f, OffsetBottom = 315f,
        };
        CasinoUiTheme.StylePanel(panel, CasinoUiTheme.Crimson, marginH: 34, marginV: 26, bgAlpha: 0.98f);
        backdrop.AddChild(panel);

        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 14);
        panel.AddChild(col);

        col.AddChild(CasinoUiTheme.MakeTitle("★ MODO HARDCORE ★", 42, CasinoUiTheme.Crimson, new Color(0.28f, 0.02f, 0.06f), 8));

        var subtitle = new Label
        {
            Text = "Desafio raiz: vença o Cassino sem nenhuma ajuda da Loja Externa!",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        subtitle.AddThemeFontSizeOverride("font_size", 18);
        subtitle.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        subtitle.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(subtitle, 3, shadow: false);
        col.AddChild(subtitle);

        var rulesGrid = new GridContainer { Columns = 2 };
        rulesGrid.AddThemeConstantOverride("h_separation", 12);
        rulesGrid.AddThemeConstantOverride("v_separation", 12);
        col.AddChild(rulesGrid);

        rulesGrid.AddChild(MakeHardcoreRuleCard("res://assets/molduras/loja_externa/arsenal_1.png",
            "STATUS 100% BASE", "Vigor, Arsenal e Barman da Loja Externa ficam desativados.", CasinoUiTheme.Crimson));
        rulesGrid.AddChild(MakeHardcoreRuleCard("res://assets/molduras/loja_externa/sorte_1.png",
            "SORTE NO NÍVEL 0", "Tabelas de Sorte travadas no padrão base nos caça-níqueis.", CasinoUiTheme.Gold));
        rulesGrid.AddChild(MakeHardcoreRuleCard("res://assets/molduras/loja_externa/imortalidade_1.png",
            "SEM IMORTALIDADE", "Zerou o HP, acabou a run — sem chance de reviver.", CasinoUiTheme.Magenta));
        rulesGrid.AddChild(MakeHardcoreRuleCard("res://assets/molduras/armas/pistola.png",
            "DIRETO À FASE 1", "Pula a Fase 0 (Tutorial) e entra imediatamente na horda.", CasinoUiTheme.Cyan));

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 24);
        col.AddChild(row);

        var backBtn = MakeButton("VOLTAR", () => { if (hardcoreModal != null) { hardcoreModal.Visible = false; SetCodexBadgeVisible(true); } }, UiTone.Slate, fontSize: 22, height: 56f);
        backBtn.CustomMinimumSize = new Vector2(240f, 56f);
        row.AddChild(backBtn);

        var confirmBtn = MakeButton("ENFRENTAR!", () => GameManager.Instance.StartNewRun(showCutscene: true, hardcore: true), UiTone.Crimson, fontSize: 24, height: 56f);
        confirmBtn.CustomMinimumSize = new Vector2(260f, 56f);
        row.AddChild(confirmBtn);

        return backdrop;
    }

    static PanelContainer MakeHardcoreRuleCard(string iconPath, string title, string desc, Color accent)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        CasinoUiTheme.StyleCard(card, new Color(accent.R, accent.G, accent.B, 0.78f), CasinoUiTheme.CardBgDark, padH: 12, padV: 10, radius: 11);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        card.AddChild(row);

        var iconFrame = new PanelContainer { CustomMinimumSize = new Vector2(52f, 52f), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        CasinoUiTheme.StyleCard(iconFrame, accent, new Color(0.14f, 0.04f, 0.12f, 0.95f), padH: 4, padV: 4, radius: 8);
        iconFrame.AddChild(new TextureRect
        {
            Texture = CasinoUiTheme.LoadTexture(iconPath),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Modulate = new Color(1f, 0.82f, 0.84f),
        });
        row.AddChild(iconFrame);

        var textCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        textCol.AddThemeConstantOverride("separation", 3);
        row.AddChild(textCol);

        var tLbl = new Label { Text = title };
        tLbl.AddThemeFontSizeOverride("font_size", 15);
        tLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        tLbl.AddThemeColorOverride("font_color", accent);
        CasinoUiTheme.ApplyOutline(tLbl, 3, shadow: false);
        textCol.AddChild(tLbl);

        var dLbl = new Label { Text = desc, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        dLbl.AddThemeFontSizeOverride("font_size", 13);
        dLbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        textCol.AddChild(dLbl);

        return card;
    }

    Control BuildShopPage()
    {
        var col = Page(-650f, 650f, -370f, 370f, CasinoUiTheme.Gold);
        col.AddChild(CasinoUiTheme.MakeTitle("LOJA EXTERNA", 50, CasinoUiTheme.Gold));
        var hint = new Label { Text = "Upgrades permanentes: valem em todas as runs (exceto Modo Hardcore).", HorizontalAlignment = HorizontalAlignment.Center };
        hint.AddThemeFontSizeOverride("font_size", 20);
        hint.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        hint.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        CasinoUiTheme.ApplyOutline(hint, 3);
        col.AddChild(hint);
        shop = new ShopPanel { Title = "" };
        col.AddChild(shop);
        var backBtn = MakeButton("VOLTAR  (ESC)", () => ShowPage(mainPage), UiTone.Gold, fontSize: 24, height: 54f);
        backBtn.CustomMinimumSize = new Vector2(300f, 54f);
        backBtn.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        col.AddChild(backBtn);
        return col;
    }

    Control BuildSettingsPage()
    {
        var col = Page(-420f, 420f, -365f, 365f, CasinoUiTheme.PurpleAccent);
        col.AddChild(CasinoUiTheme.MakeTitle("CONFIGURAÇÕES", 46, CasinoUiTheme.Gold));
        volumeControls.Clear();
        volumeControls.Add(PauseMenu.AddVolumeRow(col, "Geral", "Master"));
        volumeControls.Add(PauseMenu.AddVolumeRow(col, "Música", AudioManager.MusicBus));
        volumeControls.Add(PauseMenu.AddVolumeRow(col, "Efeitos", AudioManager.SfxBus));
        shakeToggle = PauseMenu.AddShakeToggle(col);
        fullscreenToggle = PauseMenu.AddFullscreenToggle(col);
        developerToggle = PauseMenu.AddDeveloperModeToggle(col);
        col.AddChild(MakeButton("VOLTAR  (ESC)", () => ShowPage(mainPage), UiTone.Gold, fontSize: 24, height: 54f));
        return col;
    }

    void SyncSettingsControls()
    {
        foreach (var vol in volumeControls) vol.Sync();
        shakeToggle?.SetPressedNoSignal(GameFeel.ShakeEnabled);
        fullscreenToggle?.SetPressedNoSignal(DisplaySettings.Fullscreen);
        developerToggle?.SetPressedNoSignal(DeveloperSettings.Enabled);
    }

    void OnDeveloperModeChanged(bool enabled)
    {
        RefreshSandboxButton();
        if (developerToggle != null && IsInstanceValid(developerToggle))
            developerToggle.SetPressedNoSignal(enabled);
    }

    void RefreshSandboxButton()
    {
        if (sandboxButton != null && IsInstanceValid(sandboxButton))
            sandboxButton.Visible = ShouldShowSandboxButton(DeveloperSettings.Enabled);
    }

    /// <summary>Regra pura de visibilidade do botão Sandbox no Menu Principal (liberado apenas no Modo Desenvolvedor).</summary>
    public static bool ShouldShowSandboxButton(bool developerModeEnabled) => developerModeEnabled;

    /// <summary>Página centralizada sobre um painel escuro com borda neon e sombra suave.</summary>
    VBoxContainer Page(float left, float right, float top, float bottom, Color borderColor)
    {
        var panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = left, OffsetRight = right, OffsetTop = top, OffsetBottom = bottom,
        };
        CasinoUiTheme.StylePanel(panel, borderColor, marginH: 34, marginV: 24, bgAlpha: 0.94f);
        AddChild(panel);
        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 12);
        panel.AddChild(col);
        return col;
    }

    static Button MakeButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate, int fontSize = 24, float height = 52f)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0f, height), FocusMode = FocusModeEnum.None };
        CasinoUiTheme.StyleButton(b, tone, fontSize: fontSize, minHeight: height);
        b.Pressed += onPressed;
        return b;
    }

    void ShowPage(Control page)
    {
        if (hardcoreModal != null) hardcoreModal.Visible = false;
        dollars.Text = $"SALDO: ${MetaProgress.Dollars}";
        mainPage.GetParent<Control>().Visible = page == mainPage;
        howToPlayPage.GetParent<Control>().Visible = page == howToPlayPage;
        shopPage.GetParent<Control>().Visible = page == shopPage;
        settingsPage.GetParent<Control>().Visible = page == settingsPage;
        if (page == settingsPage) SyncSettingsControls();
        if (page == mainPage)
        {
            RefreshContinueButton();
            RefreshCodexButton();
            RefreshSandboxButton();
        }
    }

    void RefreshCodexButton()
    {
        if (codexBadge != null) codexBadge.SetCount(CodexProgress.UnreadCount);
        if (dollars != null) dollars.Text = $"SALDO: ${MetaProgress.Dollars}";
    }

    /// <summary>
    /// Esconde/restaura o badge do ALMANAQUE enquanto um modal (MODO HARDCORE) cobre o menu principal.
    /// O badge vive dentro de mainPage; ao navegar para outra página via ShowPage, mainPage é desativada
    /// e o badge some com ela. Apenas o modal hardcore mantém mainPage visível por baixo, então o badge
    /// (ZIndex 12) precisa ser escondido explicitamente enquanto o modal está aberto.
    /// </summary>
    void SetCodexBadgeVisible(bool visible)
    {
        if (codexBadge == null || !GodotObject.IsInstanceValid(codexBadge.Root)) return;
        if (visible)
            codexBadge.SetCount(CodexProgress.UnreadCount); // exibe se houver não-lidos
        else
            codexBadge.Root.Visible = false;
    }

    /// <summary>
    /// Mostra CONTINUAR apenas com checkpoint válido, indicando fase/Sala de Descanso e Modo Hardcore.
    /// </summary>
    void RefreshContinueButton()
    {
        if (continueButton == null) return;
        var save = RunCheckpoint.Load();
        bool hasSave = save != null;
        continueButton.Visible = hasSave;
        if (playButton != null)
        {
            playButton.Text = hasSave ? "NOVA PARTIDA" : "▶  JOGAR";
            CasinoUiTheme.StyleButton(playButton, UiTone.Gold, fontSize: hasSave ? 24 : 32, minHeight: hasSave ? 54f : 74f);
            playButton.CustomMinimumSize = new Vector2(0f, hasSave ? 54f : 74f);
        }
        if (!hasSave) return;

        continueButton.Text = FormatContinueText(save);
    }

    /// <summary>Formata o rótulo em duas linhas para evitar estouro horizontal em textos longos (#55).</summary>
    public static string FormatContinueText(RunCheckpointData save)
    {
        if (save == null) return "CONTINUAR";
        string where = save.InLounge
            ? $"SALA DE DESCANSO · APÓS FASE {save.CurrentStage}"
            : $"FASE {save.CurrentStage}/{CampaignRules.TotalStages}";
        return $"CONTINUAR\n{where}{(save.Hardcore ? " · HARDCORE" : "")}";
    }
}
