using Godot;
using static SandboxWidgets;

public sealed class SandboxRoomsTab : SandboxTab
{
    public override string Title => "ARENAS";

    protected override void Build(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader("EXECUTAR FASE REAL (1 A 15, COM SANDBOX)"));
        var stageGrid = new GridContainer { Columns = 5 };
        stageGrid.AddThemeConstantOverride("h_separation", 5);
        stageGrid.AddThemeConstantOverride("v_separation", 5);
        page.AddChild(stageGrid);
        for (int s = 1; s <= CampaignRules.TotalStages; s++)
        {
            int capturedStage = s;
            bool isBoss = RoundRules.IsBossRound(s);
            var btn = MakeButton(isBoss ? $"F{s}★" : $"F{s}", () => GameManager.Instance?.SandboxRunStage(capturedStage),
                isBoss ? UiTone.Crimson : UiTone.Cyan, 12);
            btn.CustomMinimumSize = new Vector2(0f, 34f);
            stageGrid.AddChild(btn);
        }
        page.AddChild(MakeButton("ENCERRAR FASE AGORA", Ui.FinishStageNow, UiTone.Gold, 13));
        page.AddChild(MakeLabel("Ao concluir ou encerrar, você permanece livre no mapa escolhido.", 11, CasinoUiTheme.TextSecondary));

        page.AddChild(MakeSectionHeader("SALAS LIVRES (SEM HORDA, MANTÉM A BUILD)"));
        for (int act = 1; act <= 3; act++)
        {
            var theme = CampaignRules.GetActTheme(act);
            page.AddChild(MakeButton($"Ato {act}: {theme.Name}", () => GoToRoom(theme.NormalScenePath), UiTone.Slate, 13));
        }
        page.AddChild(MakeButton("Arena do Boss (Livre)", () => GoToRoom(CampaignRules.BossScenePath), UiTone.Purple, 13));
        page.AddChild(MakeButton("Sala de Descanso", () => GoToRoom(GameManager.LoungeScenePath), UiTone.Emerald, 13));

        page.AddChild(MakeSectionHeader("RECURSOS (PARA AS ESTAÇÕES DA SALA)"));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        page.AddChild(row);
        row.AddChild(MakeButton("+10 fichas", () => Ui.GiveChips(10), UiTone.Gold, 13));
        row.AddChild(MakeButton("+$100", () =>
        {
            GameManager.Instance?.AddDollars(100);
            SetStatus($"$ da run: {GameManager.Instance?.RunDollars}");
        }, UiTone.Emerald, 13));
    }

    void GoToRoom(string scenePath)
    {
        GameManager.Instance?.SandboxGoTo(scenePath);
    }
}
