using Godot;
using static SandboxWidgets;

public sealed class SandboxStatsTab : SandboxTab
{
    public override string Title => "ATRIBUTOS";

    const int StatStepPercent = 10;
    readonly Label[] statLabels = new Label[System.Enum.GetValues(typeof(UpgradeStat)).Length];
    Label streakLabel, titlesLabel;

    protected override void Build(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader($"ATRIBUTOS DA RUN (±{StatStepPercent}% POR CLIQUE)"));
        foreach (UpgradeStat stat in System.Enum.GetValues(typeof(UpgradeStat)))
        {
            var captured = stat;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            page.AddChild(row);
            var label = MakeLabel("", 13, CasinoUiTheme.TextPrimary);
            label.AutowrapMode = TextServer.AutowrapMode.Off;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(label);
            statLabels[(int)stat] = label;
            row.AddChild(MakeSmallButton($"-{StatStepPercent}%", () => ChangeStat(captured, -StatStepPercent), UiTone.Slate));
            row.AddChild(MakeSmallButton($"+{StatStepPercent}%", () => ChangeStat(captured, StatStepPercent), UiTone.Cyan));
        }

        var streakCard = new PanelContainer();
        CasinoUiTheme.StyleCard(streakCard, CasinoUiTheme.Gold, new Color(0.10f, 0.06f, 0.16f, 0.92f), padH: 8, padV: 7, radius: 9);
        page.AddChild(streakCard);

        var streakCol = new VBoxContainer();
        streakCol.AddThemeConstantOverride("separation", 5);
        streakCard.AddChild(streakCol);

        var streakHeaderRow = new HBoxContainer();
        streakHeaderRow.AddThemeConstantOverride("separation", 6);
        streakCol.AddChild(streakHeaderRow);
        streakHeaderRow.AddChild(MakeSectionHeader("STREAK / MÃO QUENTE"));
        streakLabel = MakeLabel("0  ·  ×1,00", 12, CasinoUiTheme.TextPrimary);
        streakLabel.HorizontalAlignment = HorizontalAlignment.Right;
        streakLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        streakHeaderRow.AddChild(streakLabel);

        var streakBtnGrid = new GridContainer { Columns = 2 };
        streakBtnGrid.AddThemeConstantOverride("h_separation", 5);
        streakBtnGrid.AddThemeConstantOverride("v_separation", 4);
        streakCol.AddChild(streakBtnGrid);
        streakBtnGrid.AddChild(MakeCompactButton("0 (×1,00)", () => SetStreak(0), UiTone.Slate));
        streakBtnGrid.AddChild(MakeCompactButton("15 (×1,25)", () => SetStreak(15), UiTone.Cyan));
        streakBtnGrid.AddChild(MakeCompactButton("30 (×1,50)", () => SetStreak(30), UiTone.Purple));
        streakBtnGrid.AddChild(MakeCompactButton("50 · JACKPOT (×2,00)", () => SetStreak(50), UiTone.Gold));

        titlesLabel = MakeLabel("TÍTULOS: nenhum", 11, CasinoUiTheme.TextSecondary);
        titlesLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        streakCol.AddChild(titlesLabel);
    }

    public override void Refresh() => RefreshStats();

    public override void Tick() => RefreshStreak();

    static string StatName(UpgradeStat stat) => stat switch
    {
        UpgradeStat.MaxHp => "Vida máx",
        UpgradeStat.MoveSpeed => "Velocidade",
        UpgradeStat.DashCooldown => "Recarga dash",
        UpgradeStat.Damage => "Dano",
        UpgradeStat.Magazine => "Pente",
        UpgradeStat.Reload => "Recarga arma",
        _ => stat.ToString(),
    };

    void ChangeStat(UpgradeStat stat, int percent)
    {
        int current = Mathf.RoundToInt(RunState.Bonus(stat) * 100f);
        int delta = Mathf.Max(percent, -current);
        if (delta == 0) return;
        RunState.AddRawBonus(stat, delta / 100f);
        RefreshStats();
        int updated = Mathf.RoundToInt(RunState.Bonus(stat) * 100f);
        SetStatus($"{StatName(stat)}: +{updated}%");
    }

    void RefreshStats()
    {
        foreach (UpgradeStat stat in System.Enum.GetValues(typeof(UpgradeStat)))
        {
            var label = statLabels[(int)stat];
            if (label != null) label.Text = $"{StatName(stat)}: +{Mathf.RoundToInt(RunState.Bonus(stat) * 100f)}%";
        }
    }

    void SetStreak(int streak)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.SetStreak(streak);
        RefreshStreak();
        SetStatus($"Streak definido como {gm.StreakCount} (×{gm.StreakMultiplier:0.00}, sem gravar)");
    }

    void RefreshStreak()
    {
        var gm = GameManager.Instance;
        if (gm == null || streakLabel == null) return;
        streakLabel.Text = $"{gm.StreakCount}  ·  ×{gm.StreakMultiplier:0.00}";

        var sb = new System.Text.StringBuilder();
        sb.Append("TÍTULOS: ");
        bool first = true;
        foreach (var t in CodexProgress.GrantedTitles)
        {
            if (!first) sb.Append("  ·  ");
            first = false;
            sb.Append(t);
        }
        if (first) sb.Append("nenhum");
        titlesLabel.Text = sb.ToString();
    }
}
