using System.Linq;
using Godot;
using static SandboxWidgets;

public sealed class SandboxDevTab : SandboxTab
{
    public override string Title => "DEV";

    Button hitboxButton, oneHitKillButton;

    protected override void Build(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader("VISUALIZAÇÃO E COMBATE"));
        hitboxButton = MakeButton("", ToggleHitboxes, UiTone.Slate, 12);
        page.AddChild(hitboxButton);
        foreach (var (label, color) in SandboxHitboxOverlay.Legend)
            page.AddChild(MakeLabel($"■ {label}", 12, color));
        oneHitKillButton = MakeButton("", ToggleOneHitKill, UiTone.Slate, 12);
        page.AddChild(oneHitKillButton);

        page.AddChild(MakeSectionHeader("BUILD"));
        page.AddChild(MakeButton("LIMPAR PASSIVAS", ClearPassives, UiTone.Slate, 12));
        page.AddChild(MakeButton("RESETAR BUILD", ResetBuild, UiTone.Crimson, 12));
        page.AddChild(MakeLabel("Resetar volta à arma inicial e zera passivas, atributos, bebidas e Streak.", 11, CasinoUiTheme.TextSecondary));
    }

    public override void Refresh()
    {
        var gm = GameManager.Instance;
        StyleToggle(hitboxButton, "HITBOXES", gm?.IsSandboxHitboxOverlayOn == true);
        StyleToggle(oneHitKillButton, "ONE-HIT KILL", gm?.IsSandboxOneHitKillOn == true);
    }

    static void StyleToggle(Button button, string label, bool on)
    {
        button.Text = $"{label}: {(on ? "ON" : "OFF")}";
        CasinoUiTheme.StyleButton(button, on ? UiTone.Gold : UiTone.Slate, fontSize: 12, minHeight: 34f, padH: 8, padV: 5);
    }

    void ToggleHitboxes()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.SandboxHitboxOverlay = !gm.SandboxHitboxOverlay;
        SandboxHitboxOverlay.Sync(Ui.GetTree().CurrentScene);
        Refresh();
        SetStatus(gm.SandboxHitboxOverlay ? "Hitboxes visíveis" : "Hitboxes ocultas");
    }

    void ToggleOneHitKill()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.SandboxOneHitKill = !gm.SandboxOneHitKill;
        Refresh();
        SetStatus(gm.SandboxOneHitKill ? "One-Hit Kill ATIVADO (inclui bosses)" : "One-Hit Kill DESATIVADO");
    }

    void ClearPassives()
    {
        foreach (var passive in RunState.Passives.ToArray()) RunState.RemovePassive(passive);
        SetStatus("Passivas removidas");
    }

    void ResetBuild()
    {
        RunState.Reset();
        GameManager.Instance?.ResetStreak();
        var player = PlayerController.Instance;
        if (player != null && GodotObject.IsInstanceValid(player))
        {
            player.GetNodeOrNull<WeaponSystem>("WeaponSystem")?.SandboxResetWeapons();
            player.AplicarPersonagemSelecionado();
            player.DebugSetHp(player.MaxHp);
        }
        SetStatus("Build resetada");
    }
}
