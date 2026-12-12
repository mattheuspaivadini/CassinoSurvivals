using System.Collections.Generic;
using Godot;

/// <summary>
/// Loja Externa (PDF, seção 7): saldo em $ e um cartão com moldura evolutiva (Nv 1..5) por upgrade
/// permanente. Usada na tela final e no Menu Principal.
/// </summary>
public partial class ShopPanel : VBoxContainer
{
    readonly Button[] buyButtons = new Button[MetaProgress.Names.Length];
    readonly TextureRect[] cardIcons = new TextureRect[MetaProgress.Names.Length];
    readonly Label[] cardLevels = new Label[MetaProgress.Names.Length];
    readonly Label[] cardPrices = new Label[MetaProgress.Names.Length];
    readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

    /// <summary>Prefixo do saldo ("LOJA" na tela final; vazio no Menu Principal, que já tem título).</summary>
    public string Title { get; set; } = "LOJA";
    /// <summary>Layout mais compacto para caber entre o resumo e os botões da tela final.</summary>
    public bool Compact { get; set; }
    Label balance;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", Compact ? 8 : 12);

        balance = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        balance.AddThemeFontSizeOverride("font_size", Compact ? 26 : 30);
        balance.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        balance.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        CasinoUiTheme.ApplyOutline(balance, 4);
        AddChild(balance);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", Compact ? 12 : 16);
        AddChild(row);

        Vector2 cardSize = Compact ? new Vector2(216f, 296f) : new Vector2(224f, 344f);
        Vector2 iconSize = Compact ? new Vector2(132f, 132f) : new Vector2(168f, 168f);

        for (int i = 0; i < buyButtons.Length; i++)
        {
            int index = i;
            var b = new Button
            {
                CustomMinimumSize = cardSize,
                FocusMode = FocusModeEnum.None,
                ClipText = false,
            };
            b.Pressed += () =>
            {
                if (MetaProgress.TryBuy((MetaProgress.Upgrade)index)) Refresh();
            };

            var inner = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            inner.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            inner.OffsetLeft = 10f; inner.OffsetRight = -10f;
            inner.OffsetTop = 10f; inner.OffsetBottom = -10f;
            inner.AddThemeConstantOverride("separation", Compact ? 4 : 6);
            b.AddChild(inner);

            var icon = new TextureRect
            {
                CustomMinimumSize = iconSize,
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            inner.AddChild(icon);

            var nameLbl = new Label
            {
                Text = MetaProgress.Names[i],
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            nameLbl.AddThemeFontSizeOverride("font_size", Compact ? 18 : 20);
            nameLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            nameLbl.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
            CasinoUiTheme.ApplyOutline(nameLbl, 3, shadow: false);
            inner.AddChild(nameLbl);

            var lvlLbl = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            lvlLbl.AddThemeFontSizeOverride("font_size", Compact ? 15 : 16);
            lvlLbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
            lvlLbl.AddThemeColorOverride("font_color", CasinoUiTheme.Cyan);
            inner.AddChild(lvlLbl);

            var descLbl = new Label
            {
                Text = MetaProgress.Descriptions[i],
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            descLbl.AddThemeFontSizeOverride("font_size", Compact ? 13 : 14);
            descLbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
            inner.AddChild(descLbl);

            var priceLbl = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            priceLbl.AddThemeFontSizeOverride("font_size", Compact ? 18 : 20);
            priceLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            CasinoUiTheme.ApplyOutline(priceLbl, 3, shadow: false);
            inner.AddChild(priceLbl);

            row.AddChild(b);
            buyButtons[i] = b;
            cardIcons[i] = icon;
            cardLevels[i] = lvlLbl;
            cardPrices[i] = priceLbl;
        }
        Refresh();
    }

    public static string UpgradeFramePath(MetaProgress.Upgrade u, int level)
    {
        string key = u switch
        {
            MetaProgress.Upgrade.Vigor => "vigor",
            MetaProgress.Upgrade.Arsenal => "arsenal",
            MetaProgress.Upgrade.Imortalidade => "imortalidade",
            MetaProgress.Upgrade.Barman => "barman",
            _ => "sorte",
        };
        int clamped = Mathf.Clamp(level, 1, MetaProgress.MaxLevel);
        return $"res://assets/molduras/loja_externa/{key}_{clamped}.png";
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

    public void Refresh()
    {
        if (balance == null) return;
        bool hardcore = MetaProgress.HardcoreRun;
        balance.Text = hardcore
            ? "LOJA BLOQUEADA NO MODO HARDCORE"
            : string.IsNullOrEmpty(Title) ? $"SALDO: ${MetaProgress.Dollars}" : $"{Title}  -  SALDO: ${MetaProgress.Dollars}";
        for (int i = 0; i < buyButtons.Length; i++)
        {
            var u = (MetaProgress.Upgrade)i;
            int lvl = MetaProgress.Level(u), cost = MetaProgress.NextCost(u);
            string price = cost < 0 ? "MÁXIMO" : $"${cost}";
            bool canBuy = !hardcore && cost >= 0 && MetaProgress.Dollars >= cost;

            cardIcons[i].Texture = LoadTexture(UpgradeFramePath(u, lvl));
            cardIcons[i].Modulate = hardcore
                ? new Color(0.45f, 0.45f, 0.5f, 0.7f)
                : lvl == 0
                    ? new Color(0.58f, 0.58f, 0.66f, 0.92f)
                    : Colors.White;

            cardLevels[i].Text = $"Nv {lvl}/{MetaProgress.MaxLevel}";
            cardPrices[i].Text = price;
            cardPrices[i].AddThemeColorOverride("font_color",
                cost < 0 ? CasinoUiTheme.GoldBright
                : canBuy ? CasinoUiTheme.Emerald
                : CasinoUiTheme.Crimson);

            Color border = cost < 0
                ? CasinoUiTheme.Gold
                : canBuy
                    ? CasinoUiTheme.Emerald
                    : new Color(0.45f, 0.36f, 0.62f, 0.78f);
            CasinoUiTheme.StyleOptionCardButton(buyButtons[i], border, highlighted: canBuy || cost < 0);
            buyButtons[i].Disabled = !canBuy;
        }
    }
}
