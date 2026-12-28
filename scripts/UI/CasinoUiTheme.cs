using System.Collections.Generic;
using Godot;

/// <summary>Tons cromáticos dos botões 3D chanfrados do tema Cassino Neon (#60).</summary>
public enum UiTone
{
    Gold,
    Purple,
    Cyan,
    Crimson,
    Emerald,
    Slate,
    Tab,
    TabActive,
}

/// <summary>Badge circular numérico (estilo Supercell) fixado no canto superior direito de um botão/aba.</summary>
public sealed class NotificationBadge
{
    public PanelContainer Root { get; }
    public Label CountLabel { get; }

    public NotificationBadge(PanelContainer root, Label countLabel)
    {
        Root = root;
        CountLabel = countLabel;
    }

    public void SetCount(int count)
    {
        if (Root == null || !GodotObject.IsInstanceValid(Root)) return;
        Root.Visible = count > 0;
        if (count > 0 && CountLabel != null && GodotObject.IsInstanceValid(CountLabel))
            CountLabel.Text = count > 99 ? "99+" : count.ToString();
    }
}

/// <summary>
/// Sistema visual unificado do jogo (issue #60): botões 3D chanfrados com contorno de alto contraste,
/// cartões com borda neon e sombra suave, keycaps táteis, pílulas de atributo e badges numéricos circulares.
/// </summary>
public static class CasinoUiTheme
{
    public static readonly Color PanelBg = new Color(0.08f, 0.03f, 0.14f, 0.96f);
    public static readonly Color CardBg = new Color(0.13f, 0.06f, 0.22f, 0.96f);
    public static readonly Color CardBgDark = new Color(0.09f, 0.04f, 0.16f, 0.95f);

    public static readonly Color TextPrimary = new Color(0.98f, 0.97f, 1.00f);
    public static readonly Color TextSecondary = new Color(0.87f, 0.85f, 0.96f);
    public static readonly Color TextMuted = new Color(0.70f, 0.66f, 0.82f);

    public static readonly Color Gold = new Color(1.00f, 0.84f, 0.20f);
    public static readonly Color GoldBright = new Color(1.00f, 0.93f, 0.48f);
    public static readonly Color Cyan = new Color(0.32f, 0.95f, 1.00f);
    public static readonly Color Magenta = new Color(0.95f, 0.36f, 0.84f);
    public static readonly Color Emerald = new Color(0.36f, 0.96f, 0.56f);
    public static readonly Color Crimson = new Color(1.00f, 0.34f, 0.42f);
    public static readonly Color PurpleAccent = new Color(0.66f, 0.44f, 1.00f);

    static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    static SystemFont boldFont;
    static SystemFont heavyFont;

    /// <summary>
    /// Cadeia explícita de fontes de sistema. O Windows resolve por Segoe UI/Segoe UI Symbol e o Linux cai
    /// para Noto/DejaVu Sans, garantindo os glifos decorativos (★ ▶ ● ✓ — × · ♠ ♥ ♦ ♣) nos dois sistemas.
    /// </summary>
    static readonly string[] SystemFontNames =
    {
        "Segoe UI", "Segoe UI Symbol", "Noto Sans", "Noto Sans Symbols2", "DejaVu Sans", "Arial", "Liberation Sans",
    };

    static SystemFont CreateSystemFont(int weight) => new SystemFont
    {
        FontNames = SystemFontNames,
        FontWeight = weight,
        AllowSystemFallback = true,
    };

    public static Font BoldFont => boldFont ??= CreateSystemFont(800);
    public static Font HeavyFont => heavyFont ??= CreateSystemFont(900);

    public static void ClearTextureCache() => texCache.Clear();

    public static Texture2D LoadTexture(string resPath)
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

    public static void StylePanel(PanelContainer panel, Color borderColor, int marginH = 30, int marginV = 22, float bgAlpha = 0.96f)
    {
        if (panel == null) return;
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(PanelBg.R, PanelBg.G, PanelBg.B, bgAlpha),
            BorderColor = borderColor,
            BorderWidthLeft = 3, BorderWidthRight = 3, BorderWidthTop = 3, BorderWidthBottom = 6,
            CornerRadiusTopLeft = 16, CornerRadiusTopRight = 16, CornerRadiusBottomLeft = 16, CornerRadiusBottomRight = 16,
            ContentMarginLeft = marginH, ContentMarginRight = marginH, ContentMarginTop = marginV, ContentMarginBottom = marginV,
            ShadowColor = new Color(0f, 0f, 0f, 0.62f),
            ShadowSize = 18,
            ShadowOffset = new Vector2(0f, 6f),
        });
    }

    public static void StyleCard(PanelContainer card, Color borderColor, Color? bgColor = null, int padH = 16, int padV = 12, int radius = 12)
    {
        if (card == null) return;
        card.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = bgColor ?? CardBg,
            BorderColor = borderColor,
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 4,
            CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius,
            ContentMarginLeft = padH, ContentMarginRight = padH, ContentMarginTop = padV, ContentMarginBottom = padV,
            ShadowColor = new Color(0f, 0f, 0f, 0.35f),
            ShadowSize = 8,
            ShadowOffset = new Vector2(0f, 3f),
        });
    }

    public static void StyleButton(Button btn, UiTone tone, int fontSize = 24, float minHeight = 52f, int padH = 18, int padV = 7)
    {
        if (btn == null) return;
        btn.Flat = false;
        btn.FocusMode = Control.FocusModeEnum.None;
        if (minHeight > 0f && btn.CustomMinimumSize.Y < minHeight)
            btn.CustomMinimumSize = new Vector2(btn.CustomMinimumSize.X, minHeight);

        var (bg, hover, pressed, border, textColor) = PaletteFor(tone);
        int radius = (tone == UiTone.Tab || tone == UiTone.TabActive) ? 10 : 12;
        int bevel = (tone == UiTone.Tab || tone == UiTone.TabActive) ? 4 : (minHeight <= 30f ? 3 : 5);

        btn.AddThemeStyleboxOverride("normal", MakeBevelBox(bg, border, radius, bevel, padH: padH, padV: padV));
        btn.AddThemeStyleboxOverride("hover", MakeBevelBox(hover, border.Lightened(0.22f), radius, bevel, padH: padH, padV: padV));
        btn.AddThemeStyleboxOverride("pressed", MakeBevelBox(pressed, border, radius, 2, padH: padH, padV: padV + 1));
        btn.AddThemeStyleboxOverride("disabled", MakeBevelBox(
            new Color(0.11f, 0.08f, 0.16f, 0.78f),
            new Color(0.28f, 0.24f, 0.36f, 0.65f),
            radius, 3, padH: padH, padV: padV));

        btn.AddThemeFontSizeOverride("font_size", fontSize);
        btn.AddThemeFontOverride("font", HeavyFont);
        btn.AddThemeColorOverride("font_color", textColor);
        btn.AddThemeColorOverride("font_hover_color", Colors.White);
        btn.AddThemeColorOverride("font_pressed_color", TextPrimary);
        btn.AddThemeColorOverride("font_disabled_color", new Color(0.55f, 0.52f, 0.64f));
        btn.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.02f, 0.09f, 0.95f));
        btn.AddThemeConstantOverride("outline_size", fontSize >= 24 ? 5 : 4);
    }

    public static void StyleOptionCardButton(Button btn, Color accentBorder, bool highlighted = false)
    {
        if (btn == null) return;
        btn.Flat = false;
        btn.FocusMode = Control.FocusModeEnum.None;
        Color bg = highlighted ? new Color(0.19f, 0.11f, 0.28f, 0.97f) : new Color(0.12f, 0.05f, 0.20f, 0.96f);
        Color hover = bg.Lightened(0.12f);
        Color pressed = bg.Darkened(0.14f);

        btn.AddThemeStyleboxOverride("normal", MakeBevelBox(bg, accentBorder, 14, 5, padH: 10, padV: 10));
        btn.AddThemeStyleboxOverride("hover", MakeBevelBox(hover, accentBorder.Lightened(0.25f), 14, 5, padH: 10, padV: 10));
        btn.AddThemeStyleboxOverride("pressed", MakeBevelBox(pressed, accentBorder, 14, 2, padH: 10, padV: 12));
        btn.AddThemeStyleboxOverride("disabled", MakeBevelBox(
            new Color(0.08f, 0.04f, 0.13f, 0.86f),
            new Color(accentBorder.R * 0.45f, accentBorder.G * 0.45f, accentBorder.B * 0.45f, 0.65f),
            14, 3, padH: 10, padV: 10));
    }

    static StyleBoxFlat MakeBevelBox(Color bg, Color border, int radius, int bottomBevel, int padH, int padV) => new StyleBoxFlat
    {
        BgColor = bg,
        BorderColor = border,
        BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = bottomBevel,
        CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius,
        ContentMarginLeft = padH, ContentMarginRight = padH,
        ContentMarginTop = padV + Mathf.Max(0, bottomBevel - 2),
        ContentMarginBottom = padV,
        ShadowColor = new Color(0f, 0f, 0f, 0.42f),
        ShadowSize = 6,
        ShadowOffset = new Vector2(0f, 3f),
    };

    static (Color bg, Color hover, Color pressed, Color border, Color text) PaletteFor(UiTone tone) => tone switch
    {
        UiTone.Gold => (
            new Color(0.86f, 0.56f, 0.06f, 0.98f),
            new Color(0.98f, 0.68f, 0.12f, 1.00f),
            new Color(0.68f, 0.42f, 0.04f, 1.00f),
            new Color(1.00f, 0.90f, 0.36f, 1.00f),
            Colors.White),
        UiTone.Cyan => (
            new Color(0.09f, 0.44f, 0.62f, 0.98f),
            new Color(0.14f, 0.58f, 0.78f, 1.00f),
            new Color(0.07f, 0.34f, 0.48f, 1.00f),
            new Color(0.45f, 0.96f, 1.00f, 1.00f),
            Colors.White),
        UiTone.Crimson => (
            new Color(0.56f, 0.09f, 0.18f, 0.98f),
            new Color(0.72f, 0.14f, 0.25f, 1.00f),
            new Color(0.42f, 0.06f, 0.13f, 1.00f),
            new Color(1.00f, 0.42f, 0.48f, 1.00f),
            Colors.White),
        UiTone.Emerald => (
            new Color(0.11f, 0.50f, 0.26f, 0.98f),
            new Color(0.16f, 0.64f, 0.34f, 1.00f),
            new Color(0.08f, 0.38f, 0.20f, 1.00f),
            new Color(0.48f, 1.00f, 0.62f, 1.00f),
            Colors.White),
        UiTone.Purple => (
            new Color(0.32f, 0.13f, 0.52f, 0.98f),
            new Color(0.44f, 0.19f, 0.68f, 1.00f),
            new Color(0.24f, 0.09f, 0.40f, 1.00f),
            new Color(0.78f, 0.54f, 1.00f, 1.00f),
            TextPrimary),
        UiTone.TabActive => (
            new Color(0.38f, 0.16f, 0.58f, 0.98f),
            new Color(0.46f, 0.20f, 0.68f, 1.00f),
            new Color(0.28f, 0.12f, 0.44f, 1.00f),
            Gold,
            GoldBright),
        UiTone.Tab => (
            new Color(0.14f, 0.06f, 0.23f, 0.95f),
            new Color(0.22f, 0.10f, 0.34f, 0.98f),
            new Color(0.11f, 0.05f, 0.19f, 1.00f),
            new Color(0.42f, 0.30f, 0.62f, 0.85f),
            TextSecondary),
        _ => (
            new Color(0.17f, 0.10f, 0.26f, 0.96f),
            new Color(0.25f, 0.16f, 0.37f, 0.98f),
            new Color(0.13f, 0.07f, 0.20f, 1.00f),
            new Color(0.52f, 0.42f, 0.72f, 0.90f),
            TextPrimary),
    };

    public static void ApplyOutline(Label lbl, int outlineSize = 4, bool shadow = true)
    {
        if (lbl == null) return;
        lbl.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.01f, 0.08f, 0.95f));
        lbl.AddThemeConstantOverride("outline_size", outlineSize);
        if (shadow)
        {
            lbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.72f));
            lbl.AddThemeConstantOverride("shadow_offset_x", 2);
            lbl.AddThemeConstantOverride("shadow_offset_y", 2);
        }
    }

    public static void ApplyOutline(RichTextLabel rt, int outlineSize = 3)
    {
        if (rt == null) return;
        rt.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.01f, 0.08f, 0.95f));
        rt.AddThemeConstantOverride("outline_size", outlineSize);
    }

    public static Label MakeTitle(string text, int fontSize = 48, Color? color = null, Color? outlineColor = null, int outlineSize = 8)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeFontOverride("font", HeavyFont);
        l.AddThemeColorOverride("font_color", color ?? Gold);
        l.AddThemeColorOverride("font_outline_color", outlineColor ?? new Color(0.32f, 0.04f, 0.24f, 1f));
        l.AddThemeConstantOverride("outline_size", outlineSize);
        l.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.75f));
        l.AddThemeConstantOverride("shadow_offset_x", 0);
        l.AddThemeConstantOverride("shadow_offset_y", 4);
        return l;
    }

    public static Label MakeSectionHeader(string text, Color? color = null, int fontSize = 18)
    {
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeFontOverride("font", HeavyFont);
        l.AddThemeColorOverride("font_color", color ?? Gold);
        ApplyOutline(l, 4);
        return l;
    }

    /// <summary>Tecla tátil 3D estilo keycap para o guia de controles e tutorial (#60).</summary>
    public static PanelContainer MakeKeycap(string keyText, Color? accent = null)
    {
        Color c = accent ?? Cyan;
        var cap = new PanelContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        cap.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.16f, 0.10f, 0.28f, 0.98f),
            BorderColor = c,
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 4,
            CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7,
            ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 3, ContentMarginBottom = 3,
        });
        var lbl = new Label
        {
            Text = keyText,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        lbl.AddThemeFontSizeOverride("font_size", 14);
        lbl.AddThemeFontOverride("font", HeavyFont);
        lbl.AddThemeColorOverride("font_color", c.Lightened(0.28f));
        ApplyOutline(lbl, 3, shadow: false);
        cap.AddChild(lbl);
        return cap;
    }

    /// <summary>Pílula compacta de atributo (rótulo + valor destacado) para o Resumo da Build e Almanaque.</summary>
    public static PanelContainer MakeStatPill(string label, string value, Color accent)
    {
        var pill = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        pill.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.10f, 0.05f, 0.18f, 0.94f),
            BorderColor = new Color(accent.R, accent.G, accent.B, 0.78f),
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 3,
            CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 5, ContentMarginBottom = 4,
        });
        var row = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddThemeConstantOverride("separation", 6);
        pill.AddChild(row);

        if (!string.IsNullOrWhiteSpace(label))
        {
            var lbl = new Label
            {
                Text = label,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            lbl.AddThemeFontSizeOverride("font_size", 13);
            lbl.AddThemeFontOverride("font", BoldFont);
            lbl.AddThemeColorOverride("font_color", TextSecondary);
            row.AddChild(lbl);
        }

        var val = new Label
        {
            Text = value,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        val.AddThemeFontSizeOverride("font_size", 14);
        val.AddThemeFontOverride("font", HeavyFont);
        val.AddThemeColorOverride("font_color", accent);
        ApplyOutline(val, 3, shadow: false);
        row.AddChild(val);

        return pill;
    }

    /// <summary>
    /// Fixa um badge circular numérico (estilo Supercell) no canto superior direito do controle alvo.
    /// Exibe apenas o número (ex.: "3", "12"), ficando invisível quando a contagem é 0.
    /// </summary>
    public static NotificationBadge AttachNotificationBadge(Control target, float offsetX = 6f, float offsetY = -8f)
    {
        var pill = new PanelContainer
        {
            AnchorLeft = 1f, AnchorRight = 1f,
            AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = -22f + offsetX, OffsetRight = 6f + offsetX,
            OffsetTop = offsetY, OffsetBottom = 26f + offsetY,
            CustomMinimumSize = new Vector2(26f, 26f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 12,
            Visible = false,
        };
        pill.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.95f, 0.16f, 0.26f, 1.00f),
            BorderColor = new Color(1.00f, 0.90f, 0.38f, 1.00f),
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 14, CornerRadiusTopRight = 14, CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14,
            ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 1, ContentMarginBottom = 1,
            ShadowColor = new Color(0f, 0f, 0f, 0.65f),
            ShadowSize = 5,
            ShadowOffset = new Vector2(0f, 2f),
        });

        var lbl = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        lbl.AddThemeFontSizeOverride("font_size", 14);
        lbl.AddThemeFontOverride("font", HeavyFont);
        lbl.AddThemeColorOverride("font_color", Colors.White);
        ApplyOutline(lbl, 3, shadow: false);
        pill.AddChild(lbl);

        target.ClipContents = false;
        target.AddChild(pill);
        return new NotificationBadge(pill, lbl);
    }
}
