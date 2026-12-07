using Godot;

/// <summary>
/// Menu Principal (issue #24): JOGAR (cutscene e Fase 1), LOJA (upgrades permanentes em $),
/// CONFIGURAÇÕES (volumes) e SAIR. Montado em código; o jogo fica pausado enquanto ele está aberto.
/// </summary>
public partial class MainMenu : Control
{
    [Export] public Texture2D Background { get; set; }

    Control mainPage, shopPage, settingsPage, hardcoreModal;
    ShopPanel shop;
    Label dollars;
    CheckButton shakeToggle;
    Button continueButton;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GameManager.Instance?.SetPaused(true); // ESC aqui não abre a pausa e o tempo da partida não conta
        AudioManager.Instance?.PlayMainMusic();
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
        AddChild(new ColorRect { Color = new Color(0.03f, 0.01f, 0.06f, 0.6f), AnchorRight = 1f, AnchorBottom = 1f, MouseFilter = MouseFilterEnum.Ignore });

        mainPage = BuildMainPage();
        shopPage = BuildShopPage();
        settingsPage = BuildSettingsPage();
        hardcoreModal = BuildHardcoreModal();
        ShowPage(mainPage);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        if (hardcoreModal != null && hardcoreModal.Visible)
        {
            hardcoreModal.Visible = false;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mainPage.IsVisibleInTree()) return;
        ShowPage(mainPage);
        GetViewport().SetInputAsHandled();
    }

    Control BuildMainPage()
    {
        var col = Page(-380f, 380f, -450f, 450f);
        col.AddThemeConstantOverride("separation", 10);

        var title = new Label { Text = "CASSINO\nSURVIVALS", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 82);
        title.AddThemeFontOverride("font", new SystemFont { FontWeight = 900 });
        title.AddThemeColorOverride("font_color", new Color(1f, 0.82f, 0.2f));
        title.AddThemeColorOverride("font_outline_color", new Color(0.55f, 0.05f, 0.35f));
        title.AddThemeConstantOverride("outline_size", 14);
        col.AddChild(title);

        dollars = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        dollars.AddThemeFontSizeOverride("font_size", 24);
        dollars.AddThemeColorOverride("font_color", new Color(0.45f, 1f, 0.5f));
        col.AddChild(dollars);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });

        continueButton = MakeButton("CONTINUAR", () =>
        {
            if (!GameManager.Instance.ContinueSavedRun()) RefreshContinueButton();
        }, true);
        continueButton.CustomMinimumSize = new Vector2(0f, 80f);
        continueButton.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        continueButton.AddThemeFontSizeOverride("font_size", 24);
        col.AddChild(continueButton);

        col.AddChild(MakeButton("JOGAR", () => GameManager.Instance.StartNewRun(showCutscene: true, hardcore: false), true));
        col.AddChild(MakeButton("LOJA", () => { shop.Refresh(); ShowPage(shopPage); }));
        col.AddChild(MakeButton("SANDBOX", () => GameManager.Instance.StartEnemySandbox()));
        col.AddChild(MakeButton("MODO HARDCORE", () => { if (hardcoreModal != null) hardcoreModal.Visible = true; }));
        col.AddChild(MakeButton("CONFIGURAÇÕES", () => ShowPage(settingsPage)));
        col.AddChild(MakeButton("SAIR", () => GetTree().Quit()));
        return col;
    }

    static Button MakeCrimsonButton(string text, System.Action onPressed)
    {
        var b = MakeButton(text, onPressed);
        b.AddThemeColorOverride("font_color", new Color(1f, 0.72f, 0.72f));
        b.AddThemeColorOverride("font_hover_color", Colors.White);
        b.AddThemeColorOverride("font_pressed_color", new Color(1f, 0.85f, 0.85f));
        b.AddThemeStyleboxOverride("normal", CrimsonStyle(new Color(0.24f, 0.04f, 0.09f, 0.95f), new Color(0.9f, 0.25f, 0.32f, 0.85f)));
        b.AddThemeStyleboxOverride("hover", CrimsonStyle(new Color(0.36f, 0.06f, 0.13f, 0.98f), new Color(1f, 0.38f, 0.42f, 1f)));
        b.AddThemeStyleboxOverride("pressed", CrimsonStyle(new Color(0.18f, 0.03f, 0.07f, 1f), new Color(1f, 0.45f, 0.45f, 1f)));
        return b;
    }

    static StyleBoxFlat CrimsonStyle(Color bg, Color border) => new StyleBoxFlat
    {
        BgColor = bg,
        BorderColor = border,
        BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
        CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
    };

    Control BuildHardcoreModal()
    {
        var backdrop = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.78f),
            MouseFilter = MouseFilterEnum.Stop,
            Visible = false,
        };
        backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        var panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -420f, OffsetRight = 420f, OffsetTop = -230f, OffsetBottom = 230f,
        };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.09f, 0.02f, 0.09f, 0.96f),
            BorderColor = new Color(0.95f, 0.25f, 0.3f, 0.9f),
            BorderWidthLeft = 3, BorderWidthRight = 3, BorderWidthTop = 3, BorderWidthBottom = 3,
            CornerRadiusTopLeft = 14, CornerRadiusTopRight = 14, CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14,
            ContentMarginLeft = 36, ContentMarginRight = 36, ContentMarginTop = 28, ContentMarginBottom = 28,
        });
        backdrop.AddChild(panel);

        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 18);
        panel.AddChild(col);

        var modalTitle = new Label { Text = "MODO HARDCORE", HorizontalAlignment = HorizontalAlignment.Center };
        modalTitle.AddThemeFontSizeOverride("font_size", 44);
        modalTitle.AddThemeFontOverride("font", new SystemFont { FontWeight = 900 });
        modalTitle.AddThemeColorOverride("font_color", new Color(1f, 0.35f, 0.38f));
        col.AddChild(modalTitle);

        var desc = new Label
        {
            Text = "No Modo Hardcore, todas as passivas e upgrades da Loja Externa ficam desativados:\n\n"
                 + "• Status 100% base (sem Vigor, Arsenal ou Barman)\n"
                 + "• Sorte nos Dados travada no Nível 0\n"
                 + "• Sem Imortalidade (sem chance de reviver)",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        desc.AddThemeFontSizeOverride("font_size", 22);
        desc.AddThemeColorOverride("font_color", new Color(0.92f, 0.88f, 0.94f));
        col.AddChild(desc);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 24);
        col.AddChild(row);

        var backBtn = MakeButton("VOLTAR", () => { if (hardcoreModal != null) hardcoreModal.Visible = false; });
        backBtn.CustomMinimumSize = new Vector2(240f, 58f);
        row.AddChild(backBtn);

        var confirmBtn = MakeCrimsonButton("CONTINUAR", () => GameManager.Instance.StartNewRun(showCutscene: true, hardcore: true));
        confirmBtn.CustomMinimumSize = new Vector2(240f, 58f);
        row.AddChild(confirmBtn);

        return backdrop;
    }

    Control BuildShopPage()
    {
        var col = Page(-640f, 640f, -340f, 340f);
        col.AddChild(Header("LOJA EXTERNA"));
        var hint = new Label { Text = "Upgrades permanentes: valem em todas as runs.", HorizontalAlignment = HorizontalAlignment.Center };
        hint.AddThemeFontSizeOverride("font_size", 22);
        col.AddChild(hint);
        shop = new ShopPanel { Title = "" };
        col.AddChild(shop);
        col.AddChild(MakeButton("VOLTAR  (ESC)", () => ShowPage(mainPage)));
        return col;
    }

    Control BuildSettingsPage()
    {
        var col = Page(-380f, 380f, -290f, 290f);
        col.AddChild(Header("CONFIGURAÇÕES"));
        PauseMenu.AddVolumeRow(col, "Geral", "Master");
        PauseMenu.AddVolumeRow(col, "Música", AudioManager.MusicBus);
        PauseMenu.AddVolumeRow(col, "Efeitos", AudioManager.SfxBus);
        shakeToggle = PauseMenu.AddShakeToggle(col);
        PauseMenu.AddFullscreenToggle(col);
        col.AddChild(MakeButton("VOLTAR  (ESC)", () => ShowPage(mainPage)));
        return col;
    }

    /// <summary>Página centralizada sobre um painel escuro (o quadrinho do fundo não compete com o texto).</summary>
    VBoxContainer Page(float left, float right, float top, float bottom)
    {
        var panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = left, OffsetRight = right, OffsetTop = top, OffsetBottom = bottom,
        };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.02f, 0.11f, 0.9f),
            BorderColor = new Color(1f, 0.82f, 0.2f, 0.6f),
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 14, CornerRadiusTopRight = 14, CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14,
            ContentMarginLeft = 36, ContentMarginRight = 36, ContentMarginTop = 24, ContentMarginBottom = 24,
        });
        AddChild(panel);
        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 14);
        panel.AddChild(col);
        return col;
    }

    static Label Header(string text)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", 56);
        l.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.15f));
        return l;
    }

    static Button MakeButton(string text, System.Action onPressed, bool primary = false)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0f, primary ? 68f : 56f), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", primary ? 34 : 28);
        b.AddThemeFontOverride("font", new SystemFont { FontWeight = 800 });
        b.Pressed += onPressed;
        return b;
    }

    void ShowPage(Control page)
    {
        if (hardcoreModal != null) hardcoreModal.Visible = false;
        dollars.Text = $"SALDO: ${MetaProgress.Dollars}"; // muda depois de comprar na loja
        // As páginas são as colunas; quem aparece/some é o painel em volta.
        mainPage.GetParent<Control>().Visible = page == mainPage;
        shopPage.GetParent<Control>().Visible = page == shopPage;
        settingsPage.GetParent<Control>().Visible = page == settingsPage;
        if (page == settingsPage) shakeToggle?.SetPressedNoSignal(GameFeel.ShakeEnabled);
        if (page == mainPage) RefreshContinueButton();
    }

    /// <summary>
    /// Mostra CONTINUAR apenas com checkpoint válido, indicando fase/Sala de Descanso e Modo Hardcore.
    /// O arquivo é relido a cada volta ao menu, então vencer/morrer/iniciar nova run esconde o botão.
    /// </summary>
    void RefreshContinueButton()
    {
        if (continueButton == null) return;
        var save = RunCheckpoint.Load();
        continueButton.Visible = save != null;
        if (save == null) return;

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
