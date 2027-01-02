using Godot;
using static SandboxWidgets;

public sealed class SandboxWeaponsTab : SandboxTab
{
    public override string Title => "ARMAS";

    protected override void Build(VBoxContainer page)
    {
        var handCard = new PanelContainer();
        CasinoUiTheme.StyleCard(handCard, WeaponEvolutionCatalog.DiamondColor, WeaponEvolutionCatalog.DiamondDarkBg, padH: 8, padV: 7, radius: 9);
        page.AddChild(handCard);

        var handCol = new VBoxContainer();
        handCol.AddThemeConstantOverride("separation", 6);
        handCard.AddChild(handCol);

        var handHeader = CasinoUiTheme.MakeSectionHeader("ARMA NA MÃO (AJUSTE RÁPIDO)", WeaponEvolutionCatalog.DiamondBright, 12);
        handCol.AddChild(handHeader);

        var levelRow = new HBoxContainer();
        levelRow.AddThemeConstantOverride("separation", 4);
        handCol.AddChild(levelRow);
        levelRow.AddChild(MakeCompactButton("Nv 1", () => SetSelectedWeaponLevel(1), UiTone.Slate));
        levelRow.AddChild(MakeCompactButton("-1", () => AdjustSelectedLevelInSandbox(-1), UiTone.Slate));
        levelRow.AddChild(MakeCompactButton("+1", () => AdjustSelectedLevelInSandbox(1), UiTone.Purple));
        levelRow.AddChild(MakeCompactButton("Nv 5", () => SetSelectedWeaponLevel(5), UiTone.Cyan));
        levelRow.AddChild(MakeCompactButton("Nv 10", () => SetSelectedWeaponLevel(10), UiTone.Gold));

        var evolveHandBtn = MakeButton("◆ EVOLUIR NA MÃO (1 CLIQUE)", EvolveSelectedInSandbox, UiTone.Cyan, 12);
        PrestigeCardOverlay.Attach(evolveHandBtn, WeaponPrestigeTier.Diamond, compact: true);
        handCol.AddChild(evolveHandBtn);

        page.AddChild(MakeSectionHeader("ARMAS (2 SLOTS · PEGAR TROCA A DA MÃO)"));
        foreach (string path in WeaponSystem.OfficialWeaponPaths)
        {
            var data = GD.Load<WeaponData>(path);
            if (data == null) continue;
            var card = new PanelContainer();
            CasinoUiTheme.StyleCard(card, new Color(0.42f, 0.34f, 0.65f, 0.72f), CasinoUiTheme.CardBgDark, padH: 8, padV: 5, radius: 8);
            page.AddChild(card);

            var cardCol = new VBoxContainer();
            cardCol.AddThemeConstantOverride("separation", 4);
            card.AddChild(cardCol);

            var titleRow = new HBoxContainer();
            titleRow.AddThemeConstantOverride("separation", 6);
            cardCol.AddChild(titleRow);
            titleRow.AddChild(MakeThumb(CasinoUiTheme.LoadTexture(SlotMachineUI.WeaponFramePath(data)), 24));
            var name = MakeLabel(data.WeaponName, 13, CasinoUiTheme.TextPrimary);
            name.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
            name.AutowrapMode = TextServer.AutowrapMode.Off;
            name.ClipText = true;
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            name.VerticalAlignment = VerticalAlignment.Center;
            titleRow.AddChild(name);

            var btnRow = new HBoxContainer();
            btnRow.AddThemeConstantOverride("separation", 4);
            cardCol.AddChild(btnRow);
            btnRow.AddChild(MakeCompactButton("Pegar", () => GiveWeapon(data, 0), UiTone.Cyan));
            btnRow.AddChild(MakeCompactButton("-1", () => AdjustWeaponLevelInSandbox(data, -1), UiTone.Slate));
            btnRow.AddChild(MakeCompactButton("+1", () => GiveWeapon(data, 1), UiTone.Purple));
            btnRow.AddChild(MakeCompactButton("Nv 10", () => GiveWeapon(data, WeaponInstance.MaxLevel), UiTone.Gold));
            btnRow.AddChild(MakeCompactButton("Evo", () => EvolveWeaponInSandbox(data), UiTone.Emerald));
        }
    }

    static WeaponSystem CurrentWeapons() => PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");

    void GiveWeapon(WeaponData data, int extraLevels)
    {
        var ws = CurrentWeapons();
        if (ws == null) return;
        var owned = ws.Find(data);
        if (owned != null)
        {
            if (extraLevels > 0) ws.AddOrUpgrade(data, extraLevels);
            SetStatus($"{owned.DisplayName} Nv {owned.Level}");
            return;
        }
        int level = Mathf.Max(1, extraLevels);
        if (ws.NeedsSlotReplacement(data)) ws.ReplaceSlot(ws.Selected, data, level, inheritLevel: false);
        else ws.AddOrUpgrade(data, level);
        var equipped = ws.Find(data);
        SetStatus($"Pegou {equipped?.DisplayName ?? data.WeaponName} (Nv {equipped?.Level ?? level})");
    }

    void SetSelectedWeaponLevel(int level)
    {
        var ws = CurrentWeapons();
        if (ws == null || ws.Weapons.Count == 0) return;
        int idx = Mathf.Clamp(ws.Selected, 0, ws.Weapons.Count - 1);
        var current = ws.Weapons[idx];
        var keepEvo = level >= WeaponEvolutionCatalog.MinEvolutionLevel ? current.Evolution : WeaponEvolutionId.None;
        ws.ReplaceSlot(idx, current.Data, level, inheritLevel: false, preserveEvolution: keepEvo);
        SetStatus($"{ws.Weapons[idx].DisplayName} ajustada para Nv {level}");
    }

    void AdjustWeaponLevelInSandbox(WeaponData data, int delta)
    {
        var ws = CurrentWeapons();
        if (ws == null || data == null) return;
        var owned = ws.Find(data);
        if (owned == null)
        {
            SetStatus($"Equipe {data.WeaponName} primeiro para ajustar o nível");
            return;
        }
        if (!ws.SandboxAdjustWeaponLevel(data, delta, out int nextLv))
        {
            SetStatus($"{owned.DisplayName} já está no Nv {nextLv}");
            return;
        }
        var updated = ws.Find(data);
        SetStatus($"{updated?.DisplayName ?? data.WeaponName} → Nv {nextLv}");
    }

    void AdjustSelectedLevelInSandbox(int delta)
    {
        var ws = CurrentWeapons();
        if (ws == null || ws.Weapons.Count == 0) return;
        int idx = Mathf.Clamp(ws.Selected, 0, ws.Weapons.Count - 1);
        AdjustWeaponLevelInSandbox(ws.Weapons[idx].Data, delta);
    }

    void EvolveSelectedInSandbox()
    {
        var ws = CurrentWeapons();
        if (ws == null || !ws.SandboxEvolveSelected(out var spec))
        {
            SetStatus("Arma na mão não possui evolução cadastrada");
            return;
        }
        SetStatus($"Evoluída: {spec.BaseWeaponDisplayName} → {spec.EvolvedName}");
    }

    void EvolveWeaponInSandbox(WeaponData data)
    {
        var ws = CurrentWeapons();
        if (ws == null || !ws.SandboxEvolveWeapon(data, out var spec))
        {
            SetStatus($"{data?.WeaponName ?? "Arma"} não possui evolução cadastrada");
            return;
        }
        SetStatus($"Evoluída (1 clique): {spec.BaseWeaponDisplayName} → {spec.EvolvedName}");
    }
}
