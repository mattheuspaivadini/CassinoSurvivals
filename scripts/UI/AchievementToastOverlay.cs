using System.Collections.Generic;
using Godot;

/// <summary>
/// Toast/banner animado de Conquista Desbloqueada, Voucher da Loja e Missão de Desbloqueio (#130).
/// Montado no <see cref="GameManager"/> (Layer 95, ProcessMode = Always) para funcionar em qualquer cena
/// (Arena, Sala de Descanso, Tela Final e Menu/Loja) com fila ordenada sem sobreposição.
/// </summary>
public partial class AchievementToastOverlay : CanvasLayer
{
    public enum ToastKind
    {
        AchievementNormal,
        AchievementSecret,
        VoucherGranted,
        VoucherConverted,
        UnlockMission,
    }

    readonly struct ToastPayload
    {
        public readonly ToastKind Kind;
        public readonly string Header;
        public readonly string Title;
        public readonly string Subtitle;
        public readonly bool IsPreview;

        public ToastPayload(ToastKind kind, string header, string title, string subtitle, bool isPreview)
        {
            Kind = kind;
            Header = header;
            Title = title;
            Subtitle = subtitle;
            IsPreview = isPreview;
        }
    }

    public static AchievementToastOverlay Instance { get; private set; }

    const float HoldDuration = 3.2f;
    const float QueueHoldDuration = 2.45f;
    const float AnimDuration = 0.24f;
    const float CardWidth = 492f;
    const float CardHeight = 108f;

    readonly Queue<ToastPayload> queue = new Queue<ToastPayload>(8);
    PanelContainer card;
    ToastBadgeIcon iconDraw;
    Label headerLabel, queueBadgeLabel, titleLabel, subtitleLabel;
    ColorRect lifeBarTrack, lifeBarFill;
    bool showing;
    float elapsed;
    float activeHoldDuration = HoldDuration;
    ToastPayload current;

    public int QueuedCount => queue.Count + (showing ? 1 : 0);

    public override void _Ready()
    {
        Instance = this;
        Layer = 95;
        ProcessMode = ProcessModeEnum.Always;
        BuildUi();
        CodexProgress.AchievementUnlocked += OnAchievementUnlocked;
        CodexProgress.CharacterUnlockMissionCompleted += OnUnlockMissionCompleted;
        MetaProgress.VouchersConvertedToDollars += OnVouchersConvertedToDollars;
    }

    public override void _ExitTree()
    {
        CodexProgress.AchievementUnlocked -= OnAchievementUnlocked;
        CodexProgress.CharacterUnlockMissionCompleted -= OnUnlockMissionCompleted;
        MetaProgress.VouchersConvertedToDollars -= OnVouchersConvertedToDollars;
        if (Instance == this) Instance = null;
    }

    void BuildUi()
    {
        card = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f,
            AnchorTop = 1f, AnchorBottom = 1f,
            OffsetLeft = -CardWidth * 0.5f, OffsetRight = CardWidth * 0.5f,
            OffsetTop = -(CardHeight + 24f), OffsetBottom = -24f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            Modulate = new Color(1f, 1f, 1f, 0f),
        };
        AddChild(card);

        var outerCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        outerCol.AddThemeConstantOverride("separation", 6);
        card.AddChild(outerCol);

        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        outerCol.AddChild(row);

        iconDraw = new ToastBadgeIcon
        {
            CustomMinimumSize = new Vector2(54f, 54f),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(iconDraw);

        var textCol = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        textCol.AddThemeConstantOverride("separation", 2);
        row.AddChild(textCol);

        var headerRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        headerRow.AddThemeConstantOverride("separation", 6);
        textCol.AddChild(headerRow);

        headerLabel = new Label
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipText = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        headerLabel.AddThemeFontSizeOverride("font_size", 11);
        headerLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        CasinoUiTheme.ApplyOutline(headerLabel, 3, shadow: false);
        headerRow.AddChild(headerLabel);

        queueBadgeLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        queueBadgeLabel.AddThemeFontSizeOverride("font_size", 11);
        queueBadgeLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        queueBadgeLabel.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(queueBadgeLabel, 3, shadow: false);
        headerRow.AddChild(queueBadgeLabel);

        titleLabel = new Label { MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = true };
        titleLabel.AddThemeFontSizeOverride("font_size", 18);
        titleLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        titleLabel.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        CasinoUiTheme.ApplyOutline(titleLabel, 4, shadow: false);
        textCol.AddChild(titleLabel);

        subtitleLabel = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MaxLinesVisible = 2,
            CustomMinimumSize = new Vector2(0f, 18f),
        };
        subtitleLabel.AddThemeFontSizeOverride("font_size", 13);
        subtitleLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        CasinoUiTheme.ApplyOutline(subtitleLabel, 3, shadow: false);
        textCol.AddChild(subtitleLabel);

        lifeBarTrack = new ColorRect
        {
            CustomMinimumSize = new Vector2(0f, 3f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Color = new Color(1f, 1f, 1f, 0.12f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        outerCol.AddChild(lifeBarTrack);

        lifeBarFill = new ColorRect
        {
            AnchorLeft = 0f, AnchorTop = 0f, AnchorBottom = 1f, AnchorRight = 1f,
            Color = CasinoUiTheme.Gold,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        lifeBarTrack.AddChild(lifeBarFill);
    }

    void OnAchievementUnlocked(AchievementDef def)
    {
        if (def == null) return;
        EnqueueAchievement(def, isPreview: false);
    }

    void OnUnlockMissionCompleted(CharacterUnlockMissionDef mission)
    {
        if (mission == null) return;
        Enqueue(new ToastPayload(
            ToastKind.UnlockMission,
            "PERSONAGEM LIBERADO!",
            mission.Name,
            $"Missão concluída ({mission.Target}/{mission.Target}) · Desbloqueio gratuito",
            isPreview: false));
    }

    void OnVouchersConvertedToDollars(int convertedDollars)
    {
        if (convertedDollars <= 0) return;
        ShowClaimedVoucher(VoucherKind.None, convertedDollars);
    }

    /// <summary>Sandbox: preview visual/sonoro de conquista sem gravar nada em save real.</summary>
    public void ShowPreviewAchievement(AchievementDef def)
    {
        if (def == null) return;
        EnqueueAchievement(def, isPreview: true);
    }

    /// <summary>Sandbox: preview visual/sonoro de missão acumulativa de desbloqueio gratuito (#125) sem gravar.</summary>
    public void ShowPreviewUnlockMission(CharacterUnlockMissionDef mission)
    {
        if (mission == null) return;
        Enqueue(new ToastPayload(
            ToastKind.UnlockMission,
            "PERSONAGEM LIBERADO!  ·  PREVIEW",
            mission.Name,
            $"Missão concluída ({mission.Target}/{mission.Target}) · Desbloqueio gratuito",
            isPreview: true));
    }

    /// <summary>Descarta apenas toasts de preview (ex.: ao sair do Sandbox), preservando toasts reais da campanha.</summary>
    public void ClearPreviews()
    {
        if (queue.Count > 0)
        {
            int count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                var item = queue.Dequeue();
                if (!item.IsPreview) queue.Enqueue(item);
            }
        }
        if (showing && current.IsPreview)
            BeginNext();
        else
            UpdateQueueBadge();
    }

    /// <summary>Sandbox: preview visual/sonoro de Voucher da Loja ou conversão em +$300 (sem gravar).</summary>
    public void ShowPreviewVoucher(VoucherKind kind, bool convertedToDollars)
    {
        if (convertedToDollars)
        {
            Enqueue(new ToastPayload(
                ToastKind.VoucherConverted,
                "VOUCHER CONVERTIDO!  ·  PREVIEW",
                $"+${MetaProgress.VoucherConversionDollars} na Loja",
                "Todos os upgrades elegíveis no máximo → conversão automática",
                isPreview: true));
            return;
        }

        string title = kind == VoucherKind.CharacterPassive
            ? "1 Voucher de Passiva de Personagem"
            : "1 Voucher Grátis da Loja";
        string sub = kind == VoucherKind.CharacterPassive
            ? "Vale 1 nível grátis de Passiva Exclusiva (Camada 2)"
            : "Vale 1 nível grátis de qualquer upgrade elegível";
        Enqueue(new ToastPayload(
            ToastKind.VoucherGranted,
            "VOUCHER RECEBIDO!  ·  PREVIEW",
            title,
            sub,
            isPreview: true));
    }

    /// <summary>Dispara toast de Voucher/conversão após resgate real no Almanaque (#131).</summary>
    public void ShowClaimedVoucher(VoucherKind granted, int convertedDollars)
    {
        if (convertedDollars > 0)
        {
            Enqueue(new ToastPayload(
                ToastKind.VoucherConverted,
                "VOUCHER CONVERTIDO!",
                $"+${convertedDollars} na Loja",
                "Upgrades elegíveis já no máximo · convertido automaticamente",
                isPreview: false));
        }
        else if (granted != VoucherKind.None)
        {
            string title = AchievementCatalog.VoucherName(granted);
            string sub = granted == VoucherKind.CharacterPassive
                ? "Disponível na Loja de Personagens (Camada 2)"
                : "Disponível na Loja de Personagens";
            Enqueue(new ToastPayload(
                ToastKind.VoucherGranted,
                "VOUCHER RESGATADO!",
                title,
                sub,
                isPreview: false));
        }
    }

    void EnqueueAchievement(AchievementDef def, bool isPreview)
    {
        string previewTag = isPreview ? "  ·  PREVIEW" : string.Empty;
        string header = (def.IsSecret ? "CONQUISTA SECRETA DESBLOQUEADA!" : "CONQUISTA DESBLOQUEADA!") + previewTag;
        string reward = AchievementCatalog.FormatRewardSummary(def);
        string hint = def.HasClaimableReward ? $"{reward}  ·  Resgate no Almanaque" : $"{reward}  ·  Liberado";
        Enqueue(new ToastPayload(
            def.IsSecret ? ToastKind.AchievementSecret : ToastKind.AchievementNormal,
            header,
            def.Name,
            hint,
            isPreview));
    }

    void Enqueue(ToastPayload payload)
    {
        queue.Enqueue(payload);
        if (!showing)
        {
            BeginNext();
        }
        else
        {
            activeHoldDuration = Mathf.Min(activeHoldDuration, QueueHoldDuration);
            UpdateQueueBadge();
        }
    }

    void UpdateQueueBadge()
    {
        if (queueBadgeLabel == null || !IsInstanceValid(queueBadgeLabel)) return;
        if (queue.Count > 0)
        {
            queueBadgeLabel.Text = $"+{queue.Count}";
            queueBadgeLabel.Visible = true;
        }
        else
        {
            queueBadgeLabel.Visible = false;
        }
    }

    void BeginNext()
    {
        if (queue.Count == 0 || card == null || !IsInstanceValid(card))
        {
            showing = false;
            if (card != null && IsInstanceValid(card)) card.Visible = false;
            UpdateQueueBadge();
            return;
        }

        current = queue.Dequeue();
        showing = true;
        elapsed = 0f;
        activeHoldDuration = queue.Count > 0 ? QueueHoldDuration : HoldDuration;

        ApplyVisualStyle(current);
        UpdateQueueBadge();
        if (lifeBarFill != null && IsInstanceValid(lifeBarFill)) lifeBarFill.AnchorRight = 1f;
        card.Visible = true;
        UpdateCardLayout(0f);

        if (current.Kind == ToastKind.VoucherGranted || current.Kind == ToastKind.VoucherConverted)
            AudioManager.Instance?.PlayVoucherClaim();
        else
            AudioManager.Instance?.PlayAchievementUnlock();
    }

    void ApplyVisualStyle(ToastPayload p)
    {
        Color border, bg, headerCol, subCol;
        switch (p.Kind)
        {
            case ToastKind.AchievementSecret:
                border = WeaponEvolutionCatalog.DiamondBright;
                bg = new Color(0.06f, 0.12f, 0.22f, 0.96f);
                headerCol = WeaponEvolutionCatalog.DiamondBright;
                subCol = new Color(0.84f, 0.96f, 1.00f);
                break;
            case ToastKind.VoucherGranted:
            case ToastKind.VoucherConverted:
                border = CasinoUiTheme.GoldBright;
                bg = new Color(0.14f, 0.09f, 0.03f, 0.96f);
                headerCol = CasinoUiTheme.GoldBright;
                subCol = new Color(0.98f, 0.90f, 0.62f);
                break;
            case ToastKind.UnlockMission:
                border = CasinoUiTheme.Emerald;
                bg = new Color(0.05f, 0.14f, 0.10f, 0.96f);
                headerCol = CasinoUiTheme.Emerald;
                subCol = new Color(0.82f, 1.00f, 0.90f);
                break;
            default:
                border = CasinoUiTheme.Gold;
                bg = new Color(0.09f, 0.05f, 0.16f, 0.96f);
                headerCol = CasinoUiTheme.GoldBright;
                subCol = CasinoUiTheme.Emerald;
                break;
        }

        CasinoUiTheme.StyleCard(card, border, bg, padH: 14, padV: 10, radius: 12);
        headerLabel.Text = p.Header;
        headerLabel.AddThemeColorOverride("font_color", headerCol);
        if (queueBadgeLabel != null && IsInstanceValid(queueBadgeLabel))
            queueBadgeLabel.AddThemeColorOverride("font_color", headerCol);
        titleLabel.Text = p.Title;
        subtitleLabel.Text = p.Subtitle;
        subtitleLabel.AddThemeColorOverride("font_color", subCol);
        if (lifeBarFill != null && IsInstanceValid(lifeBarFill)) lifeBarFill.Color = border;
        iconDraw.Configure(p.Kind, border);
    }

    public override void _Process(double delta)
    {
        if (!showing || card == null || !IsInstanceValid(card)) return;

        elapsed += (float)delta;
        float hold = activeHoldDuration;
        float total = AnimDuration + hold + AnimDuration;
        if (elapsed >= total)
        {
            BeginNext();
            return;
        }

        float alpha;
        float slide;
        float barFrac = 1f;
        if (elapsed < AnimDuration)
        {
            float t = elapsed / AnimDuration;
            float ease = 1f - (1f - t) * (1f - t);
            alpha = ease;
            slide = Mathf.Lerp(26f, 0f, ease);
        }
        else if (elapsed <= AnimDuration + hold)
        {
            alpha = 1f;
            slide = 0f;
            barFrac = Mathf.Clamp(1f - (elapsed - AnimDuration) / hold, 0f, 1f);
        }
        else
        {
            float t = (elapsed - AnimDuration - hold) / AnimDuration;
            float ease = t * t;
            alpha = 1f - ease;
            slide = Mathf.Lerp(0f, 18f, ease);
            barFrac = 0f;
        }

        if (lifeBarFill != null && IsInstanceValid(lifeBarFill)) lifeBarFill.AnchorRight = barFrac;
        card.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(alpha, 0f, 1f));
        UpdateCardLayout(slide);
    }

    void UpdateCardLayout(float slideDownPx)
    {
        // Em resoluções largas (>= 1420px) fica limpo no rodapé central entre o Livro e os Cards de Arma.
        // Em resoluções mais estreitas (ex.: 1280×720) eleva-se acima dos Cards de Arma para zero sobreposição.
        float vpW = IsInsideTree() ? (GetViewport()?.GetVisibleRect().Size.X ?? 1920f) : 1920f;
        float baseBottomMargin = vpW < 1500f ? 136f : 24f;
        float bottom = -baseBottomMargin + slideDownPx;
        card.OffsetLeft = -CardWidth * 0.5f;
        card.OffsetRight = CardWidth * 0.5f;
        card.OffsetTop = bottom - CardHeight;
        card.OffsetBottom = bottom;
    }

    /// <summary>Emblema vetorial nítido desenhado via _Draw() (troféu, estrela secreta, ticket VIP ou coroa).</summary>
    partial class ToastBadgeIcon : Control
    {
        ToastKind kind = ToastKind.AchievementNormal;
        Color accent = CasinoUiTheme.Gold;

        public void Configure(ToastKind k, Color col)
        {
            kind = k;
            accent = col;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 c = Size * 0.5f;
            float r = Mathf.Min(Size.X, Size.Y) * 0.45f;

            // Medalhão de fundo com aro brilhante
            DrawCircle(c, r, new Color(accent.R * 0.20f, accent.G * 0.20f, accent.B * 0.22f, 0.92f));
            DrawArc(c, r, 0f, Mathf.Tau, 32, accent, 2.2f, antialiased: true);
            DrawArc(c, r - 4f, 0f, Mathf.Tau, 28, new Color(accent, 0.40f), 1.2f, antialiased: true);

            switch (kind)
            {
                case ToastKind.AchievementSecret:
                    DrawDiamondStar(c, r * 0.62f, accent);
                    break;
                case ToastKind.VoucherGranted:
                case ToastKind.VoucherConverted:
                    DrawVoucherTicket(c, r * 0.68f, accent);
                    break;
                case ToastKind.UnlockMission:
                    DrawCheckMedal(c, r * 0.56f, accent);
                    break;
                default:
                    DrawTrophy(c, r * 0.58f, accent);
                    break;
            }
        }

        void DrawTrophy(Vector2 c, float s, Color col)
        {
            Color bright = col.Lightened(0.35f);
            // Taça
            var cup = new[]
            {
                c + new Vector2(-s * 0.62f, -s * 0.58f),
                c + new Vector2(s * 0.62f, -s * 0.58f),
                c + new Vector2(s * 0.40f, s * 0.14f),
                c + new Vector2(-s * 0.40f, s * 0.14f),
            };
            DrawColoredPolygon(cup, col);
            // Alças laterais
            DrawArc(c + new Vector2(-s * 0.62f, -s * 0.24f), s * 0.26f, Mathf.Pi * 0.5f, Mathf.Pi * 1.5f, 12, bright, 2.0f);
            DrawArc(c + new Vector2(s * 0.62f, -s * 0.24f), s * 0.26f, -Mathf.Pi * 0.5f, Mathf.Pi * 0.5f, 12, bright, 2.0f);
            // Haste e base
            DrawLine(c + new Vector2(0f, s * 0.14f), c + new Vector2(0f, s * 0.52f), bright, 3.2f);
            DrawRect(new Rect2(c.X - s * 0.48f, c.Y + s * 0.48f, s * 0.96f, s * 0.22f), bright);
            // Brilho interno
            DrawCircle(c + new Vector2(-s * 0.18f, -s * 0.30f), s * 0.11f, new Color(1f, 1f, 1f, 0.72f));
        }

        void DrawDiamondStar(Vector2 c, float s, Color col)
        {
            Color core = col.Lightened(0.45f);
            var star = new[]
            {
                c + new Vector2(0f, -s),
                c + new Vector2(s * 0.32f, -s * 0.32f),
                c + new Vector2(s, 0f),
                c + new Vector2(s * 0.32f, s * 0.32f),
                c + new Vector2(0f, s),
                c + new Vector2(-s * 0.32f, s * 0.32f),
                c + new Vector2(-s, 0f),
                c + new Vector2(-s * 0.32f, -s * 0.32f),
            };
            DrawColoredPolygon(star, col);
            DrawCircle(c, s * 0.24f, core);
        }

        void DrawVoucherTicket(Vector2 c, float s, Color col)
        {
            var rect = new Rect2(c.X - s * 0.85f, c.Y - s * 0.52f, s * 1.70f, s * 1.04f);
            DrawRect(rect, new Color(col, 0.92f));
            DrawRect(rect.Grow(-2.5f), new Color(0.14f, 0.08f, 0.02f, 0.85f), filled: false, width: 1.5f);
            // Recortes laterais de bilhete VIP
            Color bgCut = new Color(0.10f, 0.06f, 0.03f, 1f);
            DrawCircle(new Vector2(rect.Position.X, c.Y), s * 0.22f, bgCut);
            DrawCircle(new Vector2(rect.End.X, c.Y), s * 0.22f, bgCut);
            // Estrela central
            DrawDiamondStar(c, s * 0.34f, new Color(1f, 0.98f, 0.85f));
        }

        void DrawCheckMedal(Vector2 c, float s, Color col)
        {
            Color bright = col.Lightened(0.35f);
            DrawLine(c + new Vector2(-s * 0.55f, s * 0.04f), c + new Vector2(-s * 0.12f, s * 0.48f), bright, 4.0f, antialiased: true);
            DrawLine(c + new Vector2(-s * 0.12f, s * 0.48f), c + new Vector2(s * 0.62f, -s * 0.44f), bright, 4.0f, antialiased: true);
        }
    }
}
