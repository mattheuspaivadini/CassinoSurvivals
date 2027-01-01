using System.Collections.Generic;
using System.Text;
using Godot;

/// <summary>
/// HUD dinâmico. HP/pontos/fichas só atualizam por signal; lista de armas e timer
/// atualizam a 10 Hz para não reconstruir o texto todo frame.
/// </summary>
public partial class HUD : CanvasLayer
{
    public static HUD Instance { get; private set; }
    public float TopLeftPanelBottom => topLeftBackdrop != null && IsInstanceValid(topLeftBackdrop) ? topLeftBackdrop.OffsetBottom : 76f;
    public const float CriticalHpThreshold = 0.25f;

    [Export] public WeaponSystem WeaponSystem { get; set; }
    [Export] public float RefreshInterval { get; set; } = 0.1f;
    /// <summary>Fases com horda finita: mostra Ato/Fase e inimigos restantes no lugar do timer do Boss.</summary>
    [Export] public HordeDirector Horde { get; set; }

    readonly StringBuilder sb = new StringBuilder(512);
    ColorRect hpFill; // pivot X=0; a largura é controlada por Scale.X
    TextureProgressBar playerHpBar;
    Texture2D playerHpFillTex, playerHpFlashTex;
    float playerHpFlashTimer, lastPlayerHp = -1f;
    TextureRect criticalVignette;
    float criticalPulsePhase;
    PanelContainer dashBadge;
    StyleBoxFlat dashBadgeStyle;
    Label dashBadgeLabel;
    ColorRect dashBadgeBarBg, dashBadgeBarFill;
    ManualReticle manualReticle;
    bool cursorHiddenByHud;
    BuildSummaryPanel tabBuildPanel;
    PanelContainer bannerCard;
    Label bannerCardLabel;
    PrestigeCardOverlay bannerPrestige;
    PanelContainer passiveTooltipCard;
    TextureRect passiveTooltipIcon;
    Label passiveTooltipTitle, passiveTooltipDesc;
    Button codexButton;
    NotificationBadge codexBadge;
    Label codexToast;
    float codexToastTimer;
    Label hpText, scoreText, chipsText, dollarsText, streakText, timerText, bannerText;
    Panel topLeftBackdrop;
    RichTextLabel weaponsText;
    ScrollContainer passivesScroll;
    VBoxContainer passivesRow;
    TextureRect bluffPassiveIcon;
    Label bluffPassiveBadge, bloodChangeBadge;
    HBoxContainer weaponSlotsRow;
    readonly WeaponSlotCard[] weaponSlotCards = new WeaponSlotCard[WeaponSystem.MaxSlots];
    readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    float refreshTimer, tabRefreshTimer, bannerTimer;
    const float PlayerBarScale = 4f;
    const float PlayerFillOffsetX = 9f;
    const float PlayerFillOffsetY = 26f;
    const float PlayerHpFlashDuration = 0.14f;

    sealed class WeaponSlotCard
    {
        public PanelContainer Panel;
        public StyleBoxFlat Style;
        public PrestigeCardOverlay Prestige;
        public TextureRect Icon;
        public Label Header;
        public Label LevelLabel;
        public Label AmmoLabel;
        public ColorRect BarBg;
        public ColorRect BarFill;
        public bool IsReloading;
        public bool Selected;
    }
    sealed class BossBarView
    {
        public Control Root;
        public TextureProgressBar Fill;
        public Label Name;
    }

    // Barra de HP do boss (topo central), montada em código.
    Control bossBar;
    ColorRect bossFill;
    Label bossName;
    readonly Dictionary<EnemyBehavior, BossBarView> customBossBars = new Dictionary<EnemyBehavior, BossBarView>();
    const float BossBarWidth = 760f;
    const float BossBarScale = 4f;
    const float BossFillOffsetX = 27f;
    const float BossFillOffsetY = 18f;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always; // a lista de armas atualiza com o modal aberto
        hpFill = GetNode<ColorRect>("HpFill");
        hpText = GetNode<Label>("HpText");
        scoreText = GetNode<Label>("Score");
        chipsText = GetNode<Label>("Chips");
        timerText = GetNode<Label>("TimerLabel");
        bannerText = GetNode<Label>("Banner");
        weaponsText = GetNode<RichTextLabel>("Weapons");
        hpFill.MouseFilter = Control.MouseFilterEnum.Ignore;
        hpText.MouseFilter = Control.MouseFilterEnum.Ignore;
        scoreText.MouseFilter = Control.MouseFilterEnum.Ignore;
        chipsText.MouseFilter = Control.MouseFilterEnum.Ignore;
        timerText.MouseFilter = Control.MouseFilterEnum.Ignore;
        bannerText.MouseFilter = Control.MouseFilterEnum.Ignore;
        weaponsText.MouseFilter = Control.MouseFilterEnum.Ignore;

        var gm = GameManager.Instance;
        var sceneRoot = GetTree().CurrentScene;
        if (gm.EnemySandboxActive && GameManager.IsLoungeScenePath(sceneRoot?.SceneFilePath))
            sceneRoot.CallDeferred(Node.MethodName.AddChild, new EnemySandboxUI { Name = "EnemySandboxUI" });
        gm.ScoreChanged += UpdateScore;
        gm.ChipsChanged += UpdateChips;
        gm.StreakChanged += UpdateStreak;
        // $ da partida logo abaixo das fichas (mesmo estilo).
        dollarsText = (Label)chipsText.Duplicate();
        dollarsText.Name = "Dollars";
        dollarsText.MouseFilter = Control.MouseFilterEnum.Ignore;
        dollarsText.AddThemeColorOverride("font_color", new Color(0.50f, 1f, 0.58f));
        AddChild(dollarsText);
        gm.DollarsChanged += UpdateDollars;
        UpdateDollars(gm.RunDollars);
        // Label de Streak dentro da pílula do topo direito (posicionado em StyleTopHudBar, sem invadir timerText).
        streakText = new Label { Name = "Streak", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        AddChild(streakText);
        PlayerController.Instance.HpChanged += UpdateHp;
        if (Horde != null)
        {
            Horde.Cleared += ShowClearedBanner;
            Horde.RoundStarted += ShowRoundBanner;
        }

        BuildCriticalHpVignette();
        StyleTopHudBar(gm.IsHardcoreMode);
        UpdateScore(gm.Score);
        UpdateChips(gm.Chips);
        UpdateStreak(gm.StreakCount);
        BuildPlayerHpBar();
        BuildDashBadge();
        BuildDrinkInventoryBar();
        BuildPassivesRow();
        BuildWeaponSlotsBar();
        if (WeaponSystem != null)
        {
            WeaponSystem.WeaponsChanged += RefreshWeapons;
            WeaponSystem.WeaponFired += OnWeaponFired;
        }
        RunState.Changed += RefreshPassives;
        RefreshPassives();
        RefreshWeapons();
        UpdateHp(PlayerController.Instance.CurrentHp, PlayerController.Instance.MaxHp);
        bannerText.Visible = false;
        BuildBannerCard();
        if (gm.InLounge && gm.CurrentStage == 14)
            ShowBanner("AS MÁQUINAS DE CAÇA-NÍQUEL SUMIRAM!\nSÓ RESTAM FIOS SOLTOS... O BOSS FINAL TE ESPERA!", new Color(1f, 0.35f, 0.25f), 6.5f);
        BuildBossBar();
        if (gm.IsHardcoreMode) BuildHardcoreTag();
        BuildTabBuildOverlay();
        BuildPassiveTooltip();
        BuildCodexWidget();
        CodexProgress.Changed += RefreshCodexWidget;
        CodexProgress.DiscoveryNotified += OnCodexDiscoveryNotified;
        BuildManualReticle();
    }

    /// <summary>
    /// Organiza o cabeçalho do HUD em 3 zonas limpas sem sobreposição e com alto contraste sobre o carpete (#59).
    /// </summary>
    void StyleTopHudBar(bool hardcore)
    {
        // Pílulas escuras translúcidas atrás das 3 zonas do topo (esquerda, centro, direita).
        topLeftBackdrop = AddTopBackdrop(0f, 0f, 14f, 470f, 10f, 76f, new Color(0.35f, 0.95f, 1f, 0.35f));
        AddTopBackdrop(0.5f, 0.5f, -430f, 430f, 10f, 56f, new Color(1f, 0.82f, 0.2f, 0.38f));
        AddTopBackdrop(1f, 1f, -430f, -14f, 10f, hardcore ? 142f : 122f, new Color(1f, 0.82f, 0.2f, 0.38f));

        // Zona esquerda: mira + atalhos curtos em 2 linhas (nunca invade o centro).
        weaponsText.AnchorLeft = 0f; weaponsText.AnchorRight = 0f;
        weaponsText.AnchorTop = 0f; weaponsText.AnchorBottom = 0f;
        weaponsText.OffsetLeft = 24f; weaponsText.OffsetRight = 462f;
        weaponsText.OffsetTop = 16f; weaponsText.OffsetBottom = 74f;
        weaponsText.AddThemeFontSizeOverride("normal_font_size", 16);
        weaponsText.AddThemeFontSizeOverride("bold_font_size", 16);
        weaponsText.AddThemeFontOverride("normal_font", CasinoUiTheme.BoldFont);
        weaponsText.AddThemeFontOverride("bold_font", CasinoUiTheme.HeavyFont);
        weaponsText.AddThemeColorOverride("font_outline_color", Colors.Black);
        weaponsText.AddThemeConstantOverride("outline_size", 4);

        // Zona central: Ato/Fase/Inimigos ou Sala de Descanso/Sandbox.
        timerText.AnchorLeft = 0.5f; timerText.AnchorRight = 0.5f;
        timerText.AnchorTop = 0f; timerText.AnchorBottom = 0f;
        timerText.OffsetLeft = -420f; timerText.OffsetRight = 420f;
        timerText.OffsetTop = 14f; timerText.OffsetBottom = 52f;
        timerText.HorizontalAlignment = HorizontalAlignment.Center;
        timerText.VerticalAlignment = VerticalAlignment.Center;
        timerText.AddThemeFontSizeOverride("font_size", 24);
        timerText.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.42f));
        ApplyHudOutline(timerText, 5);

        // Zona direita: Pontos, Fichas e $ empilhados sem colidir com a tag HARDCORE.
        float topY = hardcore ? 36f : 16f;
        PositionTopRightLabel(scoreText, topY, 19, Colors.White);
        scoreText.OffsetLeft = -420f;
        PositionTopRightLabel(chipsText, topY + 32f, 22, new Color(1f, 0.88f, 0.28f));
        PositionTopRightLabel(dollarsText, topY + 64f, 22, new Color(0.50f, 1f, 0.58f));
        if (streakText != null)
        {
            // Fica dentro da pílula direita, alinhado à esquerda na linha de "$", com 263px livres e zero colisão com timerText.
            streakText.AnchorLeft = 1f; streakText.AnchorRight = 1f;
            streakText.AnchorTop = 0f; streakText.AnchorBottom = 0f;
            streakText.OffsetLeft = -418f; streakText.OffsetRight = -155f;
            streakText.OffsetTop = topY + 66f; streakText.OffsetBottom = topY + 96f;
            streakText.HorizontalAlignment = HorizontalAlignment.Left;
            streakText.VerticalAlignment = VerticalAlignment.Center;
            streakText.AddThemeFontSizeOverride("font_size", 15);
            streakText.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            streakText.AddThemeColorOverride("font_color", new Color(1f, 0.92f, 0.45f));
            ApplyHudOutline(streakText, 4);
        }
        ApplyHudOutline(hpText, 4);
    }

    Panel AddTopBackdrop(float anchorL, float anchorR, float left, float right, float top, float bottom, Color border)
    {
        var panel = new Panel
        {
            AnchorLeft = anchorL, AnchorRight = anchorR,
            AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = left, OffsetRight = right,
            OffsetTop = top, OffsetBottom = bottom,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.01f, 0.08f, 0.72f),
            BorderColor = border,
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 9, CornerRadiusTopRight = 9, CornerRadiusBottomLeft = 9, CornerRadiusBottomRight = 9,
        });
        AddChild(panel);
        MoveChild(panel, 1); // acima da vinheta (0) e atrás de todos os rótulos
        return panel;
    }

    /// <summary>True quando o ponteiro está sobre uma lista rolável do HUD ou painel do Sandbox (evita trocar arma no scroll).</summary>
    public virtual bool IsPointerOverScrollUi()
    {
        var vp = GetViewport();
        if (vp == null) return false;
        Vector2 mouse = vp.GetMousePosition();
        if (passivesScroll != null && IsInstanceValid(passivesScroll) && passivesScroll.Visible
            && passivesScroll.GetGlobalRect().HasPoint(mouse))
            return true;
        if (tabBuildPanel != null && IsInstanceValid(tabBuildPanel) && tabBuildPanel.Visible
            && tabBuildPanel.GetGlobalRect().HasPoint(mouse))
            return true;
        return EnemySandboxUI.IsPointerOverUi();
    }

    static void PositionTopRightLabel(Label lbl, float top, int fontSize, Color color)
    {
        lbl.AnchorLeft = 1f; lbl.AnchorRight = 1f;
        lbl.AnchorTop = 0f; lbl.AnchorBottom = 0f;
        lbl.OffsetLeft = -280f; lbl.OffsetRight = -26f;
        lbl.OffsetTop = top; lbl.OffsetBottom = top + 30f;
        lbl.HorizontalAlignment = HorizontalAlignment.Right;
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        lbl.AddThemeColorOverride("font_color", color);
        ApplyHudOutline(lbl, 5);
    }

    static void ApplyHudOutline(Label lbl, int size)
    {
        lbl.AddThemeColorOverride("font_outline_color", Colors.Black);
        lbl.AddThemeConstantOverride("outline_size", size);
        lbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.8f));
        lbl.AddThemeConstantOverride("shadow_offset_x", 2);
        lbl.AddThemeConstantOverride("shadow_offset_y", 2);
    }

    /// <summary>Regra pura de visibilidade da retícula manual (#59): só liga em combate ativo no Modo Manual fora de UIs interativas.</summary>
    public static bool ShouldShowManualReticle(bool autoAim, GameState state, bool treePaused, bool inLounge, bool pointerOverUi = false) =>
        !autoAim && state == GameState.Playing && !treePaused && !inLounge && !pointerOverUi;

    /// <summary>True quando o ponteiro está sobre qualquer controle de UI interativo (Sandbox, Tutorial, botão do Almanaque, etc.).</summary>
    public bool IsPointerOverInteractiveUi()
    {
        if (EnemySandboxUI.IsPointerOverUi()) return true;
        var hovered = GetViewport()?.GuiGetHoveredControl();
        if (hovered == null || !hovered.Visible || hovered.MouseFilter == Control.MouseFilterEnum.Ignore) return false;
        // passivesScroll ocupa uma faixa vertical transparente na borda direita e não é clicável:
        // não deve esconder a retícula manual nem bloquear o disparo sobre a arena.
        if (passivesScroll != null && (hovered == passivesScroll || passivesScroll.IsAncestorOf(hovered))) return false;
        return true;
    }

    /// <summary>Regra pura do limiar de HP crítico (≤ 25%) para alerta periférico na tela (#59).</summary>
    public static bool IsCriticalHp(float currentHp, float maxHp) =>
        currentHp > 0f && maxHp > 0f && (currentHp / maxHp) <= CriticalHpThreshold;

    void BuildCriticalHpVignette()
    {
        var gradient = new Gradient
        {
            Offsets = new[] { 0f, 0.50f, 0.80f, 1f },
            Colors = new[]
            {
                new Color(1f, 0.08f, 0.14f, 0f),
                new Color(1f, 0.08f, 0.14f, 0f),
                new Color(0.95f, 0.06f, 0.14f, 0.36f),
                new Color(0.85f, 0.02f, 0.10f, 0.82f),
            },
        };
        var tex = new GradientTexture2D
        {
            Gradient = gradient,
            Width = 128,
            Height = 128,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0f),
        };
        criticalVignette = new TextureRect
        {
            Texture = tex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        criticalVignette.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(criticalVignette);
        MoveChild(criticalVignette, 0);
    }

    void BuildDashBadge()
    {
        dashBadgeStyle = new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.03f, 0.11f, 0.86f),
            BorderColor = GameFeel.Cyan,
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 5, ContentMarginBottom = 5,
        };
        dashBadge = new PanelContainer
        {
            AnchorLeft = 0f, AnchorRight = 0f,
            AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = 152f, OffsetRight = 314f,
            OffsetTop = -66f, OffsetBottom = -24f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        dashBadge.AddThemeStyleboxOverride("panel", dashBadgeStyle);

        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 3);
        dashBadge.AddChild(col);

        dashBadgeLabel = new Label
        {
            Text = "DASH [ESPAÇO]",
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        dashBadgeLabel.AddThemeFontSizeOverride("font_size", 13);
        dashBadgeLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        dashBadgeLabel.AddThemeColorOverride("font_color", GameFeel.Cyan);
        col.AddChild(dashBadgeLabel);

        dashBadgeBarBg = new ColorRect
        {
            Color = new Color(0.16f, 0.12f, 0.24f, 0.95f),
            CustomMinimumSize = new Vector2(138f, 6f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        col.AddChild(dashBadgeBarBg);

        dashBadgeBarFill = new ColorRect
        {
            Color = GameFeel.Cyan,
            AnchorLeft = 0f, AnchorTop = 0f, AnchorBottom = 1f,
            OffsetLeft = 0f, OffsetTop = 0f, OffsetBottom = 0f, OffsetRight = 138f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        dashBadgeBarBg.AddChild(dashBadgeBarFill);
        AddChild(dashBadge);
    }

    void BuildManualReticle()
    {
        manualReticle = new ManualReticle
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 50,
            ProcessMode = ProcessModeEnum.Always,
            Visible = false,
        };
        manualReticle.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(manualReticle);
    }

    void OnWeaponFired() => manualReticle?.Kick();

    void SetCursorHidden(bool hidden)
    {
        if (cursorHiddenByHud == hidden) return;
        cursorHiddenByHud = hidden;
        Input.MouseMode = hidden ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
    }

    /// <summary>Indicação discreta do Modo Hardcore no canto superior direito do HUD.</summary>
    void BuildHardcoreTag()
    {
        var tag = new Label
        {
            Text = "★ HARDCORE",
            HorizontalAlignment = HorizontalAlignment.Right,
            AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = -280f, OffsetRight = -26f, OffsetTop = 12f, OffsetBottom = 36f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        tag.AddThemeFontSizeOverride("font_size", 16);
        tag.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        tag.AddThemeColorOverride("font_color", new Color(1f, 0.38f, 0.44f));
        ApplyHudOutline(tag, 4);
        AddChild(tag);
    }

    void BuildPlayerHpBar()
    {
        var frameTex = LoadTexture("res://assets/sprites/player_vbar_frame_empty.png");
        playerHpFillTex = LoadTexture("res://assets/sprites/player_vbar_fill.png");
        playerHpFlashTex = LoadTexture("res://assets/sprites/player_vbar_fill_flash.png");
        if (frameTex == null || playerHpFillTex == null) return;

        hpFill.Visible = false;
        GetNodeOrNull<CanvasItem>("../Canvas_Static/HpBarBG")?.Hide();

        float w = frameTex.GetWidth() * PlayerBarScale;
        float h = frameTex.GetHeight() * PlayerBarScale;
        var root = new Control
        {
            AnchorLeft = 0f, AnchorRight = 0f,
            AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = 28f, OffsetRight = 28f + w,
            OffsetTop = -(54f + h), OffsetBottom = -54f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(new TextureRect
        {
            Texture = frameTex,
            TextureFilter = Control.TextureFilterEnum.Nearest,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Size = new Vector2(w, h),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        playerHpBar = new TextureProgressBar
        {
            TextureProgress = playerHpFillTex,
            TextureFilter = Control.TextureFilterEnum.Nearest,
            NinePatchStretch = false,
            FillMode = (int)TextureProgressBar.FillModeEnum.BottomToTop,
            MinValue = 0,
            MaxValue = 1,
            Step = 0.001,
            Value = 1,
            Position = new Vector2(PlayerFillOffsetX * PlayerBarScale, PlayerFillOffsetY * PlayerBarScale),
            Size = new Vector2(playerHpFillTex.GetWidth(), playerHpFillTex.GetHeight()),
            Scale = Vector2.One * PlayerBarScale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(playerHpBar);
        AddChild(root);

        hpText.AnchorLeft = 0f; hpText.AnchorRight = 0f;
        hpText.AnchorTop = 1f; hpText.AnchorBottom = 1f;
        hpText.OffsetLeft = 20f; hpText.OffsetRight = 140f;
        hpText.OffsetTop = -50f; hpText.OffsetBottom = -22f;
        hpText.AddThemeFontSizeOverride("font_size", 20);
    }

    void BuildPassivesRow()
    {
        bool hardcore = GameManager.Instance?.IsHardcoreMode == true;
        passivesScroll = new ScrollContainer
        {
            AnchorLeft = 1f, AnchorRight = 1f,
            AnchorTop = 0f, AnchorBottom = 1f,
            OffsetLeft = -102f, OffsetRight = -16f,
            OffsetTop = hardcore ? 150f : 130f,
            OffsetBottom = -140f,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            MouseFilter = Control.MouseFilterEnum.Pass,
            Visible = false,
        };
        AddChild(passivesScroll);

        passivesRow = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        passivesRow.AddThemeConstantOverride("separation", 8);
        passivesScroll.AddChild(passivesRow);
    }

    /// <summary>PDF, seção 2: exibição dos 2 Slots de Arma no rodapé com nível, munição, barra de recarga e destaque Dourado/Diamante.</summary>
    void BuildWeaponSlotsBar()
    {
        weaponSlotsRow = new HBoxContainer
        {
            AnchorLeft = 1f, AnchorRight = 1f,
            AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = -696f, OffsetRight = -24f,
            OffsetTop = -128f, OffsetBottom = -20f,
            Alignment = BoxContainer.AlignmentMode.End,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        weaponSlotsRow.AddThemeConstantOverride("separation", 16);
        AddChild(weaponSlotsRow);

        for (int i = 0; i < WeaponSystem.MaxSlots; i++)
        {
            var style = new StyleBoxFlat
            {
                BgColor = new Color(0.06f, 0.03f, 0.11f, 0.84f),
                BorderColor = new Color(0.35f, 0.30f, 0.45f, 0.7f),
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 8, ContentMarginBottom = 8,
            };
            var panel = new PanelContainer
            {
                CustomMinimumSize = new Vector2(328f, 108f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            panel.AddThemeStyleboxOverride("panel", style);

            var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 10);
            panel.AddChild(row);

            var icon = new TextureRect
            {
                CustomMinimumSize = new Vector2(72f, 72f),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            row.AddChild(icon);

            var info = new VBoxContainer
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            info.AddThemeConstantOverride("separation", 3);
            row.AddChild(info);

            var header = new Label { ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            header.AddThemeFontSizeOverride("font_size", 16);
            header.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            info.AddChild(header);

            var levelLabel = new Label { ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            levelLabel.AddThemeFontSizeOverride("font_size", 14);
            levelLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
            info.AddChild(levelLabel);

            var ammoLabel = new Label { ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            ammoLabel.AddThemeFontSizeOverride("font_size", 14);
            ammoLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
            info.AddChild(ammoLabel);

            var barBg = new ColorRect
            {
                CustomMinimumSize = new Vector2(180f, 10f),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                Color = new Color(0.14f, 0.12f, 0.20f, 0.95f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            var barFill = new ColorRect
            {
                AnchorLeft = 0f, AnchorRight = 0f, AnchorTop = 0f, AnchorBottom = 1f,
                OffsetLeft = 0f, OffsetRight = 220f, OffsetTop = 0f, OffsetBottom = 0f,
                Color = new Color(0.35f, 0.95f, 1f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            barBg.AddChild(barFill);
            info.AddChild(barBg);

            var prestige = PrestigeCardOverlay.Attach(panel);
            weaponSlotsRow.AddChild(panel);
            weaponSlotCards[i] = new WeaponSlotCard
            {
                Panel = panel, Style = style, Prestige = prestige, Icon = icon,
                Header = header, LevelLabel = levelLabel, AmmoLabel = ammoLabel,
                BarBg = barBg, BarFill = barFill,
            };
        }
    }

    void RefreshPassives()
    {
        if (passivesRow == null) return;
        HidePassiveTooltip();
        bluffPassiveIcon = null;
        bluffPassiveBadge = null;
        bloodChangeBadge = null;
        foreach (Node child in passivesRow.GetChildren())
            child.QueueFree();

        int added = 0;
        foreach (Passive p in RunState.Passives)
        {
            var tex = LoadTexture(LoungeModalUI.PassiveFramePath(p));
            if (tex == null) continue;
            Passive captured = p;
            var icon = new TextureRect
            {
                Texture = tex,
                CustomMinimumSize = new Vector2(76f, 76f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Pass,
            };
            icon.MouseEntered += () => ShowPassiveTooltip(captured, icon);
            icon.MouseExited += HidePassiveTooltip;
            if (p == Passive.BlefePerfeito)
            {
                bluffPassiveIcon = icon;
                bluffPassiveBadge = MakePassiveBadge(icon);
            }
            else if (p == Passive.TrocoEmSangue)
            {
                bloodChangeBadge = MakePassiveBadge(icon);
            }
            passivesRow.AddChild(icon);
            added++;
        }
        if (passivesScroll != null) passivesScroll.Visible = added > 0;
        RefreshPassiveBadges();
    }

    static Label MakePassiveBadge(Control parent)
    {
        var lbl = new Label
        {
            AnchorLeft = 0f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = 0f, OffsetRight = 0f, OffsetTop = -20f, OffsetBottom = 0f,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        lbl.AddThemeFontSizeOverride("font_size", 13);
        lbl.AddThemeColorOverride("font_outline_color", Colors.Black);
        lbl.AddThemeConstantOverride("outline_size", 3);
        parent.AddChild(lbl);
        return lbl;
    }

    void RefreshPassiveBadges()
    {
        if (bluffPassiveIcon != null && IsInstanceValid(bluffPassiveIcon) && bluffPassiveBadge != null && IsInstanceValid(bluffPassiveBadge))
        {
            if (RunState.IsPerfectBluffReady)
            {
                bluffPassiveIcon.Modulate = Colors.White;
                bluffPassiveBadge.Text = "PRONTO";
                bluffPassiveBadge.AddThemeColorOverride("font_color", new Color(0.35f, 1f, 0.95f));
            }
            else
            {
                bluffPassiveIcon.Modulate = new Color(0.55f, 0.55f, 0.65f);
                bluffPassiveBadge.Text = $"{Mathf.CeilToInt(RunState.PerfectBluffCooldownLeft)}s";
                bluffPassiveBadge.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.35f));
            }
        }

        if (bloodChangeBadge != null && IsInstanceValid(bloodChangeBadge))
        {
            bloodChangeBadge.Text = $"{RunState.BloodChangeKillCount}/{PassiveRules.BloodChangeCommonKills}";
            bloodChangeBadge.AddThemeColorOverride("font_color", new Color(1f, 0.45f, 0.55f));
        }
    }

    Texture2D LoadTexture(string resPath)
    {
        if (string.IsNullOrEmpty(resPath)) return null;
        if (texCache.TryGetValue(resPath, out var cached)) return cached;

        var tex = ResourceLoader.Exists(resPath) ? GD.Load<Texture2D>(resPath) : null;
        if (tex == null)
        {
            string abs = ProjectSettings.GlobalizePath(resPath);
            if (System.IO.File.Exists(abs))
            {
                var img = new Image();
                if (img.Load(abs) == Error.Ok) tex = ImageTexture.CreateFromImage(img);
            }
        }
        texCache[resPath] = tex;
        return tex;
    }

    void BuildBossBar()
    {
        bossBar = new Control
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f,
            OffsetLeft = -BossBarWidth / 2f, OffsetRight = BossBarWidth / 2f, OffsetTop = 78f, OffsetBottom = 128f,
            MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false,
        };
        bossBar.AddChild(new ColorRect { Color = new Color(0f, 0f, 0f, 0.7f), Position = new Vector2(0f, 22f), Size = new Vector2(BossBarWidth, 24f), MouseFilter = Control.MouseFilterEnum.Ignore });
        bossFill = new ColorRect { Color = new Color(0.9f, 0.15f, 0.2f), Position = new Vector2(3f, 25f), Size = new Vector2(BossBarWidth - 6f, 18f), MouseFilter = Control.MouseFilterEnum.Ignore };
        bossBar.AddChild(bossFill);
        bossName = new Label { HorizontalAlignment = HorizontalAlignment.Center, Size = new Vector2(BossBarWidth, 22f), MouseFilter = Control.MouseFilterEnum.Ignore };
        bossName.AddThemeFontSizeOverride("font_size", 20);
        bossBar.AddChild(bossName);
        AddChild(bossBar);

        BuildCustomBossBar(EnemyBehavior.Rainha, "res://assets/sprites/queen_healthbar_frame_empty.png", "res://assets/sprites/queen_healthbar_fill.png");
        BuildCustomBossBar(EnemyBehavior.Rei, "res://assets/sprites/king_healthbar_frame_empty.png", "res://assets/sprites/king_healthbar_fill.png");
        BuildCustomBossBar(EnemyBehavior.MaquinaCacaNiquel, "res://assets/sprites/slot_healthbar_frame_empty.png", "res://assets/sprites/slot_healthbar_fill.png");
    }

    void BuildCustomBossBar(EnemyBehavior behavior, string framePath, string fillPath)
    {
        var frameTex = LoadTexture(framePath);
        var fillTex = LoadTexture(fillPath);
        if (frameTex == null || fillTex == null) return;

        float w = frameTex.GetWidth() * BossBarScale;
        float h = frameTex.GetHeight() * BossBarScale;
        var root = new Control
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f,
            OffsetLeft = -w / 2f, OffsetRight = w / 2f, OffsetTop = 64f, OffsetBottom = 64f + h,
            MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false,
        };
        root.AddChild(new TextureRect
        {
            Texture = frameTex,
            TextureFilter = Control.TextureFilterEnum.Nearest,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Size = new Vector2(w, h),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        var fill = new TextureProgressBar
        {
            TextureProgress = fillTex,
            TextureFilter = Control.TextureFilterEnum.Nearest,
            NinePatchStretch = false,
            FillMode = (int)TextureProgressBar.FillModeEnum.LeftToRight,
            MinValue = 0,
            MaxValue = 1,
            Step = 0.001,
            Value = 1,
            Position = new Vector2(BossFillOffsetX * BossBarScale, BossFillOffsetY * BossBarScale),
            Size = new Vector2(fillTex.GetWidth(), fillTex.GetHeight()),
            Scale = Vector2.One * BossBarScale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(fill);
        var nameLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(BossFillOffsetX * BossBarScale, 32f),
            Size = new Vector2(fillTex.GetWidth() * BossBarScale, 28f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        nameLabel.AddThemeFontSizeOverride("font_size", 20);
        root.AddChild(nameLabel);
        AddChild(root);

        customBossBars[behavior] = new BossBarView { Root = root, Fill = fill, Name = nameLabel };
    }

    /// <summary>Mostra o boss vivo da sala; dourada enquanto ele está invulnerável (Trava de Fase).</summary>
    void RefreshBossBar()
    {
        Enemy boss = null;
        var spawner = EnemySpawner.Instance;
        if (spawner != null && IsInstanceValid(spawner))
            foreach (var e in spawner.Active)
                if (e != null && IsInstanceValid(e) && e.Data != null && e.Data.IsBoss && !e.IsDead) { boss = e; break; }

        BossBarView activeCustom = null;
        if (boss != null) customBossBars.TryGetValue(boss.Data.Behavior, out activeCustom);

        bossBar.Visible = boss != null && activeCustom == null;
        foreach (var view in customBossBars.Values)
            view.Root.Visible = view == activeCustom;
        if (boss == null) return;

        float frac = boss.MaxHp > 0f ? Mathf.Clamp(boss.Hp / boss.MaxHp, 0f, 1f) : 0f;
        bool shielded = boss.Brain is BossBrain bb && bb.Invulnerable;
        bool fury = boss.Brain is BossBrain bf && bf.Fury;
        string label = shielded ? $"{boss.Data.EnemyName.ToUpper()}  —  PROTEGIDO" : boss.Data.EnemyName.ToUpper();

        if (activeCustom != null)
        {
            activeCustom.Fill.Value = frac;
            activeCustom.Fill.Modulate = shielded ? new Color(1f, 0.88f, 0.35f) : Colors.White;
            activeCustom.Name.Text = label;
            return;
        }

        bossFill.Size = new Vector2((BossBarWidth - 6f) * frac, 18f);
        bossFill.Color = shielded ? new Color(1f, 0.82f, 0.25f) : fury ? new Color(1f, 0.35f, 0.1f) : new Color(0.9f, 0.15f, 0.2f);
        bossName.Text = label;
    }

    // GameManager é autoload e sobrevive ao reload: desconecta para não chamar um nó liberado.
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        SetCursorHidden(false);
        CodexProgress.Changed -= RefreshCodexWidget;
        CodexProgress.DiscoveryNotified -= OnCodexDiscoveryNotified;
        if (WeaponSystem != null && IsInstanceValid(WeaponSystem))
        {
            WeaponSystem.WeaponsChanged -= RefreshWeapons;
            WeaponSystem.WeaponFired -= OnWeaponFired;
        }
        RunState.Changed -= RefreshPassives;
        if (Horde != null && IsInstanceValid(Horde))
        {
            Horde.Cleared -= ShowClearedBanner;
            Horde.RoundStarted -= ShowRoundBanner;
        }
        var player = PlayerController.Instance;
        if (player != null && IsInstanceValid(player))
            player.HpChanged -= UpdateHp;
        var gm = GameManager.Instance;
        if (gm != null && IsInstanceValid(gm))
        {
            gm.ScoreChanged -= UpdateScore;
            gm.ChipsChanged -= UpdateChips;
            gm.DollarsChanged -= UpdateDollars;
            gm.StreakChanged -= UpdateStreak;
        }
        texCache.Clear();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (bannerTimer > 0f && !GetTree().Paused) // como na Unity, o banner não conta com o jogo pausado
        {
            bannerTimer -= dt;
            if (bannerTimer <= 0f)
            {
                bannerText.Visible = false;
                if (bannerCard != null) bannerCard.Visible = false;
            }
        }

        if (playerHpFlashTimer > 0f)
        {
            playerHpFlashTimer -= dt;
            if (playerHpFlashTimer <= 0f && playerHpBar != null && playerHpFillTex != null)
                playerHpBar.TextureProgress = playerHpFillTex;
        }

        RefreshCriticalHpVignette(dt);
        RefreshDashBadge();
        RefreshDrinkInventoryBar();
        RefreshPassivesLayout();
        RefreshTabBuildOverlay(dt);
        TickCodexToast(dt);
        RefreshManualReticle(dt);
        RefreshBossBar();
        AnimateWeaponSlotPrestige();

        refreshTimer -= dt;
        if (refreshTimer > 0f) return;
        refreshTimer = RefreshInterval;
        RefreshWeapons();
        RefreshTimer();
    }

    // Cores das bebidas no HUD (mesmas dos drops): Cura, Dano, Velocidade.
    static readonly string[] DrinkHex = { "FF73BF", "FF5933", "B373FF" };

    /// <summary>Bebidas ativas com segundos restantes; retorna true se há alguma ativa.</summary>
    bool AppendRunBuffs()
    {
        bool any = false;
        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var t = (DrinkType)i;
            if (!RunState.IsActive(t)) continue;
            sb.Append("[color=#").Append(DrinkHex[i]).Append("]● ").Append(DrinkRules.Name(t)).Append(' ')
              .Append(Mathf.CeilToInt(RunState.TimeLeft(t))).Append("s[/color]   ");
            any = true;
        }
        if (any) sb.Append('\n');
        return any;
    }

    void RefreshWeapons()
    {
        if (WeaponSystem == null || !IsInstanceValid(WeaponSystem)) return;
        sb.Clear();
        bool hasDrinks = AppendRunBuffs();
        var list = WeaponSystem.Weapons;
        bool showSandboxList = WeaponSystem.SandboxMode && list.Count > WeaponSystem.MaxSlots;
        float boxBottom = (hasDrinks ? 104f : 76f) + (showSandboxList ? list.Count * 26f + 6f : 0f);
        if (topLeftBackdrop != null)
        {
            if (!Mathf.IsEqualApprox(topLeftBackdrop.OffsetBottom, boxBottom))
            {
                topLeftBackdrop.OffsetBottom = boxBottom;
                weaponsText.OffsetBottom = boxBottom - 2f;
            }
        }
        else if (!Mathf.IsEqualApprox(weaponsText.OffsetBottom, boxBottom - 2f))
        {
            weaponsText.OffsetBottom = boxBottom - 2f;
        }
        if (showSandboxList)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var w = list[i];
                if (w == null || w.Data == null) continue;
                sb.Append(i == WeaponSystem.Selected ? "> " : "   ").Append("[color=#").Append(w.ColorHex).Append(']').Append(w.DisplayName).Append("[/color]  Nv ")
                  .Append(w.Level).Append("  ");
                if (w.Data.Behavior == WeaponData.WeaponBehavior.Boomerang)
                    sb.Append(WeaponSystem.IsBoomerangInFlight ? "[color=#38D6FF]0/1 EM VOO[/color]" : "1/1");
                else if (w.IsReloading) sb.Append("[color=#FF5555]RECARREGANDO ").Append((int)(w.ReloadProgress * 100f)).Append("%[/color]");
                else sb.Append(w.Ammo).Append('/').Append(w.MagazineSize);
                sb.Append('\n');
            }
        }
        int maxKey = WeaponSystem.SandboxMode ? Mathf.Min(list.Count, 9) : WeaponSystem.MaxSlots;
        sb.Append(AimSettings.Auto ? "[color=#7CFC9A][b]MIRA: AUTOMÁTICA[/b][/color]" : "[color=#FFD54A][b]MIRA: MOUSE (clique atira)[/b][/color]")
          .Append("  [color=#E0DCF5][T] troca[/color]\n")
          .Append("[color=#D6D0EC][R] Recarregar  ·  [1-").Append(Mathf.Max(1, maxKey)).Append(" / Scroll] Arma[/color]");
        weaponsText.Text = sb.ToString();

        RefreshWeaponSlotCards(list);
        RefreshPassiveBadges();
    }

    void RefreshWeaponSlotCards(List<WeaponInstance> list)
    {
        for (int i = 0; i < weaponSlotCards.Length; i++)
        {
            var card = weaponSlotCards[i];
            if (card == null) continue;

            if (i >= list.Count)
            {
                card.Icon.Texture = null;
                card.Icon.Visible = false;
                card.Header.Text = $"[{i + 1}] SLOT VAZIO";
                card.Header.AddThemeColorOverride("font_color", new Color(0.55f, 0.55f, 0.65f));
                card.LevelLabel.Text = "Caça-níquel de Armas";
                card.LevelLabel.AddThemeColorOverride("font_color", new Color(0.45f, 0.45f, 0.55f));
                card.AmmoLabel.Text = "—";
                card.AmmoLabel.AddThemeColorOverride("font_color", new Color(0.45f, 0.45f, 0.55f));
                card.BarBg.Visible = false;
                card.IsReloading = false;
                card.Selected = false;
                if (card.Prestige != null)
                {
                    card.Prestige.Dimmed = false;
                    card.Prestige.Tier = WeaponPrestigeTier.None;
                }
                card.Style.BgColor = new Color(0.05f, 0.03f, 0.09f, 0.62f);
                card.Style.BorderColor = new Color(0.28f, 0.25f, 0.36f, 0.55f);
                card.Style.BorderWidthLeft = card.Style.BorderWidthRight = card.Style.BorderWidthTop = card.Style.BorderWidthBottom = 2;
                continue;
            }

            var w = list[i];
            if (w == null || w.Data == null) continue;
            bool selected = i == WeaponSystem.Selected;
            bool golden = w.IsGolden;
            bool evolved = w.IsEvolved;
            bool boomBusy = w.Data.Behavior == WeaponData.WeaponBehavior.Boomerang &&
                (WeaponSystem.IsBoomerangInFlight || WeaponSystem.BoomerangCooldownRemaining > 0.02f || w.FireCooldownRemaining > 0.02f);
            card.Selected = selected;
            card.IsReloading = w.IsReloading || boomBusy;

            WeaponPrestigeTier prestigeTier = (golden && evolved)
                ? WeaponPrestigeTier.DiamondGold
                : evolved
                    ? WeaponPrestigeTier.Diamond
                    : golden
                        ? WeaponPrestigeTier.Gold
                        : WeaponPrestigeTier.None;
            if (card.Prestige != null)
            {
                card.Prestige.Dimmed = !selected;
                card.Prestige.Tier = prestigeTier;
            }

            var tex = LoadTexture(SlotMachineUI.WeaponFramePath(w.Data));
            card.Icon.Texture = tex;
            card.Icon.Visible = tex != null;
            card.Icon.Modulate = (golden && evolved)
                ? WeaponEvolutionCatalog.EvaluateDiamondGoldColor(card.Prestige?.AnimTime ?? 0f, !selected).Lerp(Colors.White, 0.55f)
                : golden
                    ? new Color(1f, 0.93f, 0.52f)
                    : evolved
                        ? new Color(0.76f, 0.95f, 1.04f)
                        : (selected ? Colors.White : new Color(0.75f, 0.75f, 0.8f));

            card.Header.Text = $"[{i + 1}] {w.DisplayName}";
            card.Header.AddThemeColorOverride("font_color",
                evolved
                    ? WeaponEvolutionCatalog.DiamondBright
                    : golden
                        ? new Color(1f, 0.90f, 0.30f)
                        : (selected ? Colors.White : new Color(0.78f, 0.78f, 0.85f)));

            card.LevelLabel.Text = golden
                ? (evolved ? "★◆ NV 10 · EVOLUÍDA" : "★ NV 10 · ARMA DOURADA")
                : $"Nv {w.Level}/{WeaponInstance.MaxLevel}" + (evolved ? " · ◆ EVOLUÍDA" : (w.Level >= WeaponData.FireRateMilestoneLevel ? " · +15% Cad." : ""));
            card.LevelLabel.AddThemeColorOverride("font_color",
                golden
                    ? WeaponEvolutionCatalog.DiamondGoldColor
                    : evolved
                        ? WeaponEvolutionCatalog.DiamondColor
                        : new Color(0.75f, 0.85f, 1f));

            card.BarBg.Visible = true;
            float barW = card.BarBg.Size.X > 1f ? card.BarBg.Size.X : 220f;
            if (w.Data.Behavior == WeaponData.WeaponBehavior.Boomerang)
            {
                bool inFlight = WeaponSystem.IsBoomerangInFlight;
                bool spinning = WeaponSystem.IsBoomerangSpinningNow;
                float cdLeft = Mathf.Max(WeaponSystem.BoomerangCooldownRemaining, w.FireCooldownRemaining);
                if (spinning)
                {
                    card.AmmoLabel.Text = "0 / 1 · GIRANDO";
                    card.AmmoLabel.AddThemeColorOverride("font_color", WeaponEvolutionCatalog.DiamondBright);
                    card.BarFill.OffsetRight = 0f;
                    card.BarFill.Color = WeaponEvolutionCatalog.DiamondColor;
                }
                else if (inFlight)
                {
                    card.AmmoLabel.Text = "0 / 1 · EM VOO";
                    card.AmmoLabel.AddThemeColorOverride("font_color", new Color(0.72f, 0.78f, 0.90f));
                    card.BarFill.OffsetRight = 0f;
                    card.BarFill.Color = new Color(0.42f, 0.50f, 0.65f);
                }
                else if (cdLeft > 0.02f)
                {
                    float totalCd = w.FireCooldownRemaining > WeaponSystem.BoomerangCooldownRemaining
                        ? Mathf.Max(0.05f, w.Data.FireInterval)
                        : WeaponSystem.BoomerangPostReturnDelay;
                    float prog = Mathf.Clamp(1f - cdLeft / totalCd, 0f, 1f);
                    card.AmmoLabel.Text = $"0 / 1 · PRONTA {(int)(prog * 100f)}%";
                    card.AmmoLabel.AddThemeColorOverride("font_color", new Color(1f, 0.80f, 0.36f));
                    card.BarFill.OffsetRight = barW * prog;
                    card.BarFill.Color = new Color(1f, 0.76f, 0.28f);
                }
                else
                {
                    card.AmmoLabel.Text = "1 / 1";
                    card.AmmoLabel.AddThemeColorOverride("font_color", selected ? new Color(0.92f, 0.97f, 1f) : new Color(0.7f, 0.72f, 0.78f));
                    card.BarFill.OffsetRight = barW;
                    card.BarFill.Color = (golden && evolved)
                        ? WeaponEvolutionCatalog.EvaluateDiamondGoldColor(card.Prestige?.AnimTime ?? 0f, !selected)
                        : golden
                            ? WeaponEvolutionCatalog.DiamondGoldColor
                            : evolved
                                ? WeaponEvolutionCatalog.DiamondColor
                                : (selected ? new Color(0.35f, 0.95f, 1f) : new Color(0.5f, 0.55f, 0.65f));
                }
            }
            else if (w.IsReloading)
            {
                // #111: Cassetete Tático (MeleeArc) — a recarga é a pausa do Fôlego.
                bool isMeleeReload = w.Data.Behavior == WeaponData.WeaponBehavior.MeleeArc;
                card.AmmoLabel.Text = isMeleeReload
                    ? $"FÔLEGO... {(int)(w.ReloadProgress * 100f)}%"
                    : $"RECARREGANDO {(int)(w.ReloadProgress * 100f)}%";
                card.AmmoLabel.AddThemeColorOverride("font_color", new Color(1f, 0.42f, 0.35f));
                card.BarFill.OffsetRight = barW * Mathf.Clamp(w.ReloadProgress, 0f, 1f);
                card.BarFill.Color = new Color(1f, 0.45f, 0.25f);
            }
            else
            {
                int mag = Mathf.Max(1, w.MagazineSize);
                card.AmmoLabel.Text = $"{w.Ammo} / {mag}";
                card.AmmoLabel.AddThemeColorOverride("font_color", selected ? new Color(0.92f, 0.97f, 1f) : new Color(0.7f, 0.72f, 0.78f));
                card.BarFill.OffsetRight = barW * Mathf.Clamp((float)w.Ammo / mag, 0f, 1f);
                card.BarFill.Color = (golden && evolved)
                    ? WeaponEvolutionCatalog.EvaluateDiamondGoldColor(card.Prestige?.AnimTime ?? 0f, !selected)
                    : golden
                        ? WeaponEvolutionCatalog.DiamondGoldColor
                        : evolved
                            ? WeaponEvolutionCatalog.DiamondColor
                            : (selected ? new Color(0.35f, 0.95f, 1f) : new Color(0.5f, 0.55f, 0.65f));
            }

            if (prestigeTier != WeaponPrestigeTier.None && card.Prestige != null)
            {
                card.Prestige.SyncParentStyleNow();
            }
            else
            {
                card.Style.BgColor = selected ? new Color(0.12f, 0.06f, 0.20f, 0.94f) : new Color(0.06f, 0.03f, 0.11f, 0.78f);
                card.Style.BorderColor = selected ? new Color(0.35f, 0.95f, 1f) : new Color(0.38f, 0.34f, 0.48f, 0.7f);
            }
            int bw = selected ? 3 : 2;
            card.Style.BorderWidthLeft = card.Style.BorderWidthRight = card.Style.BorderWidthTop = card.Style.BorderWidthBottom = bw;
        }
    }

    void AnimateWeaponSlotPrestige()
    {
        for (int i = 0; i < weaponSlotCards.Length; i++)
        {
            var card = weaponSlotCards[i];
            if (card?.Prestige == null || card.Prestige.Tier != WeaponPrestigeTier.DiamondGold) continue;
            float t = card.Prestige.AnimTime;
            Color live = WeaponEvolutionCatalog.EvaluateDiamondGoldColor(t, !card.Selected);
            if (!card.IsReloading && card.BarBg.Visible)
                card.BarFill.Color = live;
            if (card.Icon.Visible)
                card.Icon.Modulate = live.Lerp(Colors.White, 0.55f);
        }
    }

    void RefreshTimer()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.TutorialActive)
        {
            timerText.Text = "FASE 0 — TUTORIAL INTERATIVO";
            return;
        }
        bool hasHorde = Horde != null && IsInstanceValid(Horde);
        var spawner = EnemySpawner.Instance;
        bool hasSpawner = spawner != null && IsInstanceValid(spawner);
        if (gm != null && gm.EnemySandboxActive)
        {
            if (hasHorde && Horde.IsSandboxStageRunning)
            {
                timerText.Text = $"{Horde.StageLabel}   |   INIMIGOS: {Horde.Remaining}   |   [F1] PAINEL";
                return;
            }
            int alive = hasSpawner ? spawner.Active.Count : 0;
            timerText.Text = $"SANDBOX / DEBUG   |   INIMIGOS: {alive}   |   [F1] PAINEL";
            return;
        }
        if (hasHorde)
        {
            if (Horde.IsCleared) timerText.Text = "SAÍDA ABERTA! SIGA PARA A PORTA DE CIMA";
            else if (Horde.IsSingleStage)
            {
                timerText.Text = (Horde.Round == 0 || Horde.InBreak)
                    ? $"{Horde.StageLabel}   |   PREPARAR..."
                    : $"{Horde.StageLabel}   |   INIMIGOS: {Horde.Remaining}";
            }
            else if (Horde.Round == 0 || Horde.InBreak)
                timerText.Text = $"{Horde.StageLabel}   |   PRÓXIMA: FASE {Horde.Round + 1}/{Horde.EndStage}";
            else
                timerText.Text = $"{Horde.StageLabel}   |   FASE {Horde.Round}/{Horde.EndStage}   |   INIMIGOS: {Horde.Remaining}";
            return;
        }
        if (!hasSpawner)
        {
            bool isVipClandestine = GetTree()?.CurrentScene?.SceneFilePath == GameManager.VipClandestineScenePath;
            if (isVipClandestine)
            {
                timerText.Text = "SALA VIP CLANDESTINA  |  SAÍDA SUPERIOR ABERTA";
                return;
            }
            timerText.Text = gm != null && gm.CampaignActive && gm.CurrentStage == 14
                ? "SALA DE DESCANSO — MÁQUINAS SUMIRAM! SIGA PARA O BOSS FINAL"
                : gm != null && gm.CampaignActive
                    ? $"SALA DE DESCANSO (APÓS FASE {gm.CurrentStage}/15)  |  SAÍDA SUPERIOR ABERTA"
                    : "SALA DE DESCANSO  |  SAÍDA SUPERIOR ABERTA";
            return;
        }
        if (spawner.HasBossSpawned) { timerText.Text = "BOSS EM CAMPO!"; return; }
        if (gm == null) return;
        int left = Mathf.Max(0, Mathf.CeilToInt(gm.BossSpawnTime - gm.Elapsed));
        timerText.Text = $"Boss em {left / 60}:{left % 60:00}";
    }

    void UpdateHp(float hp, float max)
    {
        float frac = max > 0f ? Mathf.Clamp(hp / max, 0f, 1f) : 0f;
        if (playerHpBar != null)
        {
            playerHpBar.Value = frac;
            if (lastPlayerHp >= 0f && hp < lastPlayerHp && playerHpFlashTex != null)
            {
                playerHpBar.TextureProgress = playerHpFlashTex;
                playerHpFlashTimer = PlayerHpFlashDuration;
            }
            lastPlayerHp = hp;
        }
        else
        {
            hpFill.Scale = new Vector2(frac, 1f);
        }
        hpText.Text = $"{Mathf.CeilToInt(hp)} / {Mathf.CeilToInt(max)}";
    }

    void UpdateScore(int score)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.TutorialActive || gm.EnemySandboxActive)
        {
            scoreText.Text = $"PONTOS: {score}";
            return;
        }
        scoreText.Text = $"PONTOS: {score}  ·  Marco {GameManager.ScoreMilestoneAt(gm.ScoreMilestoneIndex)} (+1 Ficha)";
    }
    void UpdateChips(int chips) => chipsText.Text = $"FICHAS: {chips}";
    void UpdateDollars(int dollars) => dollarsText.Text = $"$ {dollars}";
    void UpdateStreak(int streak)
    {
        if (streakText == null || !IsInstanceValid(streakText)) return;
        streakText.Visible = streak > 0;
        if (streak > 0)
        {
            streakText.Text = streak >= 50
                ? $"STREAK {streak} · JACKPOT ×2"
                : $"STREAK {streak} · ×{GameManager.GetStreakMultiplier(streak):0.00}";
            streakText.AddThemeColorOverride("font_color",
                streak >= 50 ? new Color(1f, 0.88f, 0.22f)
                : streak >= 30 ? new Color(1f, 0.62f, 0.22f)
                : streak >= 15 ? CasinoUiTheme.Cyan
                : new Color(1f, 0.92f, 0.45f));
        }
    }

    void ShowClearedBanner() => ShowBanner("FASE LIMPA! A SAÍDA ABRIU", new Color(1f, 0.85f, 0.15f));

    void ShowRoundBanner(int round, bool boss)
    {
        string label = CampaignRules.ForStage(round).StageLabel;
        ShowBanner(boss ? $"{label} — BOSS!" : label, boss ? new Color(1f, 0.3f, 0.3f) : new Color(1f, 1f, 1f), 2f);
    }

    void BuildBannerCard()
    {
        bannerCard = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f,
            AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = -500f, OffsetRight = 500f,
            OffsetTop = 144f, OffsetBottom = 238f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 30,
            Visible = false,
        };
        CasinoUiTheme.StylePanel(bannerCard, CasinoUiTheme.Gold, marginH: 26, marginV: 14, bgAlpha: 0.92f);

        bannerCardLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        bannerCardLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        CasinoUiTheme.ApplyOutline(bannerCardLabel, 5);
        bannerCard.AddChild(bannerCardLabel);
        bannerPrestige = PrestigeCardOverlay.Attach(bannerCard);
        AddChild(bannerCard);
    }

    public void ShowWarningBanner(string text, float seconds = 4.5f) =>
        ShowBanner(text, CasinoUiTheme.GoldBright, seconds);

    public void ShowBanner(string text, Color color, float seconds = 4f, WeaponPrestigeTier prestige = WeaponPrestigeTier.None)
    {
        bannerText.Text = text;
        bannerText.Visible = false;
        if (bannerCard != null && bannerCardLabel != null)
        {
            int size = text.Length > 48 || text.Contains('\n') ? 28 : 38;
            bannerCardLabel.AddThemeFontSizeOverride("font_size", size);
            bannerCardLabel.AddThemeColorOverride("font_color", color);
            bannerCardLabel.Text = text;
            CasinoUiTheme.StylePanel(bannerCard, color, marginH: 26, marginV: 14, bgAlpha: 0.92f);
            if (bannerPrestige != null)
            {
                bannerPrestige.Tier = prestige;
                bannerPrestige.SyncParentStyleNow();
            }
            bannerCard.Visible = true;
        }
        bannerTimer = seconds;
    }

    /// <summary>Overlay de Resumo da Build ao segurar [Tab] em combate/sala (#60).</summary>
    void BuildTabBuildOverlay()
    {
        tabBuildPanel = new BuildSummaryPanel
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -380f, OffsetRight = 380f, OffsetTop = -310f, OffsetBottom = 310f,
            ZIndex = 40,
            Visible = false,
        };
        AddChild(tabBuildPanel);
    }

    void RefreshTabBuildOverlay(float dt)
    {
        if (tabBuildPanel == null) return;
        var gm = GameManager.Instance;
        bool show = gm != null && gm.State == GameState.Playing && !GetTree().Paused && Input.IsPhysicalKeyPressed(Key.Tab);
        if (show)
        {
            bool justOpened = !tabBuildPanel.Visible;
            tabRefreshTimer -= dt;
            if (justOpened || tabRefreshTimer <= 0f)
            {
                tabRefreshTimer = RefreshInterval;
                tabBuildPanel.Refresh(WeaponSystem);
            }
        }
        else
        {
            tabRefreshTimer = 0f;
        }
        tabBuildPanel.Visible = show;
    }

    /// <summary>Evita colisão da coluna vertical de passivas com o painel ou botão recolhido do Sandbox.</summary>
    void RefreshPassivesLayout()
    {
        if (passivesScroll == null) return;
        bool hardcore = GameManager.Instance?.IsHardcoreMode == true;
        bool sandboxOpen = EnemySandboxUI.IsPanelVisible;
        bool sandboxCollapsed = EnemySandboxUI.IsCollapsedPillVisible;

        float targetLeft = sandboxOpen ? -456f : -102f;
        float targetRight = sandboxOpen ? -370f : -16f;
        float targetTop = sandboxOpen ? 148f : sandboxCollapsed ? 198f : (hardcore ? 150f : 130f);

        if (!Mathf.IsEqualApprox(passivesScroll.OffsetLeft, targetLeft) || !Mathf.IsEqualApprox(passivesScroll.OffsetTop, targetTop))
        {
            passivesScroll.OffsetLeft = targetLeft;
            passivesScroll.OffsetRight = targetRight;
            passivesScroll.OffsetTop = targetTop;
        }
    }

    /// <summary>Tooltip neon customizado das passivas da Roleta (#60), aberto à esquerda da coluna vertical de passivas.</summary>
    void BuildPassiveTooltip()
    {
        passiveTooltipCard = new PanelContainer
        {
            AnchorLeft = 0f, AnchorRight = 0f,
            AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = 0f, OffsetRight = 420f,
            OffsetTop = 140f, OffsetBottom = 248f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 45,
            Visible = false,
        };
        CasinoUiTheme.StylePanel(passiveTooltipCard, CasinoUiTheme.PurpleAccent, marginH: 14, marginV: 10, bgAlpha: 0.97f);

        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        passiveTooltipCard.AddChild(row);

        passiveTooltipIcon = new TextureRect
        {
            CustomMinimumSize = new Vector2(56f, 56f),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(passiveTooltipIcon);

        var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 3);
        row.AddChild(col);

        passiveTooltipTitle = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        passiveTooltipTitle.AddThemeFontSizeOverride("font_size", 17);
        passiveTooltipTitle.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        passiveTooltipTitle.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(passiveTooltipTitle, 3, shadow: false);
        col.AddChild(passiveTooltipTitle);

        passiveTooltipDesc = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        passiveTooltipDesc.AddThemeFontSizeOverride("font_size", 14);
        passiveTooltipDesc.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        col.AddChild(passiveTooltipDesc);

        AddChild(passiveTooltipCard);
    }

    void ShowPassiveTooltip(Passive p, Control icon)
    {
        if (passiveTooltipCard == null) return;
        passiveTooltipIcon.Texture = LoadTexture(LoungeModalUI.PassiveFramePath(p));
        passiveTooltipTitle.Text = PassiveCatalog.Name(p);
        passiveTooltipDesc.Text = PassiveCatalog.Description(p);

        const float cardW = 420f;
        const float cardH = 108f;
        Vector2 vpSize = GetViewport().GetVisibleRect().Size;
        Rect2 iconRect = icon != null && IsInstanceValid(icon)
            ? icon.GetGlobalRect()
            : new Rect2(vpSize.X - 102f, 150f, 76f, 76f);

        float right = Mathf.Clamp(iconRect.Position.X - 12f, cardW + 20f, vpSize.X - 110f);
        float top = Mathf.Clamp(iconRect.Position.Y - 12f, 88f, vpSize.Y - cardH - 148f);
        passiveTooltipCard.OffsetLeft = right - cardW;
        passiveTooltipCard.OffsetRight = right;
        passiveTooltipCard.OffsetTop = top;
        passiveTooltipCard.OffsetBottom = top + cardH;
        passiveTooltipCard.Visible = true;
    }

    void HidePassiveTooltip()
    {
        if (passiveTooltipCard != null) passiveTooltipCard.Visible = false;
    }

    /// <summary>Botão compacto com ícone de livro do Almanaque ao lado do DASH (rodapé esquerdo, #61).</summary>
    void BuildCodexWidget()
    {
        codexButton = new Button
        {
            Text = "",
            AnchorLeft = 0f, AnchorRight = 0f, AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = 324f, OffsetRight = 374f, OffsetTop = -68f, OffsetBottom = -22f,
            FocusMode = Control.FocusModeEnum.None,
            TooltipText = "Almanaque do Cassino",
        };
        CasinoUiTheme.StyleButton(codexButton, UiTone.Purple, fontSize: 15, minHeight: 46f);

        var bookIcon = new TextureRect
        {
            Texture = BuildBookIconTexture(),
            AnchorLeft = 0f, AnchorRight = 1f, AnchorTop = 0f, AnchorBottom = 1f,
            OffsetLeft = 8f, OffsetRight = -8f, OffsetTop = 7f, OffsetBottom = -9f,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        codexButton.AddChild(bookIcon);

        codexBadge = CasinoUiTheme.AttachNotificationBadge(codexButton, offsetX: 8f, offsetY: -10f);
        codexButton.Pressed += () =>
        {
            if (LoungeModalUI.IsOpen || SlotMachineUI.IsOpen || CodexUI.IsOpen) return;
            if (GameManager.Instance?.IsBossIntro == true) return; // fecharia a trava por cima do Almanaque
            CodexUI.Open(this, pauseWhileOpen: true);
        };
        AddChild(codexButton);

        codexToast = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            AnchorLeft = 0f, AnchorRight = 0f, AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = 152f, OffsetRight = 680f, OffsetTop = -172f, OffsetBottom = -146f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        codexToast.AddThemeFontSizeOverride("font_size", 15);
        codexToast.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        codexToast.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(codexToast, 4);
        AddChild(codexToast);

        RefreshCodexWidget();
    }

    static Texture2D cachedBookIcon;

    /// <summary>Libera caches estáticos de texturas do HUD ao encerrar o jogo.</summary>
    public static void ClearTextureCache() => cachedBookIcon = null;
    static Texture2D BuildBookIconTexture()
    {
        if (cachedBookIcon != null) return cachedBookIcon;
        // Ícone pixel art 16×16 nítido de um livro de cassino (capa roxa/dourada, páginas creme e fita vermelha)
        string[] art =
        {
            "....GGGGGGGGGG..",
            "...GPPPGGPPPPPG.",
            "..GPPGGPPGGPPPG.",
            "..GPPPGGGGPPPPG.",
            "..GPPPGGGGPPPPG.",
            "..GPPPPPPPPPPPG.",
            "..GPPGGGGGGPPPG.",
            "..GPPPPPPPPPPPG.",
            "..GPPPGGGGPPPPG.",
            "..GPPPPPPPPPPPG.",
            "..GWWWWWWWWWWWG.",
            "..GWCCCCCCCCWWG.",
            "..GWWWWWWWWWWWG.",
            "...GGGGGGGRRGG..",
            "..........RR....",
            "..........R.....",
        };
        var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                Color c = art[y][x] switch
                {
                    'G' => new Color(1.00f, 0.84f, 0.22f, 1f),
                    'P' => new Color(0.50f, 0.20f, 0.78f, 1f),
                    'W' => new Color(0.98f, 0.95f, 0.86f, 1f),
                    'C' => new Color(0.76f, 0.68f, 0.56f, 1f),
                    'R' => new Color(0.98f, 0.22f, 0.34f, 1f),
                    _ => new Color(0f, 0f, 0f, 0f),
                };
                img.SetPixel(x, y, c);
            }
        }
        cachedBookIcon = ImageTexture.CreateFromImage(img);
        return cachedBookIcon;
    }

    void RefreshCodexWidget()
    {
        if (codexBadge != null) codexBadge.SetCount(CodexProgress.UnreadCount);
    }

    void OnCodexDiscoveryNotified(string label, bool fullUnlock, int rewardDollars)
    {
        RefreshCodexWidget();
        if (codexToast == null || !IsInstanceValid(codexToast) || string.IsNullOrEmpty(label)) return;
        string bonus = rewardDollars > 0 ? $"  (clique p/ +${rewardDollars}!)" : string.Empty;
        codexToast.Text = fullUnlock
            ? $"Almanaque: {label}{bonus}"
            : $"Avistado: {label} (derrote 1×)";
        codexToast.Visible = true;
        codexToastTimer = 4.0f;
    }

    void TickCodexToast(float dt)
    {
        if (codexToastTimer <= 0f || codexToast == null) return;
        codexToastTimer -= dt;
        if (codexToastTimer <= 0f) codexToast.Visible = false;
    }

    void RefreshCriticalHpVignette(float dt)
    {
        if (criticalVignette == null) return;
        var gm = GameManager.Instance;
        var player = PlayerController.Instance;
        bool active = gm != null && gm.State == GameState.Playing && !GetTree().Paused &&
            player != null && IsInstanceValid(player) && IsCriticalHp(player.CurrentHp, player.MaxHp);
        criticalVignette.Visible = active;
        if (!active) return;

        float frac = Mathf.Clamp(player.CurrentHp / Mathf.Max(1f, player.MaxHp), 0f, CriticalHpThreshold);
        float urgency = 1f - frac / CriticalHpThreshold; // 0 em 25% -> 1 perto de 0%
        criticalPulsePhase += dt * (4.2f + 3.2f * urgency);
        float pulse = 0.5f + 0.5f * Mathf.Sin(criticalPulsePhase);
        float alpha = Mathf.Lerp(0.30f + 0.25f * urgency, 0.65f + 0.35f * urgency, pulse);
        Color tint = RunState.Has(Passive.SangueFrio)
            ? new Color(1f, 0.22f, 0.42f, alpha)
            : new Color(1f, 0.14f, 0.18f, alpha);
        criticalVignette.Modulate = tint;
    }

    void RefreshDashBadge()
    {
        if (dashBadge == null) return;
        var player = PlayerController.Instance;
        if (player == null || !IsInstanceValid(player)) return;

        float barW = dashBadgeBarBg.Size.X > 1f ? dashBadgeBarBg.Size.X : 138f;
        bool ready = player.IsRollReady;
        bool bluffReady = RunState.IsPerfectBluffReady;
        float progress = ready ? 1f : player.RollCooldownProgress;
        dashBadgeBarFill.OffsetRight = barW * Mathf.Clamp(progress, 0f, 1f);

        if (ready && bluffReady)
        {
            dashBadgeLabel.Text = "DASH · BLEFE!";
            dashBadgeLabel.AddThemeColorOverride("font_color", GameFeel.Gold);
            dashBadgeBarFill.Color = GameFeel.Gold;
            dashBadgeStyle.BorderColor = GameFeel.Gold;
        }
        else if (ready)
        {
            dashBadgeLabel.Text = "DASH [ESPAÇO]";
            dashBadgeLabel.AddThemeColorOverride("font_color", GameFeel.Cyan);
            dashBadgeBarFill.Color = GameFeel.Cyan;
            dashBadgeStyle.BorderColor = GameFeel.Cyan;
        }
        else
        {
            dashBadgeLabel.Text = $"DASH {player.RollCooldownRemaining:0.0}s";
            dashBadgeLabel.AddThemeColorOverride("font_color", new Color(0.74f, 0.72f, 0.84f));
            dashBadgeBarFill.Color = new Color(0.42f, 0.65f, 0.92f);
            dashBadgeStyle.BorderColor = new Color(0.38f, 0.34f, 0.52f, 0.85f);
        }
    }

    void RefreshManualReticle(float dt)
    {
        if (manualReticle == null) return;
        var gm = GameManager.Instance;
        bool show = ShouldShowManualReticle(
            AimSettings.Auto,
            gm?.State ?? GameState.Paused,
            GetTree().Paused,
            gm?.InLounge ?? false,
            IsPointerOverInteractiveUi());
        SetCursorHidden(show);
        manualReticle.Visible = show;
        if (!show) return;

        WeaponInstance current = null;
        if (WeaponSystem != null && IsInstanceValid(WeaponSystem) && WeaponSystem.Weapons.Count > 0)
            current = WeaponSystem.Weapons[Mathf.Clamp(WeaponSystem.Selected, 0, WeaponSystem.Weapons.Count - 1)];

        var vp = GetViewport();
        if (vp == null) return;
        manualReticle.UpdateState(
            vp.GetMousePosition(),
            dt,
            current?.IsReloading ?? false,
            current?.ReloadProgress ?? 1f,
            current?.IsGolden ?? false);
    }

    sealed class DrinkSlotWidget
    {
        public PanelContainer Card;
        public StyleBoxFlat Style;
        public Label KeyLabel;
        public Label StatusLabel;
    }

    HBoxContainer drinkInventoryRow;
    readonly DrinkSlotWidget[] drinkSlotWidgets = new DrinkSlotWidget[DrinkRules.Count];
    static readonly string[] DrinkKeys = { "Z", "X", "C" };
    static readonly string[] DrinkShortNames = { "CURA", "DANO", "VELOCIDADE" };
    static readonly string[] DrinkIconPaths =
    {
        "res://assets/molduras/bar/cura.png",
        "res://assets/molduras/bar/dano.png",
        "res://assets/molduras/bar/velocidade.png",
    };
    static readonly Color[] DrinkSlotColors =
    {
        new Color(0.24f, 0.92f, 0.45f), // Cura: verde
        new Color(0.96f, 0.25f, 0.28f), // Dano: vermelho
        new Color(0.25f, 0.72f, 1.00f), // Velocidade: azul
    };

    void BuildDrinkInventoryBar()
    {
        drinkInventoryRow = new HBoxContainer
        {
            AnchorLeft = 0f, AnchorRight = 0f,
            AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = 152f, OffsetRight = 374f,
            OffsetTop = -140f, OffsetBottom = -76f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        drinkInventoryRow.AddThemeConstantOverride("separation", 8);
        AddChild(drinkInventoryRow);

        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var c = DrinkSlotColors[i];
            var style = new StyleBoxFlat
            {
                BgColor = new Color(c.R * 0.14f, c.G * 0.14f, c.B * 0.14f, 0.90f),
                BorderColor = c,
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 4, ContentMarginBottom = 4,
            };
            var card = new PanelContainer
            {
                CustomMinimumSize = new Vector2(62f, 64f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            card.AddThemeStyleboxOverride("panel", style);

            var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            col.AddThemeConstantOverride("separation", 2);
            card.AddChild(col);

            var topRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            topRow.AddThemeConstantOverride("separation", 4);
            col.AddChild(topRow);

            var icon = new TextureRect
            {
                Texture = LoadTexture(DrinkIconPaths[i]),
                CustomMinimumSize = new Vector2(28f, 28f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            topRow.AddChild(icon);

            var keyLbl = new Label
            {
                Text = DrinkKeys[i],
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                HorizontalAlignment = HorizontalAlignment.Right,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            keyLbl.AddThemeFontSizeOverride("font_size", 13);
            keyLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            keyLbl.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
            topRow.AddChild(keyLbl);

            var statusLbl = new Label
            {
                Text = "",
                HorizontalAlignment = HorizontalAlignment.Center,
                ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            statusLbl.AddThemeFontSizeOverride("font_size", 11);
            statusLbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
            col.AddChild(statusLbl);

            drinkInventoryRow.AddChild(card);
            drinkSlotWidgets[i] = new DrinkSlotWidget
            {
                Card = card,
                Style = style,
                KeyLabel = keyLbl,
                StatusLabel = statusLbl,
            };
        }
        RefreshDrinkInventoryBar();
    }

    void RefreshDrinkInventoryBar()
    {
        if (drinkInventoryRow == null) return;
        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var w = drinkSlotWidgets[i];
            if (w == null) continue;
            var t = (DrinkType)i;
            bool stored = RunState.HasStoredDrink(t);
            bool active = RunState.IsActive(t);
            w.Card.Visible = stored || active;
            if (!w.Card.Visible) continue;

            if (active)
            {
                w.Style.BorderColor = DrinkSlotColors[i];
                w.KeyLabel.Visible = stored;
                w.StatusLabel.Text = $"{Mathf.CeilToInt(RunState.TimeLeft(t))}s";
                w.StatusLabel.AddThemeColorOverride("font_color", DrinkSlotColors[i]);
            }
            else
            {
                w.Style.BorderColor = DrinkSlotColors[i];
                w.KeyLabel.Visible = true;
                w.StatusLabel.Text = DrinkShortNames[i];
                w.StatusLabel.AddThemeColorOverride("font_color", DrinkSlotColors[i]);
            }
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!(e is InputEventKey key) || !key.Pressed || key.Echo) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing || GetTree().Paused) return;
        if (LoungeModalUI.IsOpen || SlotMachineUI.IsOpen || CodexUI.IsOpen) return;

        DrinkType? picked = key.Keycode switch
        {
            Key.Z => DrinkType.Heal,
            Key.X => DrinkType.Damage,
            Key.C => DrinkType.Speed,
            _ => null,
        };
        if (!picked.HasValue) return;

        var t = picked.Value;
        if (gm.InLounge && t != DrinkType.Heal) return; // evita gastar buff de 30s na Sala de Descanso
        if (!RunState.HasStoredDrink(t)) return;
        if (RunState.UseStoredDrink(t))
        {
            var p = PlayerController.Instance;
            if (p != null && IsInstanceValid(p))
                GameFeel.FloatingText(p, p.GlobalPosition + new Vector2(0f, -26f), $"{DrinkRules.Name(t)}!", DrinkSlotColors[(int)t]);
            GetViewport()?.SetInputAsHandled();
        }
    }
}

/// <summary>Retícula neon customizada desenhada sobre o cursor no Modo Manual (#59).</summary>
public partial class ManualReticle : Control
{
    Vector2 pointer;
    float kick;
    float reloadProgress = 1f;
    bool reloading;
    bool golden;

    public void Kick() => kick = 1f;

    public void UpdateState(Vector2 mousePos, float dt, bool isReloading, float progress, bool isGolden)
    {
        pointer = mousePos;
        reloading = isReloading;
        reloadProgress = Mathf.Clamp(progress, 0f, 1f);
        golden = isGolden;
        if (kick > 0f) kick = Mathf.Max(0f, kick - dt * 6.5f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Color accent = reloading
            ? new Color(1f, 0.52f, 0.25f)
            : golden ? GameFeel.Gold : GameFeel.Cyan;
        Color outline = new Color(0.02f, 0.01f, 0.05f, 0.9f);
        float gap = 6f + kick * 7f;
        float len = 9f;

        // Cruz neon com contorno escuro para contraste sobre qualquer carpete/explosão.
        Vector2[] dirs = { Vector2.Right, Vector2.Left, Vector2.Up, Vector2.Down };
        for (int i = 0; i < dirs.Length; i++)
        {
            Vector2 a = pointer + dirs[i] * gap;
            Vector2 b = pointer + dirs[i] * (gap + len);
            DrawLine(a, b, outline, 4.5f, antialiased: true);
            DrawLine(a, b, accent, 2.2f, antialiased: true);
        }

        DrawCircle(pointer, 3.4f, outline);
        DrawCircle(pointer, 2.0f, accent);

        if (reloading)
        {
            float r = 21f;
            DrawArc(pointer, r, 0f, Mathf.Tau, 28, new Color(0.08f, 0.04f, 0.14f, 0.78f), 4.5f, antialiased: true);
            float endAngle = -Mathf.Pi * 0.5f + Mathf.Tau * reloadProgress;
            DrawArc(pointer, r, -Mathf.Pi * 0.5f, endAngle, 28, accent, 2.8f, antialiased: true);
        }
    }
}
