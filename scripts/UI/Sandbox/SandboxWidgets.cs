using System.Collections.Generic;
using Godot;

public static class SandboxWidgets
{
    static readonly Dictionary<string, Texture2D> frameCache = new Dictionary<string, Texture2D>();

    public static Label MakeLabel(string text, int size, Color color)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }

    public static Label MakeSectionHeader(string text) => CasinoUiTheme.MakeSectionHeader(text, CasinoUiTheme.Gold, 13);

    public static Button MakeButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate, int fontSize = 13)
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

    public static Button MakeSmallButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate)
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

    public static Button MakeCompactButton(string text, System.Action onPressed, UiTone tone = UiTone.Slate)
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

    public static TextureRect MakeThumb(Texture2D tex, int size) => new TextureRect
    {
        Texture = tex,
        CustomMinimumSize = new Vector2(size, size),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public static Button MakeEntityButton(string text, Texture2D icon, System.Action onPressed, UiTone tone, int iconSize)
    {
        var (btn, _) = MakeEntityButtonWithLabel(text, icon, onPressed, tone, iconSize);
        return btn;
    }

    public static (Button Button, Label Label) MakeEntityButtonWithLabel(string text, Texture2D icon, System.Action onPressed, UiTone tone, int iconSize)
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

    public static Texture2D LoadFirstFrame(string path, int fw, int fh)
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

    public static Texture2D EnemyIcon(EnemyKind kind) => kind switch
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

    public static Texture2D BossIcon(BossKind boss) => boss switch
    {
        BossKind.Rainha => LoadFirstFrame("res://assets/sprites/spritesheet_rainha_frente.png", 32, 51),
        BossKind.Rei => LoadFirstFrame("res://assets/sprites/spritesheet_tigre_frente.png", 32, 51),
        BossKind.MaquinaCacaNiquel => LoadFirstFrame("res://assets/sprites/spritesheet_niquel_frente.png", 32, 61),
        _ => null,
    };
}
