using Godot;
using static SandboxWidgets;

public sealed class SandboxPassivesTab : SandboxTab
{
    public override string Title => "PASSIVAS";

    readonly Button[] passiveButtons = new Button[PassiveCatalog.Count];
    readonly Label[] passiveLabels = new Label[PassiveCatalog.Count];

    protected override void Build(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader("PASSIVAS DA ROLETA (CLIQUE LIGA/DESLIGA)"));
        for (int i = 0; i < PassiveCatalog.Count; i++)
        {
            var passive = (Passive)i;
            var (button, lbl) = MakeEntityButtonWithLabel(
                PassiveCatalog.Name(passive),
                CasinoUiTheme.LoadTexture(LoungeModalUI.PassiveFramePath(passive)),
                () => TogglePassive(passive),
                UiTone.Slate,
                30);
            page.AddChild(button);
            passiveButtons[i] = button;
            passiveLabels[i] = lbl;
            var evoLines = WeaponEvolutionCatalog.DescribeRecipeLinesForPassive(passive);
            for (int r = 0; r < evoLines.Count; r++)
            {
                var evoLabel = MakeLabel($"◆ Evolui: {evoLines[r]}", 11, WeaponEvolutionCatalog.DiamondBright);
                evoLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
                page.AddChild(evoLabel);
            }
            var description = MakeLabel(PassiveCatalog.Description(passive), 11, CasinoUiTheme.TextSecondary);
            page.AddChild(description);
        }
    }

    public override void Refresh() => RefreshPassives();

    void TogglePassive(Passive passive)
    {
        bool had = RunState.Has(passive);
        if (had) RunState.RemovePassive(passive);
        else RunState.AddPassive(passive);
        RefreshPassives();
        SetStatus($"{PassiveCatalog.Name(passive)} {(had ? "desligada" : "ligada")}");
    }

    void RefreshPassives()
    {
        for (int i = 0; i < passiveButtons.Length; i++)
        {
            var button = passiveButtons[i];
            if (button == null) continue;
            bool on = RunState.Has((Passive)i);
            CasinoUiTheme.StyleOptionCardButton(button, on ? CasinoUiTheme.Gold : new Color(0.42f, 0.34f, 0.65f, 0.78f), highlighted: on);
            if (passiveLabels[i] != null)
            {
                passiveLabels[i].Text = on ? $"✓ {PassiveCatalog.Name((Passive)i)}" : PassiveCatalog.Name((Passive)i);
                passiveLabels[i].AddThemeColorOverride("font_color", on ? CasinoUiTheme.GoldBright : CasinoUiTheme.TextPrimary);
            }
        }
    }
}
