using System.Collections.Generic;
using System.Globalization;
using Godot;

/// <summary>
/// Menu Principal (issue #24 / #60): JOGAR, CONTINUAR, COMO JOGAR, TUTORIAL (FASE 0),
/// LOJA, SANDBOX, MODO HARDCORE, CONFIGURAÇÕES e SAIR com estética Cassino Neon 3D.
/// Issue #126: JOGAR abre a tela de seleção de personagem antes de iniciar a run.
/// </summary>
public partial class MainMenu : Control
{
    [Export] public Texture2D Background { get; set; }

    Control mainPage, howToPlayPage, shopPage, settingsPage, hardcoreModal, characterSelectionPage;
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

    readonly List<CharacterData> allCharacters = new List<CharacterData>();
    CharacterData selectedCharacter;
    Label characterSelectionTitle;
    Label characterSelectionHint;
    Button characterConfirmBtn;
    readonly Dictionary<string, Button> characterCards = new Dictionary<string, Button>();
    readonly Dictionary<string, Label> characterPassiveLabels = new Dictionary<string, Label>();
    bool hardcoreSelection;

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

        // Issue #126: carrega os 4 CharacterData oficiais ANTES de montar a página de seleção,
        // pois o grid 2x2 itera sobre allCharacters (Rodada 1: o grid nascia vazio).
        foreach (string id in new[] { "dicehead", "barman", "patricinha", "seguranca" })
        {
            var data = GD.Load<CharacterData>($"res://resources/characters/{id}.tres");
            if (data != null)
                allCharacters.Add(data);
        }
        selectedCharacter = allCharacters.Find(c => c.IsStarter) ?? (allCharacters.Count > 0 ? allCharacters[0] : null);
        characterSelectionPage = BuildCharacterSelectionPage();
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
        if (characterSelectionPage != null && characterSelectionPage.IsVisibleInTree())
        {
            ShowPage(mainPage);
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

        playButton = MakeButton("▶  JOGAR", () => ShowCharacterSelection(), UiTone.Gold, fontSize: 32, height: 74f);
        col.AddChild(playButton);

        // Nível 2 (Desafio): Modo Hardcore separado com destaque carmesim (exibe regras antes da seleção de personagem)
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

    /// <summary>Tela de seleção de personagem (issue #126): exibe os 4 personagens com estado de
    /// desbloqueio, arma inicial e resumo da passiva. Navegação por teclado/mouse preservada.</summary>
    Control BuildCharacterSelectionPage(bool hardcore = false)
    {
        var col = Page(-650f, 650f, -405f, 405f, CasinoUiTheme.Gold);
        col.AddThemeConstantOverride("separation", 12);
        characterSelectionTitle = CasinoUiTheme.MakeTitle("PERSONAGEM", 44, CasinoUiTheme.Gold);
        col.AddChild(characterSelectionTitle);

        characterSelectionHint = new Label
        {
            Text = "Escolha o personagem para a próxima run. Cada um começa com sua arma inicial.",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        characterSelectionHint.AddThemeFontSizeOverride("font_size", 16);
        characterSelectionHint.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        characterSelectionHint.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        CasinoUiTheme.ApplyOutline(characterSelectionHint, 2);
        col.AddChild(characterSelectionHint);

        // Grid de personagens (2 colunas × 2 linhas)
        var grid = new GridContainer
        {
            Columns = 2,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        grid.AddThemeConstantOverride("h_separation", 16);
        grid.AddThemeConstantOverride("v_separation", 16);
        col.AddChild(grid);

        foreach (var data in allCharacters)
        {
            var card = BuildCharacterCard(data, hardcore);
            grid.AddChild(card);
        }

        var btnRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        btnRow.AddThemeConstantOverride("separation", 20);
        col.AddChild(btnRow);

        var backBtn = MakeButton("VOLTAR  (ESC)", () => ShowPage(mainPage), UiTone.Slate, fontSize: 20, height: 52f);
        backBtn.CustomMinimumSize = new Vector2(220f, 52f);
        btnRow.AddChild(backBtn);

        var confirmBtn = MakeButton("CONFIRMAR — INICIAR RUN", ConfirmCharacterSelection, UiTone.Gold, fontSize: 22, height: 56f);
        confirmBtn.CustomMinimumSize = new Vector2(360f, 56f);
        confirmBtn.Name = "CharacterConfirmBtn";
        characterConfirmBtn = confirmBtn;
        btnRow.AddChild(confirmBtn);
        UpdateConfirmButton(confirmBtn);

        return col;
    }

    Button BuildCharacterCard(CharacterData data, bool hardcore = false)
    {
        var card = new Button
        {
            Name = $"CharacterBtn_{data.Id}",
            CustomMinimumSize = new Vector2(0f, 256f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.None,
        };
        // #126 (5.3): destaque visual claro com fundo escuro legível e borda dourada no selecionado.
        bool isSelected = selectedCharacter != null && data.Id == selectedCharacter.Id;
        ApplyCharacterCardStyle(card, isSelected, data.IsUnlocked);

        var box = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Begin,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        box.SetAnchorsPreset(LayoutPreset.FullRect);
        box.OffsetLeft = 14f;
        box.OffsetRight = -14f;
        box.OffsetTop = 10f;
        box.OffsetBottom = -10f;
        box.AddThemeConstantOverride("separation", 5);
        card.AddChild(box);

        // Retrato (placeholder com cor se não houver textura; MouseFilter.Ignore para nunca bloquear cliques no card)
        var portraitFrame = new PanelContainer
        {
            CustomMinimumSize = new Vector2(84f, 84f),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        CasinoUiTheme.StyleCard(portraitFrame, new Color(0.35f, 0.30f, 0.42f), new Color(0.15f, 0.12f, 0.18f, 0.9f), padH: 6, padV: 6, radius: 10);
        var portrait = new TextureRect
        {
            Texture = data.Portrait,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (data.Portrait == null)
            portrait.Modulate = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        portraitFrame.AddChild(portrait);
        box.AddChild(portraitFrame);

        // Nome
        var nameLbl = new Label { Text = data.DisplayName, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        nameLbl.AddThemeFontSizeOverride("font_size", 19);
        nameLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        nameLbl.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(nameLbl, 3, shadow: false);
        box.AddChild(nameLbl);

        // Título
        var titleLbl = new Label { Text = data.Title, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        titleLbl.AddThemeFontSizeOverride("font_size", 13);
        titleLbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        titleLbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        CasinoUiTheme.ApplyOutline(titleLbl, 2, shadow: false);
        box.AddChild(titleLbl);

        // Arma inicial
        var weaponLbl = new Label { Text = $"ARMA: {WeaponNameFromPath(data.StarterWeaponPath)}", HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        weaponLbl.AddThemeFontSizeOverride("font_size", 13);
        weaponLbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        weaponLbl.AddThemeColorOverride("font_color", CasinoUiTheme.Cyan);
        box.AddChild(weaponLbl);

        // Passiva
        var passiveLbl = new Label
        {
            Text = data.GetPassiveDisplayText(hardcore),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(0f, 50f),
        };
        passiveLbl.AddThemeFontSizeOverride("font_size", 12);
        passiveLbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        box.AddChild(passiveLbl);

        // Status de desbloqueio
        var unlockLbl = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        unlockLbl.AddThemeFontSizeOverride("font_size", 12);
        unlockLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        if (data.IsStarter || data.IsUnlocked)
        {
            unlockLbl.Text = "DISPONÍVEL";
            unlockLbl.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        }
        else
        {
            unlockLbl.Text = $"BLOQUEADO — {data.UnlockCostDollars.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))} $";
            unlockLbl.AddThemeColorOverride("font_color", CasinoUiTheme.Crimson);
        }
        box.AddChild(unlockLbl);

        card.Pressed += () => SelectCharacter(data, card);
        characterCards[data.Id] = card;
        characterPassiveLabels[data.Id] = passiveLbl;
        return card;
    }

    static void ApplyCharacterCardStyle(Button card, bool isSelected, bool isUnlocked)
    {
        Color accent = isSelected
            ? (isUnlocked ? CasinoUiTheme.GoldBright : CasinoUiTheme.Crimson)
            : (isUnlocked ? new Color(0.45f, 0.34f, 0.72f) : new Color(0.32f, 0.24f, 0.44f, 0.85f));
        CasinoUiTheme.StyleOptionCardButton(card, accent, highlighted: isSelected);
    }

    void UpdateCardSelection(Button pressedCard)
    {
        foreach (var data in allCharacters)
        {
            if (!characterCards.TryGetValue(data.Id, out var card)) continue;
            ApplyCharacterCardStyle(card, card == pressedCard, data.IsUnlocked);
        }
    }

    static string WeaponNameFromPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return "—";
        // #126 (5.3): lê o WeaponName real do WeaponData (ex.: "Pistola", "Bolsa VIP")
        // com fallback para o nome do arquivo .tres.
        var wd = Godot.GD.Load<WeaponData>(path);
        if (wd != null && !string.IsNullOrEmpty(wd.WeaponName)) return wd.WeaponName;
        var last = path.Replace("\\", "/");
        var slash = last.LastIndexOf('/');
        var name = slash >= 0 ? last.Substring(slash + 1) : last;
        var dot = name.LastIndexOf('.');
        if (dot >= 0) name = name.Substring(0, dot);
        return name;
    }

    void SelectCharacter(CharacterData data, Button card)
    {
        selectedCharacter = data;
        // #126 (5.2): nunca grava SelectedCharacterId no GameManager antes de confirmar um personagem desbloqueado.
        UpdateConfirmButton(characterConfirmBtn);
        UpdateCardSelection(card);
    }

    void UpdateConfirmButton(Button btn)
    {
        if (btn == null) return;
        bool unlocked = selectedCharacter != null && selectedCharacter.IsUnlocked;
        btn.Disabled = !unlocked;
        if (selectedCharacter == null)
            btn.Text = "CONFIRMAR — INICIAR RUN";
        else if (!unlocked)
            btn.Text = $"BLOQUEADO ({selectedCharacter.UnlockCostDollars} $)";
        else
            btn.Text = hardcoreSelection
                ? $"INICIAR HARDCORE · {selectedCharacter.DisplayName.ToUpper()}"
                : $"INICIAR COM {selectedCharacter.DisplayName.ToUpper()}";
    }

    void ShowCharacterSelection(bool hardcore = false)
    {
        hardcoreSelection = hardcore;
        if (allCharacters.Count == 0) return;
        // Sempre garante seleção inicial em um personagem desbloqueado (nunca preserva seleção bloqueada de visita anterior).
        if (selectedCharacter == null || !selectedCharacter.IsUnlocked)
            selectedCharacter = allCharacters.Find(c => c.IsUnlocked) ?? allCharacters.Find(c => c.IsStarter) ?? allCharacters[0];
        if (characterSelectionTitle != null)
        {
            characterSelectionTitle.Text = hardcore ? "★ PERSONAGEM · HARDCORE ★" : "PERSONAGEM";
            characterSelectionTitle.AddThemeColorOverride("font_color", hardcore ? CasinoUiTheme.Crimson : CasinoUiTheme.Gold);
        }
        if (characterSelectionHint != null)
        {
            characterSelectionHint.Text = hardcore
                ? "Modo Hardcore: sem ajuda da Loja Externa e Passiva Exclusiva travada no Nv\u00a01. Escolha um personagem desbloqueado para iniciar na Fase 1."
                : "Escolha o personagem para a próxima run. Cada um começa com sua arma inicial.";
        }
        foreach (var data in allCharacters)
        {
            if (characterPassiveLabels.TryGetValue(data.Id, out var passiveLbl))
                passiveLbl.Text = data.GetPassiveDisplayText(hardcore);
        }
        if (characterCards.TryGetValue(selectedCharacter.Id, out var selectedCard))
            UpdateCardSelection(selectedCard);
        UpdateConfirmButton(characterConfirmBtn);
        ShowPage(characterSelectionPage);
    }

    void ConfirmCharacterSelection()
    {
        if (selectedCharacter == null || !selectedCharacter.IsUnlocked) return;
        GameManager.Instance.SelectedCharacterId = selectedCharacter.Id;
        GameManager.Instance.StartNewRun(showCutscene: true, hardcore: hardcoreSelection);
        hardcoreSelection = false;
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
            Text = "Desafio raiz: vença o Cassino sem nenhuma ajuda da Loja Externa e com a Passiva Exclusiva travada no Nv\u00a01!",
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

        var backBtn = MakeButton("VOLTAR (ESC)", () => { if (hardcoreModal != null) { hardcoreModal.Visible = false; SetCodexBadgeVisible(true); } }, UiTone.Slate, fontSize: 22, height: 56f);
        backBtn.CustomMinimumSize = new Vector2(240f, 56f);
        row.AddChild(backBtn);

        var confirmBtn = MakeButton("ENFRENTAR!", () =>
        {
            if (hardcoreModal != null) hardcoreModal.Visible = false;
            ShowCharacterSelection(hardcore: true);
        }, UiTone.Crimson, fontSize: 24, height: 56f);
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
        // Issue #126/Rodada 1: esconde o wrapper PanelContainer criado por Page() — mesmo padrão
        // das demais páginas. Sem isso, o painel vazio ficava visível por cima do menu e bloqueava os cliques.
        if (characterSelectionPage != null)
            characterSelectionPage.GetParent<Control>().Visible = page == characterSelectionPage;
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
