using Godot;
using static SandboxWidgets;

public sealed class SandboxAchievementsTab : SandboxTab
{
    public override string Title => "CONQUISTAS";

    Label achievementsSummaryLabel;

    protected override void Build(VBoxContainer page)
    {
        var isoCard = new PanelContainer();
        CasinoUiTheme.StyleCard(isoCard, new Color(0.42f, 0.34f, 0.65f, 0.85f), new Color(0.08f, 0.05f, 0.14f, 0.94f), padH: 10, padV: 8, radius: 9);
        page.AddChild(isoCard);
        var isoCol = new VBoxContainer();
        isoCol.AddThemeConstantOverride("separation", 4);
        isoCard.AddChild(isoCol);
        isoCol.AddChild(CasinoUiTheme.MakeSectionHeader("ISOLAMENTO DO SANDBOX ATIVO", CasinoUiTheme.Cyan, 13));
        var isoBody = MakeLabel(
            "Previews são 100% simulados: nunca gravam conquistas, Vouchers, Lore ou $ no save real.",
            13, new Color(0.86f, 0.84f, 0.94f));
        isoBody.AddThemeConstantOverride("line_spacing", 3);
        isoCol.AddChild(isoBody);

        page.AddChild(MakeSectionHeader("PREVIEW DE TOASTS & ÁUDIO (#130)"));
        page.AddChild(MakeButton("Conquista Normal (+$150)", () =>
        {
            var def = AchievementCatalog.Get("ach_alquimista_do_cassino");
            AchievementToastOverlay.Instance?.ShowPreviewAchievement(def);
            SetStatus("Preview: Conquista Normal (sem gravar save)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Conquista Secreta (??? + Voucher)", () =>
        {
            var def = AchievementCatalog.Get("ach_casa_sempre_vence");
            AchievementToastOverlay.Instance?.ShowPreviewAchievement(def);
            SetStatus("Preview: Conquista Secreta (sem gravar save)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Voucher Grátis da Loja", () =>
        {
            AchievementToastOverlay.Instance?.ShowPreviewVoucher(VoucherKind.General, convertedToDollars: false);
            SetStatus("Preview: Voucher Grátis da Loja");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Voucher Convertido (+$300)", () =>
        {
            AchievementToastOverlay.Instance?.ShowPreviewVoucher(VoucherKind.CharacterPassive, convertedToDollars: true);
            SetStatus("Preview: Conversão automática de Voucher (+$300)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Missão de Personagem (50/50)", () =>
        {
            var mission = AchievementCatalog.GetUnlockMission("unlock_barman_cliente_recorrente");
            AchievementToastOverlay.Instance?.ShowPreviewUnlockMission(mission);
            SetStatus("Preview: Missão de Desbloqueio Gratuito (#125)");
        }, UiTone.Slate, 13));

        page.AddChild(MakeButton("Fila Múltipla (3 Toasts em sequência)", () =>
        {
            var overlay = AchievementToastOverlay.Instance;
            if (overlay == null) return;
            overlay.ShowPreviewAchievement(AchievementCatalog.Get("ach_cortem_a_cabeca"));
            overlay.ShowPreviewAchievement(AchievementCatalog.Get("ach_cara_e_a_coragem"));
            overlay.ShowPreviewVoucher(VoucherKind.General, convertedToDollars: true);
            SetStatus("Preview: fila de 3 toasts em sequência");
        }, UiTone.Purple, 13));

        var infoCard = new PanelContainer();
        CasinoUiTheme.StyleCard(infoCard, new Color(0.48f, 0.38f, 0.72f, 0.85f), new Color(0.08f, 0.05f, 0.14f, 0.94f), padH: 10, padV: 8, radius: 9);
        page.AddChild(infoCard);
        var infoCol = new VBoxContainer();
        infoCol.AddThemeConstantOverride("separation", 5);
        infoCard.AddChild(infoCol);
        infoCol.AddChild(MakeSectionHeader("TELEMETRIA & SAVE REAL (SOMENTE LEITURA)"));
        achievementsSummaryLabel = MakeLabel("Carregando...", 13, CasinoUiTheme.TextPrimary);
        achievementsSummaryLabel.AddThemeConstantOverride("line_spacing", 4);
        infoCol.AddChild(achievementsSummaryLabel);
    }

    public override void Tick() => RefreshAchievementsInfo();

    void RefreshAchievementsInfo()
    {
        if (achievementsSummaryLabel == null) return;
        var gm = GameManager.Instance;
        string charId = gm?.SelectedCharacterId ?? "dicehead";
        string bossState = AchievementEngine.ActiveBossKind == BossKind.None
            ? "Nenhum"
            : $"{AchievementEngine.ActiveBossKind} ({(AchievementEngine.TookDamageDuringBossFight ? "sofreu dano" : "intocável")})";
        int cp8Unlocked = CodexProgress.AchievementUnlockedCount("8");
        int totalUnlocked = CodexProgress.AchievementUnlockedCount();
        int drinksTotal = CodexProgress.GetGlobalCounter("drinks_bought_total");
        int shopTotal = CodexProgress.GetGlobalCounter("shop_dollars_spent_total");
        int killsTotal = CodexProgress.GetGlobalCounter("enemies_killed_total");

        achievementsSummaryLabel.Text =
            $"Personagem: {charId}\n" +
            $"Sessão (Sandbox): {AchievementEngine.RunDrinksUsed} bebidas · {AchievementEngine.RunRecycleCount} reciclagens\n" +
            $"Boss ativo: {bossState}\n" +
            $"Save real CP8: {cp8Unlocked}/{AchievementCatalog.Checkpoint8Count} (Total {totalUnlocked}/{AchievementCatalog.TotalCount})\n" +
            $"Vouchers no save: {MetaProgress.GeneralVouchers} Geral · {MetaProgress.CharacterPassiveVouchers} Passiva\n" +
            $"Missões #125: Bar {drinksTotal}/50 · Loja ${shopTotal}/3000 · Abates {killsTotal}/3000";
    }
}
