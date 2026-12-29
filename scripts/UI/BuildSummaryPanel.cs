using System.Collections.Generic;
using System.Text;
using Godot;

/// <summary>
/// Painel visual de "Resumo da Build" (issue #60): cartões visuais das armas com ícones reais,
/// pílulas de melhorias acumuladas da run, bebidas ativas, passivas da Roleta e Loja Externa.
/// Usado no Menu de Pausa e no overlay [Tab] do HUD.
/// </summary>
public partial class BuildSummaryPanel : PanelContainer
{
    VBoxContainer contentCol;
    string lastStateKey;
    readonly List<PrestigeCardOverlay> activeOverlays = new();

    public BuildSummaryPanel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CasinoUiTheme.StylePanel(this, CasinoUiTheme.Cyan, marginH: 20, marginV: 16, bgAlpha: 0.96f);

        var outer = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        outer.AddThemeConstantOverride("separation", 10);
        AddChild(outer);

        outer.AddChild(CasinoUiTheme.MakeTitle("RESUMO DA BUILD", 28, CasinoUiTheme.Cyan, new Color(0.04f, 0.14f, 0.24f), 6));

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            MouseFilter = MouseFilterEnum.Pass,
        };
        outer.AddChild(scroll);

        contentCol = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        contentCol.AddThemeConstantOverride("separation", 10);
        scroll.AddChild(contentCol);
    }

    public void Refresh(WeaponSystem ws = null)
    {
        ws ??= PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        var gm = GameManager.Instance;
        IReadOnlyList<WeaponInstance> weapons = ws != null && IsInstanceValid(ws) ? ws.Weapons : null;
        bool hardcore = gm?.IsHardcoreMode == true;

        string stateKey = ComputeStateKey(weapons, hardcore);
        if (stateKey == lastStateKey && contentCol.GetChildCount() > 0)
        {
            foreach (var ov in activeOverlays)
            {
                if (IsInstanceValid(ov))
                {
                    ov.SyncParentStyleNow();
                    ov.QueueRedraw();
                }
            }
            return;
        }
        lastStateKey = stateKey;
        activeOverlays.Clear();

        foreach (Node child in contentCol.GetChildren())
        {
            contentCol.RemoveChild(child);
            child.QueueFree();
        }

        // 1. Armas equipadas com ícone real + estatísticas
        contentCol.AddChild(CasinoUiTheme.MakeSectionHeader("ARMAS EQUIPADAS", CasinoUiTheme.Gold, 16));
        if (weapons != null && weapons.Count > 0)
        {
            int shown = Mathf.Min(weapons.Count, WeaponSystem.MaxSlots);
            for (int i = 0; i < shown; i++)
            {
                var w = weapons[i];
                if (w?.Data == null) continue;
                contentCol.AddChild(MakeWeaponCard(i + 1, w));
            }
        }
        else
        {
            contentCol.AddChild(MakeMutedLabel("Nenhuma arma equipada no momento."));
        }

        // 2. Melhorias da Run em pílulas coloridas
        contentCol.AddChild(CasinoUiTheme.MakeSectionHeader("MELHORIAS DA RUN", CasinoUiTheme.Gold, 16));
        var pillsGrid = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore };
        pillsGrid.AddThemeConstantOverride("h_separation", 8);
        pillsGrid.AddThemeConstantOverride("v_separation", 8);
        contentCol.AddChild(pillsGrid);

        int hpPct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.MaxHp) * 100f);
        int moveEffPct = Mathf.RoundToInt((RunState.MoveSpeedMultiplier - 1f) * 100f);
        int dashPct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.DashCooldown) * 100f);
        int dmgPct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.Damage) * 100f);
        int magPct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.Magazine) * 100f);
        int relPct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.Reload) * 100f);

        pillsGrid.AddChild(CasinoUiTheme.MakeStatPill("HP MÁX", $"+{hpPct}%", CasinoUiTheme.Emerald));
        pillsGrid.AddChild(CasinoUiTheme.MakeStatPill("VEL.", $"+{moveEffPct}%", CasinoUiTheme.Cyan));
        pillsGrid.AddChild(CasinoUiTheme.MakeStatPill("DASH", $"-{dashPct}%", CasinoUiTheme.PurpleAccent));
        pillsGrid.AddChild(CasinoUiTheme.MakeStatPill("DANO", $"+{dmgPct}%", CasinoUiTheme.Crimson));
        pillsGrid.AddChild(CasinoUiTheme.MakeStatPill("PENTE", $"+{magPct}%", CasinoUiTheme.Gold));
        pillsGrid.AddChild(CasinoUiTheme.MakeStatPill("RECARGA", $"-{relPct}%", CasinoUiTheme.Magenta));

        // Bebidas ativas
        var drinksRow = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore };
        drinksRow.AddThemeConstantOverride("h_separation", 8);
        drinksRow.AddThemeConstantOverride("v_separation", 6);
        bool anyDrink = false;
        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var d = (DrinkType)i;
            if (!RunState.IsActive(d)) continue;
            anyDrink = true;
            drinksRow.AddChild(CasinoUiTheme.MakeStatPill(DrinkRules.Name(d).ToUpper(), $"{Mathf.CeilToInt(RunState.TimeLeft(d))}s", CasinoUiTheme.Magenta));
        }
        if (anyDrink) contentCol.AddChild(drinksRow);

        // Loja Externa ou Hardcore
        var metaCard = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        CasinoUiTheme.StyleCard(metaCard, hardcore ? CasinoUiTheme.Crimson : CasinoUiTheme.Emerald,
            CasinoUiTheme.CardBgDark, padH: 12, padV: 8, radius: 9);
        var metaLbl = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
            Text = hardcore
                ? "★ MODO HARDCORE: Loja Externa desativada (status 100% base)."
                : $"Loja Externa · Vigor Nv {MetaProgress.Level(MetaProgress.Upgrade.Vigor)} · Arsenal Nv {MetaProgress.Level(MetaProgress.Upgrade.Arsenal)} · Sorte Nv {MetaProgress.Level(MetaProgress.Upgrade.Sorte)} · Barman Nv {MetaProgress.Level(MetaProgress.Upgrade.Barman)} · Imort. Nv {MetaProgress.Level(MetaProgress.Upgrade.Imortalidade)}",
        };
        metaLbl.AddThemeFontSizeOverride("font_size", 13);
        metaLbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        metaLbl.AddThemeColorOverride("font_color", hardcore ? CasinoUiTheme.Crimson : CasinoUiTheme.Emerald);
        metaCard.AddChild(metaLbl);
        contentCol.AddChild(metaCard);

        // 3. Passivas da Roleta com ícone real + descrição legível
        contentCol.AddChild(CasinoUiTheme.MakeSectionHeader($"PASSIVAS DA ROLETA ({RunState.Passives.Count})", CasinoUiTheme.Magenta, 16));
        if (RunState.Passives.Count == 0)
        {
            contentCol.AddChild(MakeMutedLabel("Nenhuma passiva equipada ainda. Visite a Mesa de Roleta!"));
        }
        else
        {
            foreach (var p in RunState.Passives)
                contentCol.AddChild(MakePassiveRow(p));
        }
    }

    PanelContainer MakeWeaponCard(int slot, WeaponInstance w)
    {
        bool golden = w.IsGolden;
        bool evolved = w.IsEvolved;
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        Color border = (golden && evolved)
            ? WeaponEvolutionCatalog.DiamondGoldColor
            : evolved
                ? WeaponEvolutionCatalog.DiamondColor
                : golden
                    ? CasinoUiTheme.Gold
                    : CasinoUiTheme.Cyan;
        Color bg = (golden && evolved)
            ? WeaponEvolutionCatalog.DiamondGoldBgMid
            : evolved
                ? WeaponEvolutionCatalog.DiamondDarkBg
                : golden
                    ? WeaponEvolutionCatalog.GoldDarkBg
                    : CasinoUiTheme.CardBg;
        CasinoUiTheme.StyleCard(card, border, bg, padH: 12, padV: 8, radius: 10);

        WeaponPrestigeTier prestige = (golden && evolved)
            ? WeaponPrestigeTier.DiamondGold
            : evolved
                ? WeaponPrestigeTier.Diamond
                : golden
                    ? WeaponPrestigeTier.Gold
                    : WeaponPrestigeTier.None;
        if (prestige != WeaponPrestigeTier.None)
            activeOverlays.Add(PrestigeCardOverlay.Attach(card, prestige));

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 12);
        card.AddChild(row);

        var tex = CasinoUiTheme.LoadTexture(SlotMachineUI.WeaponFramePath(w.Data));
        row.AddChild(new TextureRect
        {
            Texture = tex,
            CustomMinimumSize = new Vector2(54f, 54f),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        var col = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        col.AddThemeConstantOverride("separation", 3);
        row.AddChild(col);

        string tag = (golden && evolved)
            ? "  ★◆ EVOLUÍDA"
            : evolved
                ? "  ◆ EVOLUÍDA"
                : golden
                    ? "  ★ DOURADA"
                    : string.Empty;
        var title = new Label
        {
            Text = $"[{slot}] {w.DisplayName}  ·  Nv {w.Level}/{WeaponInstance.MaxLevel}{tag}",
            MouseFilter = MouseFilterEnum.Ignore,
        };
        title.AddThemeFontSizeOverride("font_size", 16);
        title.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        title.AddThemeColorOverride("font_color",
            evolved ? WeaponEvolutionCatalog.DiamondBright : (golden ? CasinoUiTheme.GoldBright : CasinoUiTheme.TextPrimary));
        CasinoUiTheme.ApplyOutline(title, 3, shadow: false);
        col.AddChild(title);

        var stats = new Label
        {
            Text = FormatWeaponStatsLine(w, wideSpacing: true),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        stats.AddThemeFontSizeOverride("font_size", 13);
        stats.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        stats.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        col.AddChild(stats);

        return card;
    }

    static string FormatWeaponStatsLine(WeaponInstance w, bool wideSpacing)
    {
        var (projCount, shotDmg) = EffectiveDisplayDamage(w);
        float rate = 1f / Mathf.Max(0.01f, w.Data.FireIntervalAt(w.Level) / RunState.FireRateMultiplier);
        float reload = w.EffectiveReloadTime();
        string dmgStr = projCount > 1 ? $"{projCount}×{shotDmg:0.#}" : $"{shotDmg:0.#}";
        string sep = wideSpacing ? "   ·   " : " · ";

        if (w.Data.Behavior == WeaponData.WeaponBehavior.Boomerang)
            return $"Dano {dmgStr} (ida+volta){sep}1 em voo{sep}Cd {w.Data.FireInterval:0.00}s";
        if (w.Data.Behavior == WeaponData.WeaponBehavior.MeleeArc)
            return $"Dano {dmgStr}{sep}Fôlego {w.MagazineSize}{sep}{rate:0.0}/s{sep}Pausa {reload:0.00}s";
        return $"Dano {dmgStr}{sep}Pente {w.MagazineSize}{sep}{rate:0.0}/s{sep}Rec. {reload:0.00}s";
    }

    static PanelContainer MakePassiveRow(Passive p)
    {
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        CasinoUiTheme.StyleCard(card, CasinoUiTheme.PurpleAccent, CasinoUiTheme.CardBg, padH: 10, padV: 7, radius: 10);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10);
        card.AddChild(row);

        var tex = CasinoUiTheme.LoadTexture(LoungeModalUI.PassiveFramePath(p));
        row.AddChild(new TextureRect
        {
            Texture = tex,
            CustomMinimumSize = new Vector2(44f, 44f),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 2);
        row.AddChild(col);

        var name = new Label { Text = PassiveCatalog.Name(p), MouseFilter = MouseFilterEnum.Ignore };
        name.AddThemeFontSizeOverride("font_size", 15);
        name.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        name.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(name, 3, shadow: false);
        col.AddChild(name);

        var desc = new Label
        {
            Text = PassiveCatalog.Description(p),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        desc.AddThemeFontSizeOverride("font_size", 13);
        desc.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        col.AddChild(desc);

        return card;
    }

    static Label MakeMutedLabel(string text)
    {
        var lbl = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        lbl.AddThemeFontSizeOverride("font_size", 14);
        lbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextMuted);
        return lbl;
    }

    static (int Projectiles, float PerProjectileDamage) EffectiveDisplayDamage(WeaponInstance w)
    {
        float dmg = w.Data.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, RunState.WeaponDamageBonus(w.SlotIndex), 1f);
        if (w.Evolution == WeaponEvolutionId.PistolasGemeas)
            return (WeaponEvolutionCatalog.TwinPistolsProjectileCount, dmg * WeaponEvolutionCatalog.TwinPistolsDamageMultiplier);
        return (Mathf.Max(1, w.Data.ProjectilesPerShot), dmg);
    }

    /// <summary>Chave leve do estado visível do painel para evitar reconstruir cards a cada 80ms enquanto [Tab] está pressionado.</summary>
    static string ComputeStateKey(IReadOnlyList<WeaponInstance> weapons, bool hardcore)
    {
        var sb = new StringBuilder(256);
        if (weapons != null)
        {
            int shown = Mathf.Min(weapons.Count, WeaponSystem.MaxSlots);
            sb.Append('W').Append(shown);
            for (int i = 0; i < shown; i++)
            {
                var w = weapons[i];
                if (w?.Data == null) { sb.Append("|null"); continue; }
                var (projCount, shotDmg) = EffectiveDisplayDamage(w);
                float rate = 1f / Mathf.Max(0.01f, w.Data.FireIntervalAt(w.Level) / RunState.FireRateMultiplier);
                float reload = w.EffectiveReloadTime();
                sb.Append('|').Append(w.Data.ResourcePath)
                    .Append(':').Append(w.DisplayName)
                    .Append(':').Append(w.Level)
                    .Append(':').Append((int)w.Evolution)
                    .Append(':').Append(w.SlotIndex)
                    .Append(':').Append(w.MagazineSize)
                    .Append(':').Append(projCount)
                    .Append(':').Append(Mathf.RoundToInt(shotDmg * 10f))
                    .Append(':').Append(Mathf.RoundToInt(rate * 10f))
                    .Append(':').Append(Mathf.RoundToInt(reload * 100f));
            }
        }
        else
        {
            sb.Append("W0");
        }

        sb.Append("|S")
            .Append(Mathf.RoundToInt(RunState.Bonus(UpgradeStat.MaxHp) * 100f)).Append(',')
            .Append(Mathf.RoundToInt((RunState.MoveSpeedMultiplier - 1f) * 100f)).Append(',')
            .Append(Mathf.RoundToInt(RunState.Bonus(UpgradeStat.DashCooldown) * 100f)).Append(',')
            .Append(Mathf.RoundToInt(RunState.Bonus(UpgradeStat.Damage) * 100f)).Append(',')
            .Append(Mathf.RoundToInt(RunState.Bonus(UpgradeStat.Magazine) * 100f)).Append(',')
            .Append(Mathf.RoundToInt(RunState.Bonus(UpgradeStat.Reload) * 100f));

        sb.Append("|D");
        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var d = (DrinkType)i;
            if (!RunState.IsActive(d)) continue;
            sb.Append(i).Append(':').Append(Mathf.CeilToInt(RunState.TimeLeft(d))).Append(',');
        }

        sb.Append(hardcore ? "|H1" : "|H0");
        if (!hardcore)
        {
            sb.Append(':').Append(MetaProgress.Level(MetaProgress.Upgrade.Vigor))
                .Append(':').Append(MetaProgress.Level(MetaProgress.Upgrade.Arsenal))
                .Append(':').Append(MetaProgress.Level(MetaProgress.Upgrade.Sorte))
                .Append(':').Append(MetaProgress.Level(MetaProgress.Upgrade.Barman))
                .Append(':').Append(MetaProgress.Level(MetaProgress.Upgrade.Imortalidade));
        }

        sb.Append("|P").Append(RunState.Passives.Count);
        foreach (var p in RunState.Passives)
            sb.Append(',').Append((int)p);

        return sb.ToString();
    }

    /// <summary>Formatter puro usado pelos testes automatizados do SelfCheck (#60).</summary>
    public static string FormatSummary(IReadOnlyList<WeaponInstance> weapons, bool hardcore)
    {
        var sb = new StringBuilder(1024);

        sb.Append("[color=#FFD133][b]ARMAS EQUIPADAS[/b][/color]\n");
        if (weapons != null && weapons.Count > 0)
        {
            int shown = Mathf.Min(weapons.Count, WeaponSystem.MaxSlots);
            for (int i = 0; i < shown; i++)
            {
                var w = weapons[i];
                if (w?.Data == null) continue;
                string tag = (w.IsGolden && w.IsEvolved)
                    ? " [color=#FFD133]★◆ EVOLUÍDA[/color]"
                    : w.IsEvolved
                        ? " [color=#38D6FF]◆ EVOLUÍDA[/color]"
                        : w.IsGolden
                            ? " [color=#FFD133]★ DOURADA[/color]"
                            : string.Empty;
                sb.Append($"• [b]Slot {i + 1}: {w.DisplayName}[/b] (Nv {w.Level}/{WeaponInstance.MaxLevel}){tag}\n");
                sb.Append($"   [color=#B8C6DB]{FormatWeaponStatsLine(w, wideSpacing: false)}[/color]\n");
            }
        }
        else
        {
            sb.Append("[color=#9990A8]• Nenhuma arma equipada no momento.[/color]\n");
        }

        sb.Append("\n[color=#FFD133][b]MELHORIAS DA RUN[/b][/color]\n");
        int hpPct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.MaxHp) * 100f);
        int movePct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.MoveSpeed) * 100f);
        int moveEffPct = Mathf.RoundToInt((RunState.MoveSpeedMultiplier - 1f) * 100f);
        int dashPct = Mathf.RoundToInt(RunState.Bonus(UpgradeStat.DashCooldown) * 100f);
        int dmg1Pct = Mathf.RoundToInt(RunState.SlotBonus(0, UpgradeStat.Damage) * 100f);
        int mag1Pct = Mathf.RoundToInt(RunState.SlotBonus(0, UpgradeStat.Magazine) * 100f);
        int rel1Pct = Mathf.RoundToInt(RunState.SlotBonus(0, UpgradeStat.Reload) * 100f);
        int dmg2Pct = Mathf.RoundToInt(RunState.SlotBonus(1, UpgradeStat.Damage) * 100f);
        int mag2Pct = Mathf.RoundToInt(RunState.SlotBonus(1, UpgradeStat.Magazine) * 100f);
        int rel2Pct = Mathf.RoundToInt(RunState.SlotBonus(1, UpgradeStat.Reload) * 100f);
        sb.Append($"• HP Máx: [b]+{hpPct}%[/b]   ·   Vel.: [b]+{movePct}%[/b] [color=#8EA4C0](atual +{moveEffPct}%, teto +55%)[/color]   ·   Dash: [b]-{dashPct}%[/b]\n");
        sb.Append($"• Slot 1: Dano [b]+{dmg1Pct}%[/b] · Pente [b]+{mag1Pct}%[/b] · Recarga [b]-{rel1Pct}%[/b]\n");
        sb.Append($"• Slot 2: Dano [b]+{dmg2Pct}%[/b] · Pente [b]+{mag2Pct}%[/b] · Recarga [b]-{rel2Pct}%[/b]\n");

        bool anyDrink = false;
        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var d = (DrinkType)i;
            if (!RunState.IsActive(d)) continue;
            if (!anyDrink) { sb.Append("• Bebidas ativas: "); anyDrink = true; }
            else sb.Append(" · ");
            sb.Append($"[color=#FF8AD4][b]{DrinkRules.Name(d)}[/b] ({Mathf.CeilToInt(RunState.TimeLeft(d))}s)[/color]");
        }
        if (anyDrink) sb.Append('\n');

        if (hardcore)
            sb.Append("• [color=#FF6673][b]MODO HARDCORE:[/b] Loja Externa desativada (status 100% base).[/color]\n");
        else
            sb.Append($"• [color=#73FF80]Loja Externa:[/color] Vigor Nv {MetaProgress.Level(MetaProgress.Upgrade.Vigor)} · Arsenal Nv {MetaProgress.Level(MetaProgress.Upgrade.Arsenal)} · Sorte Nv {MetaProgress.Level(MetaProgress.Upgrade.Sorte)} · Barman Nv {MetaProgress.Level(MetaProgress.Upgrade.Barman)} · Imort. Nv {MetaProgress.Level(MetaProgress.Upgrade.Imortalidade)}\n");

        sb.Append($"\n[color=#FFD133][b]PASSIVAS DA ROLETA ({RunState.Passives.Count})[/b][/color]\n");
        if (RunState.Passives.Count == 0)
        {
            sb.Append("[color=#9990A8]• Nenhuma passiva equipada ainda.[/color]");
        }
        else
        {
            foreach (var p in RunState.Passives)
                sb.Append($"• [color=#C480FF][b]{PassiveCatalog.Name(p)}:[/b][/color] {PassiveCatalog.Description(p)}\n");
        }

        return sb.ToString().TrimEnd();
    }
}
