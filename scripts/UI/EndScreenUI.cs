using System.Collections.Generic;
using System.Text;
using Godot;

/// <summary>
/// Tela de Game Over / Vitória com resumo detalhado da run (#60: fase/ato, abates e build final),
/// resumo de $ (PDF, seção 7: Cash Out e Loja Externa) e a loja de upgrades permanentes.
/// </summary>
public partial class EndScreenUI : CanvasLayer
{
    [Export] public string VictoryTitle { get; set; } = "VOCÊ QUEBROU A BANCA!";
    [Export] public bool ShowShop { get; set; } = true;

    Control panel;
    Label title, stats;
    ShopPanel shop;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; // aparece com o jogo pausado
        panel = GetNode<Control>("Panel");
        title = GetNode<Label>("Panel/Title");
        stats = GetNode<Label>("Panel/Stats");
        panel.Visible = false;
        GameManager.Instance.StateChanged += OnStateChanged;
        title.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        CasinoUiTheme.ApplyOutline(title, 9);
        stats.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        stats.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        CasinoUiTheme.ApplyOutline(stats, 4);

        var restart = GetNode<Button>("Panel/Restart");
        if (ShowShop)
        {
            restart.OffsetTop += 95f;
            restart.OffsetBottom += 95f;
        }
        AddMenuButton(restart); // antes de conectar: a cópia não herda o Pressed de reiniciar
        StyleEndButton(restart, "JOGAR DE NOVO", UiTone.Gold);
        restart.Pressed += GameManager.Instance.Restart;
        if (ShowShop) BuildShop();
    }

    static void StyleEndButton(Button btn, string labelText, UiTone tone)
    {
        if (btn.GetNodeOrNull<ColorRect>("Color") is ColorRect legacyBg) legacyBg.Visible = false;
        if (btn.GetNodeOrNull<Label>("Label") is Label legacyLbl) legacyLbl.Visible = false;
        btn.Flat = false;
        btn.Text = labelText;
        CasinoUiTheme.StyleButton(btn, tone, fontSize: 24, minHeight: 54f);
    }

    /// <summary>Divide a linha do botão de reiniciar: JOGAR DE NOVO à esquerda, MENU PRINCIPAL à direita.</summary>
    void AddMenuButton(Button restart)
    {
        float left = restart.OffsetLeft, right = restart.OffsetRight;
        restart.OffsetRight = (left + right) / 2f - 10f;
        restart.OffsetLeft = restart.OffsetRight - (right - left);
        var menu = (Button)restart.Duplicate((int)(DuplicateFlags.Groups | DuplicateFlags.Scripts | DuplicateFlags.UseInstantiation));
        menu.Name = "MainMenu";
        StyleEndButton(menu, "MENU PRINCIPAL", UiTone.Purple);
        menu.OffsetLeft = (left + right) / 2f + 10f;
        menu.OffsetRight = menu.OffsetLeft + (right - left);
        menu.Pressed += GameManager.Instance.GoToMainMenu;
        panel.AddChild(menu);
    }

    // GameManager é autoload e sobrevive ao reload: desconecta para não chamar um nó liberado.
    public override void _ExitTree()
    {
        if (GameManager.Instance != null) GameManager.Instance.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(int state)
    {
        var s = (GameState)state;
        if (s != GameState.GameOver && s != GameState.Victory) return;
        var gm = GameManager.Instance;
        bool win = s == GameState.Victory;
        title.Text = win ? VictoryTitle : "GAME OVER";
        title.AddThemeColorOverride("font_color", win ? new Color(1f, 0.85f, 0.1f) : new Color(1f, 0.25f, 0.35f));

        var ws = PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        stats.Text = FormatEndStats(gm, win, ws?.Weapons);
        RefreshShop();
        panel.Visible = true;
    }

    /// <summary>Formata o resumo completo da run (fase/ato, abates, $ e build final) para a tela final (#60).</summary>
    public static string FormatEndStats(GameManager gm, bool win, IReadOnlyList<WeaponInstance> weapons)
    {
        int t = (int)gm.Elapsed;
        string stageLabel = gm.CampaignActive
            ? $"Ato {CampaignRules.ForStage(gm.CurrentStage).Act} — Fase {gm.CurrentStage}/{CampaignRules.TotalStages}" + (gm.InLounge && !win ? " (Sala de Descanso)" : string.Empty)
            : "Arena Livre";
        var details = new List<string>(3);
        if (gm.CashedOutChips > 0) details.Add($"{gm.CashedOutChips} ficha(s) x ${GameManager.CashOutPerChip}");
        if (gm.ScoreDollarBonus > 0) details.Add($"+${gm.ScoreDollarBonus} dos pontos");
        if (gm.HardcoreDollarBonus > 0) details.Add($"+${gm.HardcoreDollarBonus} Hardcore (+30%)");
        string cash = details.Count > 0 ? $" ({string.Join(", ", details)})" : string.Empty;
        string hardcore = gm.IsHardcoreMode ? "   ·   MODO HARDCORE" : string.Empty;

        var sb = new StringBuilder(256);
        sb.Append($"{stageLabel}{hardcore}   ·   Tempo: {t / 60}:{t % 60:00}   ·   Pontos: {gm.Score}\n");
        sb.Append($"Ganhou: ${gm.RunDollars}{cash}   ·   Abates: {gm.TotalKills} (Comuns {gm.CommonKills} · Dourados {gm.GoldenKills} · Bosses {gm.BossKills})\n");
        sb.Append($"Armas: {FormatWeaponsLine(weapons)}   ·   Passivas: {FormatPassivesLine()}");
        return sb.ToString();
    }

    static string FormatWeaponsLine(IReadOnlyList<WeaponInstance> weapons)
    {
        if (weapons == null || weapons.Count == 0) return "—";
        var parts = new List<string>(WeaponSystem.MaxSlots);
        int count = Mathf.Min(weapons.Count, WeaponSystem.MaxSlots);
        for (int i = 0; i < count; i++)
        {
            var w = weapons[i];
            if (w?.Data == null) continue;
            string badge = (w.IsGolden && w.IsEvolved) ? "★◆" : w.IsEvolved ? "◆" : w.IsGolden ? "★" : string.Empty;
            parts.Add($"{w.DisplayName} Nv {w.Level}{badge}");
        }
        return parts.Count > 0 ? string.Join(" + ", parts) : "—";
    }

    static string FormatPassivesLine()
    {
        if (RunState.Passives.Count == 0) return "nenhuma";
        var names = new List<string>(RunState.Passives.Count);
        foreach (var p in RunState.Passives) names.Add(PassiveCatalog.Name(p));
        return names.Count <= 4
            ? string.Join(", ", names)
            : $"{string.Join(", ", names.GetRange(0, 4))} (+{names.Count - 4})";
    }

    /// <summary>Sobe título e resumo e encaixa a loja entre eles e o botão de reiniciar.</summary>
    void BuildShop()
    {
        // 5 upgrades com molduras: posiciona título e resumo de 3 linhas (#60) com margem limpa acima da loja compacta (-225).
        title.OffsetTop = -505f;
        title.OffsetBottom = -395f;
        title.AddThemeFontSizeOverride("font_size", 68);
        stats.OffsetTop = -385f;
        stats.OffsetBottom = -238f;
        stats.OffsetLeft = -580f;
        stats.OffsetRight = 580f;
        stats.AddThemeFontSizeOverride("font_size", 19);

        var statsPill = new Panel
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -595f, OffsetRight = 595f, OffsetTop = -392f, OffsetBottom = -234f,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        statsPill.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.03f, 0.15f, 0.90f),
            BorderColor = new Color(1f, 0.84f, 0.20f, 0.65f),
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 4,
            CornerRadiusTopLeft = 12, CornerRadiusTopRight = 12, CornerRadiusBottomLeft = 12, CornerRadiusBottomRight = 12,
        });
        panel.AddChild(statsPill);
        panel.MoveChild(statsPill, stats.GetIndex());

        shop = new ShopPanel
        {
            Compact = true,
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -580f, OffsetRight = 580f, OffsetTop = -225f, OffsetBottom = 165f,
        };
        panel.AddChild(shop);
    }

    void RefreshShop()
    {
        if (shop == null) return;
        var gm = GameManager.Instance;
        bool hideShop = gm != null && (gm.EnemySandboxActive || gm.TutorialActive);
        shop.Visible = !hideShop;
        if (!hideShop) shop.Refresh();
    }
}
