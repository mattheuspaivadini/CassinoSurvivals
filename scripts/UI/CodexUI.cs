using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Modal interativo do Almanaque do Cassino (issues #61 e #116):
/// 8 abas dedicadas (Inimigos, Armas, Passivas, Evoluções, Bebidas, Loja, Estações e Combos),
/// contador único de progresso, bônus em $ da Loja Externa por desbloqueio, palco animado 60 FPS
/// e modo 100% liberado automaticamente durante o Modo Sandbox.
/// </summary>
public partial class CodexUI : CanvasLayer
{
    public static readonly CodexCategory[] TabOrder =
    {
        CodexCategory.EnemiesAndBosses,
        CodexCategory.Weapons,
        CodexCategory.Passives,
        CodexCategory.Evolutions,
        CodexCategory.Drinks,
        CodexCategory.ExternalShop,
        CodexCategory.Stations,
        CodexCategory.UpgradeCombos,
    };

    static CodexUI instance;

    public static bool IsOpen => instance != null && IsInstanceValid(instance) && instance.root != null && instance.root.Visible;

    Control root;
    Label progressLabel;
    PanelContainer shopBalancePill;
    Label shopBalanceLabel;
    Button markAllReadButton;
    readonly Button[] tabButtons = new Button[TabOrder.Length];
    readonly NotificationBadge[] tabBadges = new NotificationBadge[TabOrder.Length];

    HBoxContainer splitView;
    PanelContainer combosPage;
    VBoxContainer combosContent;
    VBoxContainer listBox;

    // Painel de detalhes (direita)
    PanelContainer stageFrame;
    PrestigeCardOverlay stagePrestige;
    CodexPreviewStage previewStage;
    Label detailName;
    Label detailSubtitle;
    PanelContainer detailStatusPill;
    Label detailStatusBadge;
    PanelContainer detailClaimBanner;
    Label detailClaimLabel;
    HFlowContainer detailStatsRow;
    RichTextLabel detailBody;

    readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
    readonly List<Control> pulsingRewards = new List<Control>();
    CodexCategory activeCategory = CodexCategory.EnemiesAndBosses;
    string selectedId;
    string lastClaimedEntryId;
    int lastClaimedEntryAmount;
    string lastComboClaimMessage;
    float pulseClock;
    bool didPauseGame;
    Action onClosedCallback;

    public static void Open(Node host, bool pauseWhileOpen, Action onClosed = null)
    {
        if (host == null || !IsInstanceValid(host)) return;
        if (instance == null || !IsInstanceValid(instance))
        {
            instance = new CodexUI();
            var targetParent = host.GetTree()?.CurrentScene ?? host;
            targetParent.AddChild(instance);
        }
        instance.ShowModal(pauseWhileOpen, onClosed);
    }

    public override void _Ready()
    {
        Layer = 35; // acima do PauseMenu (30) e abaixo do SceneTransition (100)
        ProcessMode = ProcessModeEnum.Always;
        Build();
        root.Visible = false;
    }

    public override void _ExitTree()
    {
        previewStage?.PausePreview(releaseFrames: true);
        texCache.Clear();
        if (instance == this) instance = null;
        if (didPauseGame)
        {
            didPauseGame = false;
            GameManager.Instance?.SetPaused(false);
        }
    }

    public override void _Process(double delta)
    {
        if (root == null || !root.Visible || pulsingRewards.Count == 0) return;
        pulseClock += (float)delta;
        float pulse = 0.5f + 0.5f * Mathf.Sin(pulseClock * 5.2f);
        Color glow = new Color(
            Mathf.Lerp(0.96f, 1.08f, pulse),
            Mathf.Lerp(0.92f, 1.08f, pulse),
            Mathf.Lerp(0.76f, 1.00f, pulse));
        for (int i = 0; i < pulsingRewards.Count; i++)
        {
            var ctrl = pulsingRewards[i];
            if (ctrl != null && IsInstanceValid(ctrl))
                ctrl.Modulate = glow;
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (root == null || !root.Visible || !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    void ShowModal(bool pauseWhileOpen, Action onClosed)
    {
        if (root.Visible) return;
        onClosedCallback = onClosed;
        lastClaimedEntryId = null;
        lastClaimedEntryAmount = 0;
        lastComboClaimMessage = null;
        didPauseGame = false;
        if (pauseWhileOpen && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
        {
            didPauseGame = true;
            GameManager.Instance.SetPaused(true);
        }

        SelectInitialEntry();
        RefreshAll();
        root.Visible = true;
    }

    void Close()
    {
        if (!root.Visible) return;
        previewStage?.PausePreview();
        root.Visible = false;
        if (didPauseGame)
        {
            didPauseGame = false;
            GameManager.Instance?.SetPaused(false);
        }
        var cb = onClosedCallback;
        onClosedCallback = null;
        cb?.Invoke();
    }

    void SelectInitialEntry()
    {
        // Abre automaticamente em uma aba que tenha recompensa pendente ou novidade,
        // mas NUNCA auto-seleciona nem auto-resgata um item com recompensa pendente (exige clique explícito!).
        for (int i = 0; i < TabOrder.Length; i++)
        {
            var cat = TabOrder[i];
            if (CodexProgress.UnreadCountIn(cat) > 0)
            {
                activeCategory = cat;
                selectedId = cat == CodexCategory.UpgradeCombos ? null : FindDefaultEntryWithoutPendingReward(cat);
                return;
            }
        }
        if (activeCategory != CodexCategory.UpgradeCombos)
        {
            var entries = CodexCatalog.ByCategory(activeCategory);
            if (entries.Count > 0 && (string.IsNullOrEmpty(selectedId) || CodexCatalog.Get(selectedId)?.Category != activeCategory || CodexProgress.HasPendingReward(selectedId)))
                selectedId = FindDefaultEntryWithoutPendingReward(activeCategory);
        }
    }

    static string FindDefaultEntryWithoutPendingReward(CodexCategory cat)
    {
        var entries = CodexCatalog.ByCategory(cat);
        // Prefere um item já completo (sem recompensa pendente) para exibir no painel direito enquanto o jogador vê os destacados à esquerda.
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (CodexProgress.GetState(e.Id) == CodexUnlockState.Unlocked && !CodexProgress.HasPendingReward(e.Id))
                return e.Id;
        }
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!CodexProgress.HasPendingReward(e.Id))
                return e.Id;
        }
        return null;
    }

    void Build()
    {
        root = new ColorRect { Color = new Color(0.02f, 0.01f, 0.05f, 0.86f), MouseFilter = Control.MouseFilterEnum.Stop };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        var frame = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -640f, OffsetRight = 640f, OffsetTop = -400f, OffsetBottom = 400f,
        };
        CasinoUiTheme.StylePanel(frame, CasinoUiTheme.Gold, marginH: 24, marginV: 18, bgAlpha: 0.97f);
        root.AddChild(frame);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 12);
        frame.AddChild(col);

        // Cabeçalho com contador único limpo
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 12);
        col.AddChild(header);

        var title = CasinoUiTheme.MakeTitle("ALMANAQUE DO CASSINO", 34, CasinoUiTheme.Gold, new Color(0.32f, 0.04f, 0.24f), 7);
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(title);

        var progressPill = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        CasinoUiTheme.StyleCard(progressPill, CasinoUiTheme.Cyan, CasinoUiTheme.CardBgDark, padH: 14, padV: 6, radius: 18);
        progressLabel = new Label { VerticalAlignment = VerticalAlignment.Center };
        progressLabel.AddThemeFontSizeOverride("font_size", 15);
        progressLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        progressLabel.AddThemeColorOverride("font_color", CasinoUiTheme.Cyan);
        CasinoUiTheme.ApplyOutline(progressLabel, 3, shadow: false);
        progressPill.AddChild(progressLabel);
        header.AddChild(progressPill);

        shopBalancePill = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        CasinoUiTheme.StyleCard(shopBalancePill, CasinoUiTheme.Emerald, new Color(0.06f, 0.22f, 0.13f, 0.96f), padH: 14, padV: 6, radius: 18);
        shopBalanceLabel = new Label { VerticalAlignment = VerticalAlignment.Center };
        shopBalanceLabel.AddThemeFontSizeOverride("font_size", 15);
        shopBalanceLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        shopBalanceLabel.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        CasinoUiTheme.ApplyOutline(shopBalanceLabel, 3, shadow: false);
        shopBalancePill.AddChild(shopBalanceLabel);
        header.AddChild(shopBalancePill);

        markAllReadButton = new Button
        {
            Text = "MARCAR LIDOS",
            CustomMinimumSize = new Vector2(150f, 44f),
        };
        CasinoUiTheme.StyleButton(markAllReadButton, UiTone.Emerald, fontSize: 14, minHeight: 44f);
        markAllReadButton.Pressed += () => { CodexProgress.MarkAllRead(); RefreshAll(); };
        header.AddChild(markAllReadButton);

        var closeBtn = new Button
        {
            Text = "FECHAR  (ESC)",
            CustomMinimumSize = new Vector2(168f, 44f),
        };
        CasinoUiTheme.StyleButton(closeBtn, UiTone.Crimson, fontSize: 16, minHeight: 44f);
        closeBtn.Pressed += Close;
        header.AddChild(closeBtn);

        // Barra das 8 abas dedicadas (EVOLUÇÕES posicionada após PASSIVAS) com badges circulares numéricos
        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 6);
        col.AddChild(tabs);
        for (int i = 0; i < TabOrder.Length; i++)
        {
            var cat = TabOrder[i];
            var btn = new Button
            {
                Text = CodexCatalog.CategoryName(cat),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0f, 44f),
            };
            CasinoUiTheme.StyleButton(btn, UiTone.Tab, fontSize: 13, minHeight: 44f, padH: 8);
            btn.Pressed += () => SwitchCategory(cat);
            tabs.AddChild(btn);
            tabButtons[i] = btn;
            tabBadges[i] = CasinoUiTheme.AttachNotificationBadge(btn, offsetX: 4f, offsetY: -10f);
        }

        // Vista padrão (Lista à esquerda + Palco animado & Detalhes à direita)
        splitView = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        splitView.AddThemeConstantOverride("separation", 18);
        col.AddChild(splitView);

        var listCard = new PanelContainer
        {
            CustomMinimumSize = new Vector2(395f, 0f),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        CasinoUiTheme.StyleCard(listCard, new Color(0.50f, 0.36f, 0.78f, 0.85f), CasinoUiTheme.CardBgDark, padH: 10, padV: 10, radius: 12);
        splitView.AddChild(listCard);

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        listCard.AddChild(scroll);

        listBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        listBox.AddThemeConstantOverride("separation", 7);
        scroll.AddChild(listBox);

        var detailPanel = new PanelContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        CasinoUiTheme.StyleCard(detailPanel, CasinoUiTheme.PurpleAccent, CasinoUiTheme.CardBg, padH: 22, padV: 16, radius: 12);
        splitView.AddChild(detailPanel);

        var dCol = new VBoxContainer();
        dCol.AddThemeConstantOverride("separation", 10);
        detailPanel.AddChild(dCol);

        stageFrame = new PanelContainer
        {
            CustomMinimumSize = new Vector2(0f, 196f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        CasinoUiTheme.StyleCard(stageFrame, CasinoUiTheme.Cyan, new Color(0.06f, 0.02f, 0.11f, 0.98f), padH: 4, padV: 4, radius: 12);
        dCol.AddChild(stageFrame);

        previewStage = new CodexPreviewStage
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        stageFrame.AddChild(previewStage);
        stagePrestige = PrestigeCardOverlay.Attach(stageFrame, WeaponPrestigeTier.None, compact: false, animateParentBg: false);

        detailName = CasinoUiTheme.MakeTitle("", 30, CasinoUiTheme.Gold, new Color(0.28f, 0.04f, 0.22f), 6);
        dCol.AddChild(detailName);

        var subRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        subRow.AddThemeConstantOverride("separation", 12);
        dCol.AddChild(subRow);

        detailSubtitle = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        detailSubtitle.AddThemeFontSizeOverride("font_size", 15);
        detailSubtitle.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        detailSubtitle.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        subRow.AddChild(detailSubtitle);

        detailStatusPill = new PanelContainer();
        detailStatusBadge = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        detailStatusBadge.AddThemeFontSizeOverride("font_size", 13);
        detailStatusBadge.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        CasinoUiTheme.ApplyOutline(detailStatusBadge, 3, shadow: false);
        detailStatusPill.AddChild(detailStatusBadge);
        subRow.AddChild(detailStatusPill);

        detailClaimBanner = new PanelContainer { Visible = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        CasinoUiTheme.StyleCard(detailClaimBanner, CasinoUiTheme.GoldBright, new Color(0.08f, 0.28f, 0.16f, 0.98f), padH: 14, padV: 6, radius: 10);
        detailClaimLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        detailClaimLabel.AddThemeFontSizeOverride("font_size", 15);
        detailClaimLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        detailClaimLabel.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(detailClaimLabel, 3, shadow: false);
        detailClaimBanner.AddChild(detailClaimLabel);
        dCol.AddChild(detailClaimBanner);

        detailStatsRow = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
        detailStatsRow.AddThemeConstantOverride("h_separation", 8);
        detailStatsRow.AddThemeConstantOverride("v_separation", 8);
        dCol.AddChild(detailStatsRow);

        var bodyCard = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        CasinoUiTheme.StyleCard(bodyCard, new Color(0.45f, 0.34f, 0.70f, 0.65f), CasinoUiTheme.CardBgDark, padH: 16, padV: 12, radius: 10);
        dCol.AddChild(bodyCard);

        var bodyScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        bodyCard.AddChild(bodyScroll);

        detailBody = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        detailBody.AddThemeFontSizeOverride("normal_font_size", 16);
        detailBody.AddThemeFontOverride("normal_font", CasinoUiTheme.BoldFont);
        detailBody.AddThemeFontSizeOverride("bold_font_size", 16);
        detailBody.AddThemeFontOverride("bold_font", CasinoUiTheme.HeavyFont);
        detailBody.AddThemeColorOverride("default_color", CasinoUiTheme.TextPrimary);
        bodyScroll.AddChild(detailBody);

        // Página dedicada exclusivamente à aba COMBOS (36 combinações Quem · O quê · Quanto)
        combosPage = new PanelContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            Visible = false,
        };
        CasinoUiTheme.StyleCard(combosPage, CasinoUiTheme.Gold, CasinoUiTheme.CardBg, padH: 24, padV: 18, radius: 12);
        col.AddChild(combosPage);

        var combosScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        combosPage.AddChild(combosScroll);

        combosContent = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        combosContent.AddThemeConstantOverride("separation", 12);
        combosScroll.AddChild(combosContent);
    }

    void SwitchCategory(CodexCategory cat)
    {
        activeCategory = cat;
        lastClaimedEntryId = null;
        lastClaimedEntryAmount = 0;
        lastComboClaimMessage = null;
        if (cat != CodexCategory.UpgradeCombos)
            selectedId = FindDefaultEntryWithoutPendingReward(cat);
        RefreshAll();
    }

    void RefreshAll()
    {
        pulsingRewards.Clear();
        progressLabel.Text = CodexProgress.IsSandboxUnlockedView
            ? $"SANDBOX · {CodexProgress.TotalAllItems}/{CodexProgress.TotalAllItems}"
            : $"Completos: {CodexProgress.TotalCompletedAll}/{CodexProgress.TotalAllItems}";

        shopBalancePill.Visible = !CodexProgress.IsSandboxUnlockedView;
        if (shopBalancePill.Visible)
        {
            int pendingTotal = CodexProgress.PendingRewardTotalDollars;
            shopBalanceLabel.Text = pendingTotal > 0
                ? $"LOJA: ${MetaProgress.Dollars}  (+${pendingTotal} p/ resgatar)"
                : $"LOJA: ${MetaProgress.Dollars}";
        }
        markAllReadButton.Visible = CodexProgress.HasNonRewardUnread;

        for (int i = 0; i < TabOrder.Length; i++)
        {
            var cat = TabOrder[i];
            bool active = cat == activeCategory;
            CasinoUiTheme.StyleButton(tabButtons[i], active ? UiTone.TabActive : UiTone.Tab, fontSize: 13, minHeight: 44f, padH: 8);
            tabBadges[i]?.SetCount(CodexProgress.UnreadCountIn(cat));
        }

        bool isCombos = activeCategory == CodexCategory.UpgradeCombos;
        splitView.Visible = !isCombos;
        combosPage.Visible = isCombos;

        if (isCombos)
        {
            previewStage?.PausePreview();
            RefreshCombosPage();
        }
        else
        {
            RefreshList();
            RefreshDetail();
        }
    }

    void RefreshCombosPage()
    {
        foreach (Node child in combosContent.GetChildren())
            child.QueueFree();

        combosContent.AddChild(CasinoUiTheme.MakeTitle(
            $"COMBOS DE MELHORIA  ({CodexProgress.UnlockedUpgradeComboCount}/{CodexProgress.TotalUpgradeCombos})",
            30, CasinoUiTheme.Gold, new Color(0.28f, 0.04f, 0.22f), 6));

        var subtitle = new Label
        {
            Text = "Clique nos combos destacados em dourado para resgatar seu bônus permanente em $ para a Loja Externa!\n" +
                   "Combos 5%–20%: +$5   ·   Combo 25% ☆: +$10   ·   Combo 30% ★ (Jackpot): +$15",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        subtitle.AddThemeFontSizeOverride("font_size", 15);
        subtitle.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        subtitle.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        combosContent.AddChild(subtitle);

        if (!string.IsNullOrEmpty(lastComboClaimMessage))
        {
            var banner = new PanelContainer();
            CasinoUiTheme.StyleCard(banner, CasinoUiTheme.GoldBright, new Color(0.08f, 0.28f, 0.16f, 0.98f), padH: 14, padV: 7, radius: 10);
            var bLbl = new Label
            {
                Text = lastComboClaimMessage,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            bLbl.AddThemeFontSizeOverride("font_size", 15);
            bLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            bLbl.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
            CasinoUiTheme.ApplyOutline(bLbl, 3, shadow: false);
            banner.AddChild(bLbl);
            combosContent.AddChild(banner);
        }

        // Cabeçalho das 6 colunas de QUANTO?
        var colHeader = new HBoxContainer();
        colHeader.AddThemeConstantOverride("separation", 10);
        combosContent.AddChild(colHeader);
        colHeader.AddChild(new Control { CustomMinimumSize = new Vector2(260f, 24f) });
        foreach (int pct in CodexProgress.UpgradeComboPercents)
        {
            var hLbl = new Label
            {
                Text = pct >= 30 ? $"{pct}% ★" : pct >= 25 ? $"{pct}% ☆" : $"{pct}%",
                HorizontalAlignment = HorizontalAlignment.Center,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            hLbl.AddThemeFontSizeOverride("font_size", 15);
            hLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            hLbl.AddThemeColorOverride("font_color",
                pct >= 30 ? CasinoUiTheme.GoldBright : pct >= 25 ? CasinoUiTheme.Gold : pct >= 20 ? CasinoUiTheme.PurpleAccent : CasinoUiTheme.Cyan);
            CasinoUiTheme.ApplyOutline(hLbl, 3, shadow: false);
            colHeader.AddChild(hLbl);
        }

        (UpgradeStat Stat, string Who, string WhoIcon, string Label, string Icon)[] rows =
        {
            (UpgradeStat.MaxHp, "JOGADOR", "res://assets/molduras/quem/player.png", "HP Máximo", "res://assets/molduras/o_que/vida.png"),
            (UpgradeStat.MoveSpeed, "JOGADOR", "res://assets/molduras/quem/player.png", "Velocidade", "res://assets/molduras/o_que/velocidade.png"),
            (UpgradeStat.DashCooldown, "JOGADOR", "res://assets/molduras/quem/player.png", "Recarga do Dash", "res://assets/molduras/o_que/dash.png"),
            (UpgradeStat.Damage, "ARMA", "res://assets/molduras/armas/pistola.png", "Dano", "res://assets/molduras/o_que/dano.png"),
            (UpgradeStat.Magazine, "ARMA", "res://assets/molduras/armas/pistola.png", "Balas no Pente", "res://assets/molduras/o_que/balas.png"),
            (UpgradeStat.Reload, "ARMA", "res://assets/molduras/armas/pistola.png", "Vel. de Recarga", "res://assets/molduras/o_que/recarga.png"),
        };

        foreach (var r in rows)
        {
            var rowCard = new PanelContainer();
            CasinoUiTheme.StyleCard(rowCard, new Color(0.42f, 0.32f, 0.66f, 0.72f), CasinoUiTheme.CardBgDark, padH: 12, padV: 8, radius: 10);
            combosContent.AddChild(rowCard);

            var hbox = new HBoxContainer();
            hbox.AddThemeConstantOverride("separation", 10);
            rowCard.AddChild(hbox);

            var labelBox = new HBoxContainer { CustomMinimumSize = new Vector2(248f, 0f) };
            labelBox.AddThemeConstantOverride("separation", 8);
            hbox.AddChild(labelBox);

            labelBox.AddChild(MakeSmallIcon(r.WhoIcon, 30));
            labelBox.AddChild(MakeSmallIcon(r.Icon, 30));

            var textCol = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            textCol.AddThemeConstantOverride("separation", 1);
            var whoLbl = new Label { Text = r.Who };
            whoLbl.AddThemeFontSizeOverride("font_size", 11);
            whoLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            whoLbl.AddThemeColorOverride("font_color", r.Who == "JOGADOR" ? CasinoUiTheme.Cyan : CasinoUiTheme.Gold);
            var statLbl = new Label { Text = r.Label };
            statLbl.AddThemeFontSizeOverride("font_size", 15);
            statLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            statLbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
            textCol.AddChild(whoLbl);
            textCol.AddChild(statLbl);
            labelBox.AddChild(textCol);

            foreach (int pct in CodexProgress.UpgradeComboPercents)
            {
                bool unlocked = CodexProgress.HasUpgradeCombo(r.Stat, pct);
                bool pendingReward = CodexProgress.HasPendingComboReward(r.Stat, pct);
                bool jackpot = pct >= 30;
                bool highTier = pct >= 25;

                if (pendingReward)
                {
                    int reward = CodexProgress.RewardDollarsForCombo(pct);
                    var statCopy = r.Stat;
                    int pctCopy = pct;
                    string whoCopy = r.Who;
                    string labelCopy = r.Label;
                    var claimBtn = new Button
                    {
                        Text = jackpot ? $"{pct}% ★ +${reward}" : $"{pct}% · +${reward}",
                        CustomMinimumSize = new Vector2(0f, 44f),
                        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                        TooltipText = $"Clique para resgatar +${reward} na Loja Externa!",
                    };
                    CasinoUiTheme.StyleButton(claimBtn, UiTone.Gold, fontSize: 13, minHeight: 44f);
                    claimBtn.Pressed += () =>
                    {
                        int got = CodexProgress.ClaimComboReward(statCopy, pctCopy);
                        if (got > 0)
                        {
                            AudioManager.Instance?.PlayPickup();
                            lastComboClaimMessage = $"★ COMBO {whoCopy} · {labelCopy} ({pctCopy}%) — +${got} RESGATADO PARA A LOJA EXTERNA!";
                        }
                        RefreshAll();
                    };
                    hbox.AddChild(claimBtn);
                    pulsingRewards.Add(claimBtn);
                    continue;
                }

                Color border = unlocked
                    ? (jackpot ? CasinoUiTheme.GoldBright : highTier ? CasinoUiTheme.Gold : pct >= 20 ? CasinoUiTheme.PurpleAccent : pct >= 15 ? CasinoUiTheme.Cyan : new Color(0.55f, 0.58f, 0.76f))
                    : (highTier ? new Color(0.62f, 0.48f, 0.16f, 0.62f) : new Color(0.28f, 0.22f, 0.40f, 0.62f));
                Color bg = unlocked
                    ? (jackpot ? new Color(0.48f, 0.14f, 0.36f, 0.98f) : highTier ? new Color(0.36f, 0.24f, 0.04f, 0.96f) : new Color(0.15f, 0.08f, 0.28f, 0.96f))
                    : new Color(0.06f, 0.03f, 0.11f, 0.88f);

                var badge = new PanelContainer
                {
                    CustomMinimumSize = new Vector2(0f, 44f),
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                };
                CasinoUiTheme.StyleCard(badge, border, bg, padH: 6, padV: 4, radius: 9);

                var tLbl = new Label
                {
                    Text = unlocked
                        ? (jackpot ? $"{pct}% ★" : highTier ? $"{pct}% ☆" : $"{pct}%")
                        : (jackpot ? "?? ★" : highTier ? "?? ☆" : "??"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                tLbl.AddThemeFontSizeOverride("font_size", 15);
                tLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
                tLbl.AddThemeColorOverride("font_color", unlocked
                    ? (jackpot ? CasinoUiTheme.GoldBright : highTier ? CasinoUiTheme.Gold : CasinoUiTheme.TextPrimary)
                    : (highTier ? new Color(0.66f, 0.54f, 0.26f) : CasinoUiTheme.TextMuted));
                if (unlocked) CasinoUiTheme.ApplyOutline(tLbl, 3, shadow: false);
                badge.AddChild(tLbl);
                hbox.AddChild(badge);
            }
        }
    }

    static TextureRect MakeSmallIcon(string path, int size) => new TextureRect
    {
        Texture = CasinoUiTheme.LoadTexture(path),
        CustomMinimumSize = new Vector2(size, size),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
    };

    void RefreshList()
    {
        foreach (Node child in listBox.GetChildren()) child.QueueFree();
        var entries = CodexCatalog.ByCategory(activeCategory);

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var state = CodexProgress.GetState(entry.Id);
            int pendingReward = CodexProgress.GetPendingReward(entry.Id);
            bool hasPendingReward = pendingReward > 0;
            bool isUnread = CodexProgress.IsUnread(entry.Id);
            bool isSelected = entry.Id == selectedId;
            bool isEvoUnlocked = entry.Category == CodexCategory.Evolutions && state == CodexUnlockState.Unlocked;

            var btn = new Button
            {
                CustomMinimumSize = new Vector2(0f, 52f),
                Alignment = HorizontalAlignment.Left,
                TooltipText = hasPendingReward ? $"Clique para abrir a ficha e resgatar +${pendingReward} na Loja Externa!" : "",
            };
            Color cardBorder = hasPendingReward
                ? CasinoUiTheme.GoldBright
                : isSelected
                    ? (isEvoUnlocked ? WeaponEvolutionCatalog.DiamondBright : CasinoUiTheme.Gold)
                    : isEvoUnlocked
                        ? WeaponEvolutionCatalog.DiamondColor
                        : state == CodexUnlockState.Seen
                            ? CasinoUiTheme.Cyan
                            : state == CodexUnlockState.Unlocked
                                ? new Color(0.46f, 0.34f, 0.72f, 0.85f)
                                : new Color(0.28f, 0.22f, 0.40f, 0.65f);
            if (hasPendingReward)
            {
                StylePendingRewardButton(btn);
                pulsingRewards.Add(btn);
            }
            else
            {
                CasinoUiTheme.StyleOptionCardButton(btn, cardBorder, highlighted: isSelected);
                if (isEvoUnlocked && isSelected)
                    PrestigeCardOverlay.Attach(btn, WeaponPrestigeTier.Diamond, compact: true, animateParentBg: false);
            }
            btn.Pressed += () =>
            {
                selectedId = entry.Id;
                int claimed = CodexProgress.ClaimEntryReward(entry.Id);
                if (claimed > 0)
                {
                    AudioManager.Instance?.PlayPickup();
                    lastClaimedEntryId = entry.Id;
                    lastClaimedEntryAmount = claimed;
                }
                else
                {
                    CodexProgress.MarkRead(entry.Id);
                    lastClaimedEntryId = null;
                    lastClaimedEntryAmount = 0;
                }
                RefreshAll();
            };

            var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            row.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            row.OffsetLeft = 8f; row.OffsetRight = -10f;
            row.OffsetTop = 5f; row.OffsetBottom = -5f;
            row.AddThemeConstantOverride("separation", 10);
            btn.AddChild(row);

            var thumbBox = new PanelContainer
            {
                CustomMinimumSize = new Vector2(40f, 40f),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            Color thumbBg = state == CodexUnlockState.Seen
                ? new Color(0.60f, 0.50f, 0.88f, 0.92f)
                : new Color(0.08f, 0.04f, 0.14f, 0.92f);
            CasinoUiTheme.StyleCard(thumbBox, cardBorder, thumbBg, padH: 3, padV: 3, radius: 8);
            row.AddChild(thumbBox);

            if (state == CodexUnlockState.Locked)
            {
                var qLbl = new Label
                {
                    Text = "?",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                };
                qLbl.AddThemeFontSizeOverride("font_size", 20);
                qLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
                qLbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextMuted);
                thumbBox.AddChild(qLbl);
            }
            else
            {
                var thumb = new TextureRect
                {
                    Texture = LoadPortrait(entry),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Modulate = state == CodexUnlockState.Seen ? new Color(0.06f, 0.04f, 0.12f, 0.96f) : entry.IconTint,
                };
                thumbBox.AddChild(thumb);
            }

            string displayName = state == CodexUnlockState.Locked
                ? "???"
                : isEvoUnlocked
                    ? $"◆ {entry.Name}"
                    : entry.Name;
            if (state == CodexUnlockState.Seen) displayName += "  [Silhueta]";
            var nameLbl = new Label
            {
                Text = displayName,
                VerticalAlignment = VerticalAlignment.Center,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            nameLbl.AddThemeFontSizeOverride("font_size", 15);
            nameLbl.AddThemeFontOverride("font", (isSelected || hasPendingReward) ? CasinoUiTheme.HeavyFont : CasinoUiTheme.BoldFont);
            nameLbl.AddThemeColorOverride("font_color",
                state == CodexUnlockState.Locked ? CasinoUiTheme.TextMuted :
                hasPendingReward ? CasinoUiTheme.GoldBright :
                (isSelected && isEvoUnlocked) ? WeaponEvolutionCatalog.DiamondBright :
                isSelected ? CasinoUiTheme.GoldBright :
                isEvoUnlocked ? WeaponEvolutionCatalog.DiamondBright.Lerp(Colors.White, 0.35f) :
                CasinoUiTheme.TextPrimary);
            CasinoUiTheme.ApplyOutline(nameLbl, 3, shadow: false);
            row.AddChild(nameLbl);

            if (hasPendingReward)
            {
                var rewardPill = new PanelContainer
                {
                    SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                };
                CasinoUiTheme.StyleCard(rewardPill, CasinoUiTheme.GoldBright, new Color(0.10f, 0.56f, 0.28f, 1f), padH: 8, padV: 2, radius: 10);
                var badge = new Label { Text = $"★ +${pendingReward}", MouseFilter = Control.MouseFilterEnum.Ignore };
                badge.AddThemeFontSizeOverride("font_size", 12);
                badge.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
                badge.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
                CasinoUiTheme.ApplyOutline(badge, 3, shadow: false);
                rewardPill.AddChild(badge);
                row.AddChild(rewardPill);
            }
            else if (isUnread)
            {
                var newPill = new PanelContainer
                {
                    SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                };
                CasinoUiTheme.StyleCard(newPill, CasinoUiTheme.Gold, new Color(0.92f, 0.16f, 0.28f, 1f), padH: 7, padV: 2, radius: 10);
                var badge = new Label { Text = "NOVO", MouseFilter = Control.MouseFilterEnum.Ignore };
                badge.AddThemeFontSizeOverride("font_size", 11);
                badge.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
                badge.AddThemeColorOverride("font_color", Colors.White);
                newPill.AddChild(badge);
                row.AddChild(newPill);
            }

            listBox.AddChild(btn);
        }
    }

    static void StylePendingRewardButton(Button btn)
    {
        btn.FocusMode = Control.FocusModeEnum.None;
        StyleBoxFlat MakeBox(Color bg, Color border, int bottomBorder) => new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = bottomBorder,
            CornerRadiusTopLeft = 14, CornerRadiusTopRight = 14, CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 10, ContentMarginBottom = 10,
            ShadowColor = new Color(1f, 0.84f, 0.20f, 0.28f),
            ShadowSize = 8,
            ShadowOffset = new Vector2(0f, 2f),
        };
        btn.AddThemeStyleboxOverride("normal", MakeBox(new Color(0.28f, 0.20f, 0.04f, 0.96f), CasinoUiTheme.GoldBright, 5));
        btn.AddThemeStyleboxOverride("hover", MakeBox(new Color(0.38f, 0.28f, 0.06f, 0.98f), Colors.White, 5));
        btn.AddThemeStyleboxOverride("pressed", MakeBox(new Color(0.20f, 0.14f, 0.03f, 0.98f), CasinoUiTheme.Gold, 2));
    }

    void RefreshDetail()
    {
        foreach (Node child in detailStatsRow.GetChildren())
            child.QueueFree();

        var entry = CodexCatalog.Get(selectedId);
        if (entry == null)
        {
            previewStage?.PausePreview();
            if (stagePrestige != null) stagePrestige.Tier = WeaponPrestigeTier.None;
            detailClaimBanner.Visible = false;
            stageFrame.Visible = false;
            detailName.AddThemeColorOverride("font_color", CasinoUiTheme.Gold);
            detailName.Text = "RECOMPENSA DISPONÍVEL!";
            detailSubtitle.Text = CodexCatalog.CategoryName(activeCategory);
            SetStatusPill("CLIQUE PARA RESGATAR ★", CasinoUiTheme.GoldBright, new Color(0.30f, 0.20f, 0.04f, 0.96f));
            detailStatsRow.Visible = false;
            detailBody.Text = "Você desbloqueou novos elementos nesta categoria!\n\n[color=#FFD633][b]Clique em um elemento destacado em dourado à esquerda[/b][/color] para abrir sua demonstração animada, ficha completa e [color=#5CF58F][b]resgatar sua recompensa em $ para a Loja Externa[/b][/color].";
            return;
        }

        stageFrame.Visible = true;
        var state = CodexProgress.GetState(entry.Id);
        if (state == CodexUnlockState.Seen && !entry.SupportsSilhouette)
            state = CodexUnlockState.Locked;

        previewStage?.Configure(entry, state, state != CodexUnlockState.Locked ? LoadPortrait(entry) : null);

        int reward = CodexProgress.RewardDollarsForEntry(entry);
        bool justClaimed = lastClaimedEntryId == entry.Id && lastClaimedEntryAmount > 0;
        detailClaimBanner.Visible = justClaimed;
        if (justClaimed)
            detailClaimLabel.Text = $"★ RECOMPENSA RESGATADA: +${lastClaimedEntryAmount} CREDITADOS NA LOJA EXTERNA!";

        string rewardHint = reward > 0 ? $"\n\n[color=#5CF58F][b]Bônus ao desbloquear e clicar na ficha: +${reward} na Loja Externa![/b][/color]" : string.Empty;

        if (state == CodexUnlockState.Locked)
        {
            if (stagePrestige != null) stagePrestige.Tier = WeaponPrestigeTier.None;
            CasinoUiTheme.StyleCard(stageFrame, new Color(0.45f, 0.34f, 0.70f, 0.8f), new Color(0.06f, 0.02f, 0.11f, 0.98f), padH: 4, padV: 4, radius: 12);
            detailName.AddThemeColorOverride("font_color", CasinoUiTheme.Gold);
            detailName.Text = "???";
            detailSubtitle.Text = entry.Category == CodexCategory.Evolutions
                ? "Forma Evoluída · Receita Secreta"
                : CodexCatalog.CategoryName(entry.Category);
            SetStatusPill("BLOQUEADO", CasinoUiTheme.TextMuted, new Color(0.18f, 0.12f, 0.28f, 0.95f));
            detailStatsRow.Visible = false;
            detailBody.Text = (entry.Category switch
            {
                CodexCategory.EnemiesAndBosses => "Você ainda não encontrou este inimigo na campanha.\n\n• [color=#52F2FF][b]1º encontro:[/b][/color] revela a silhueta iluminada e o nome.\n• [color=#FFD633][b]1º abate:[/b][/color] libera a demonstração animada, atributos e dicas de combate.",
                CodexCategory.Weapons => "Você ainda não equipou esta arma.\n\nObtenha-a no [color=#FFD633][b]Caça-níquel de Armas[/b][/color] da Sala de Descanso para desbloquear sua demonstração e ficha técnica.",
                CodexCategory.Passives => "Você ainda não escolheu esta passiva.\n\nGire a [color=#C480FF][b]Mesa de Roleta[/b][/color] na Sala de Descanso para desbloquear sua ficha.",
                CodexCategory.Evolutions => "Você ainda não despertou esta forma evoluída em partida válida.\n\nLeve a arma base até [color=#52F2FF][b]Nv 5+[/b][/color] enquanto possui a [color=#C480FF][b]passiva correspondente[/b][/color] na Mesa de Roleta (fora do Sandbox e do Tutorial).\n\n• Na Mesa de Roleta, procure o selo [color=#8FEFFF][b]◆ EVOLUI: [Arma][/b][/color].\n• No Caça-níquel de Armas, procure o selo [color=#8FEFFF][b]◆ SINERGIA ATIVA[/b][/color].",
                _ => "Continue jogando para desbloquear esta entrada.",
            }) + rewardHint;
            return;
        }

        bool isEvolution = entry.Category == CodexCategory.Evolutions;
        detailName.Text = isEvolution ? $"◆ {entry.Name}" : entry.Name;
        detailSubtitle.Text = entry.Subtitle;

        if (state == CodexUnlockState.Seen)
        {
            if (stagePrestige != null) stagePrestige.Tier = WeaponPrestigeTier.None;
            CasinoUiTheme.StyleCard(stageFrame, CasinoUiTheme.Cyan, new Color(0.06f, 0.02f, 0.11f, 0.98f), padH: 4, padV: 4, radius: 12);
            detailName.AddThemeColorOverride("font_color", CasinoUiTheme.Gold);
            SetStatusPill("SILHUETA · DERROTE 1×", CasinoUiTheme.GoldBright, new Color(0.32f, 0.20f, 0.05f, 0.95f));
            detailStatsRow.Visible = false;
            detailBody.Text = "Você já cruzou com este inimigo na arena!\n\nDerrote-o pelo menos [color=#FFD633][b]1 vez[/b][/color] na campanha (fora do Sandbox e do Tutorial) para liberar sua demonstração ao vivo, atributos exatos e dicas de combate." + rewardHint;
            return;
        }

        if (isEvolution)
        {
            CasinoUiTheme.StyleCard(stageFrame, WeaponEvolutionCatalog.DiamondColor, new Color(0.04f, 0.08f, 0.17f, 0.98f), padH: 4, padV: 4, radius: 12);
            if (stagePrestige != null)
            {
                stagePrestige.Tier = WeaponPrestigeTier.Diamond;
                stagePrestige.SyncParentStyleNow();
            }
            detailName.AddThemeColorOverride("font_color", WeaponEvolutionCatalog.DiamondBright);
        }
        else
        {
            if (stagePrestige != null) stagePrestige.Tier = WeaponPrestigeTier.None;
            CasinoUiTheme.StyleCard(stageFrame, CasinoUiTheme.Gold, new Color(0.06f, 0.02f, 0.11f, 0.98f), padH: 4, padV: 4, radius: 12);
            detailName.AddThemeColorOverride("font_color", CasinoUiTheme.Gold);
        }
        SetStatusPill(reward > 0 ? $"COMPLETO ✓ (+${reward})" : "COMPLETO ✓", CasinoUiTheme.Emerald, new Color(0.08f, 0.24f, 0.15f, 0.95f));

        string statsText = entry.StatsProvider?.Invoke() ?? string.Empty;
        detailStatsRow.Visible = !string.IsNullOrEmpty(statsText);
        if (!string.IsNullOrEmpty(statsText))
            PopulateStatPills(statsText, isEvolution);

        detailBody.Text = entry.Description ?? string.Empty;
    }

    void SetStatusPill(string text, Color accent, Color bg)
    {
        detailStatusBadge.Text = text;
        detailStatusBadge.AddThemeColorOverride("font_color", accent);
        CasinoUiTheme.StyleCard(detailStatusPill, accent, bg, padH: 10, padV: 3, radius: 12);
    }

    void PopulateStatPills(string statsText, bool isEvolution = false)
    {
        string[] parts = statsText.Split("·", StringSplitOptions.RemoveEmptyEntries);
        Color[] accents = isEvolution
            ? new[] { CasinoUiTheme.GoldBright, CasinoUiTheme.PurpleAccent, WeaponEvolutionCatalog.DiamondBright, CasinoUiTheme.Emerald }
            : new[] { CasinoUiTheme.Cyan, CasinoUiTheme.GoldBright, CasinoUiTheme.Emerald, CasinoUiTheme.Magenta, CasinoUiTheme.PurpleAccent };
        for (int i = 0; i < parts.Length; i++)
        {
            string chunk = parts[i].Trim();
            if (string.IsNullOrEmpty(chunk)) continue;
            int colon = chunk.IndexOf(':');
            Color acc = accents[i % accents.Length];
            if (colon > 0 && colon < chunk.Length - 1)
            {
                string k = chunk.Substring(0, colon).Trim();
                string v = chunk.Substring(colon + 1).Trim();
                detailStatsRow.AddChild(CasinoUiTheme.MakeStatPill(k, v, acc));
            }
            else
            {
                detailStatsRow.AddChild(CasinoUiTheme.MakeStatPill("", chunk, acc));
            }
        }
    }

    Texture2D LoadPortrait(CodexEntry entry)
    {
        if (entry == null) return null;
        string path = entry.IconPathProvider?.Invoke() ?? entry.IconPath;
        if (string.IsNullOrEmpty(path)) return null;
        string cacheKey = $"{path}|{entry.FrameW}x{entry.FrameH}";
        if (texCache.TryGetValue(cacheKey, out var cached)) return cached;

        Texture2D raw = CasinoUiTheme.LoadTexture(path);
        if (raw == null) return null;

        Texture2D result = raw;
        if (entry.FrameW > 0 && entry.FrameH > 0 && raw.GetWidth() >= entry.FrameW && raw.GetHeight() >= entry.FrameH)
        {
            result = new AtlasTexture
            {
                Atlas = raw,
                Region = new Rect2(0, 0, entry.FrameW, entry.FrameH),
            };
        }
        texCache[cacheKey] = result;
        return result;
    }
}
