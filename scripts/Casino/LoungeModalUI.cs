using System.Collections.Generic;
using Godot;

/// <summary>
/// Modal das estações Balcão do Bar, Caça-níquel de Melhorias e Mesa de Roleta (PDF, seção 5).
/// Montado em código e criado sob demanda na cena atual. Pausa o jogo enquanto aberto.
/// Fechar antes de girar/comprar não cobra ficha; a cobrança é feita por LoungeStation.TryPay.
/// </summary>
public partial class LoungeModalUI : CanvasLayer
{
    const float SpinDuration = 1.2f;
    const float SpinTick = 0.06f;
    const float CloseDelay = 1.4f;

    static LoungeModalUI instance;
    public static bool IsOpen => instance != null && IsInstanceValid(instance) && instance.root != null && instance.root.Visible;

    LoungeStation station;
    Control root;
    Label title, body, result;
    HBoxContainer optionsRow;
    readonly List<Button> options = new List<Button>(3);
    readonly List<TextureRect> optionIcons = new List<TextureRect>(3);
    readonly List<Label> optionTitles = new List<Label>(3);
    readonly List<Label> optionLabels = new List<Label>(3);
    readonly List<PanelContainer> optionBadges = new List<PanelContainer>(3);
    readonly List<Label> optionBadgeLabels = new List<Label>(3);
    readonly List<PrestigeCardOverlay> optionPrestiges = new List<PrestigeCardOverlay>(3);
    readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    Button actionButton, closeButton;
    bool busy;

    public static void Open(LoungeStation station)
    {
        if (instance == null || !IsInstanceValid(instance))
        {
            instance = new LoungeModalUI();
            station.GetTree().CurrentScene.AddChild(instance);
        }
        instance.Show(station);
    }

    public override void _Ready()
    {
        Layer = 10;
        ProcessMode = ProcessModeEnum.Always; // roda com o jogo pausado
        Build();
        root.Visible = false;
    }

    public override void _ExitTree()
    {
        if (instance == this) instance = null;
        AudioManager.Instance?.StopSlotSpin(); // o loop é do autoload e sobreviveria à cena
    }

    void Build()
    {
        root = new ColorRect { Color = new Color(0f, 0f, 0f, 0.75f) };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        var box = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -565f, OffsetRight = 565f, OffsetTop = -355f, OffsetBottom = 355f,
        };
        CasinoUiTheme.StylePanel(box, CasinoUiTheme.Gold, marginH: 30, marginV: 22, bgAlpha: 0.97f);
        root.AddChild(box);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 14);
        box.AddChild(col);

        title = MakeLabel(46, CasinoUiTheme.Gold);
        title.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        CasinoUiTheme.ApplyOutline(title, 7);
        body = MakeLabel(21, CasinoUiTheme.TextPrimary);
        body.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        CasinoUiTheme.ApplyOutline(body, 3, shadow: false);
        col.AddChild(title);
        col.AddChild(body);

        optionsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        optionsRow.AddThemeConstantOverride("separation", 24);
        col.AddChild(optionsRow);
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var b = new Button
            {
                CustomMinimumSize = new Vector2(315f, 344f),
                FocusMode = Control.FocusModeEnum.None,
                ClipText = false,
            };
            CasinoUiTheme.StyleOptionCardButton(b, CasinoUiTheme.PurpleAccent, highlighted: true);
            b.Pressed += () => OnOption(idx);

            var inner = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            inner.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            inner.OffsetLeft = 12f; inner.OffsetRight = -12f;
            inner.OffsetTop = 12f; inner.OffsetBottom = -12f;
            inner.AddThemeConstantOverride("separation", 6);
            b.AddChild(inner);

            var icon = new TextureRect
            {
                CustomMinimumSize = new Vector2(184f, 184f),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            inner.AddChild(icon);

            var titleLbl = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(0f, 26f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            titleLbl.AddThemeFontSizeOverride("font_size", 20);
            titleLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            titleLbl.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
            CasinoUiTheme.ApplyOutline(titleLbl, 3, shadow: false);
            inner.AddChild(titleLbl);

            var lbl = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            lbl.AddThemeFontSizeOverride("font_size", 18);
            lbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
            lbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
            CasinoUiTheme.ApplyOutline(lbl, 3, shadow: false);
            inner.AddChild(lbl);

            var badgePanel = new PanelContainer
            {
                CustomMinimumSize = new Vector2(0f, 34f),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            badgePanel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = WeaponEvolutionCatalog.DiamondDarkBg,
                BorderColor = WeaponEvolutionCatalog.DiamondColor,
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 10, ContentMarginRight = 16, ContentMarginTop = 5, ContentMarginBottom = 5,
            });
            var badgeLbl = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            badgeLbl.AddThemeFontSizeOverride("font_size", 15);
            badgeLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            badgeLbl.AddThemeColorOverride("font_color", WeaponEvolutionCatalog.DiamondBright);
            CasinoUiTheme.ApplyOutline(badgeLbl, 3, shadow: false);
            badgePanel.AddChild(badgeLbl);
            PrestigeCardOverlay.Attach(badgePanel, WeaponPrestigeTier.Diamond, compact: true);
            inner.AddChild(badgePanel);

            var cardPrestige = PrestigeCardOverlay.Attach(b);
            optionsRow.AddChild(b);
            options.Add(b);
            optionIcons.Add(icon);
            optionTitles.Add(titleLbl);
            optionLabels.Add(lbl);
            optionBadges.Add(badgePanel);
            optionBadgeLabels.Add(badgeLbl);
            optionPrestiges.Add(cardPrestige);
        }

        result = MakeLabel(26, CasinoUiTheme.GoldBright);
        result.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        CasinoUiTheme.ApplyOutline(result, 4);
        col.AddChild(result);

        var bottom = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        bottom.AddThemeConstantOverride("separation", 26);
        col.AddChild(bottom);
        actionButton = MakeButton(bottom, OnAction, UiTone.Gold);
        closeButton = MakeButton(bottom, Close, UiTone.Slate);
        closeButton.Text = "SAIR  (ESC)";
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (root == null || !root.Visible || !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled(); // impede o PauseMenu de abrir sobre o modal
        if (!busy && closeButton.Visible && !closeButton.Disabled) Close();
    }

    static Label MakeLabel(int size, Color color)
    {
        var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }

    static Button MakeButton(Container parent, System.Action onPressed, UiTone tone)
    {
        var b = new Button { CustomMinimumSize = new Vector2(270f, 54f), FocusMode = Control.FocusModeEnum.None };
        CasinoUiTheme.StyleButton(b, tone, fontSize: 22, minHeight: 54f);
        b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }

    void Show(LoungeStation s)
    {
        if (root.Visible) return;
        station = s;
        busy = false;
        result.Text = "";
        closeButton.Visible = true;
        closeButton.Disabled = false;
        title.Text = LoungeRules.GetDisplayName(s.StationType);
        for (int i = 0; i < options.Count; i++)
        {
            CasinoUiTheme.StyleOptionCardButton(options[i], CasinoUiTheme.PurpleAccent, highlighted: true);
            if (i < optionBadges.Count) optionBadges[i].Visible = false;
            if (i < optionPrestiges.Count) optionPrestiges[i].Tier = WeaponPrestigeTier.None;
        }

        switch (s.StationType)
        {
            case LoungeStationType.Bar: ShowBar(); break;
            case LoungeStationType.UpgradeSlot: ShowUpgradeIdle(); break;
            default: ShowRouletteIdle(); break;
        }

        GameManager.Instance?.SetPaused(true);
        root.Visible = true;
    }

    void Close()
    {
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (busy || root == null || !IsInstanceValid(root) || !root.Visible) return;
        AudioManager.Instance?.StopSlotSpin();
        root.Visible = false;
        station = null;
        GameManager.Instance?.SetPaused(false);
    }

    string ChipsLine => $"FICHAS: {GameManager.Instance.Chips}   ·   CUSTO: {station.Cost}";

    void SetOptions(int count, bool enabled)
    {
        for (int i = 0; i < options.Count; i++)
        {
            options[i].Visible = i < count;
            options[i].Disabled = !enabled;
        }
    }

    void OnOption(int i)
    {
        if (busy || station == null) return;
        AudioManager.Instance?.PlaySelect();
        switch (station.StationType)
        {
            case LoungeStationType.Bar: BuyDrink((DrinkType)i); break;
            case LoungeStationType.Roulette: PickPassive(i); break;
        }
    }

    void OnAction()
    {
        if (busy || station == null) return;
        if (station.StationType == LoungeStationType.UpgradeSlot) SpinUpgrade();
        else if (station.StationType == LoungeStationType.Roulette) SpinRoulette();
    }

    void SetOptionCard(int i, string cardTitle, string texPath, string cardDesc = null, string evolutionBadge = null)
    {
        var tex = LoadTexture(texPath);
        optionIcons[i].Texture = tex;
        optionIcons[i].Visible = tex != null;

        bool hasBadge = !string.IsNullOrEmpty(evolutionBadge);
        bool isRoulette = station != null && station.StationType == LoungeStationType.Roulette;
        // Mantém os 3 cards da Mesa de Roleta perfeitamente alinhados entre si (mesmo tamanho de ícone e fonte),
        // independentemente de quais cards exibem o selo "EVOLUI".
        optionIcons[i].CustomMinimumSize = isRoulette ? new Vector2(162f, 162f) : new Vector2(184f, 184f);

        bool hasDesc = !string.IsNullOrEmpty(cardDesc);
        optionTitles[i].Text = cardTitle;
        optionTitles[i].SizeFlagsVertical = hasDesc ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ExpandFill;
        optionTitles[i].AddThemeColorOverride("font_color", hasBadge ? WeaponEvolutionCatalog.DiamondBright : (hasDesc ? CasinoUiTheme.GoldBright : CasinoUiTheme.TextPrimary));
        optionLabels[i].Visible = hasDesc;
        optionLabels[i].AddThemeFontSizeOverride("font_size", isRoulette ? 16 : 18);
        optionLabels[i].Text = cardDesc ?? string.Empty;

        if (i < optionBadges.Count)
        {
            optionBadges[i].Visible = hasBadge;
            if (hasBadge) optionBadgeLabels[i].Text = evolutionBadge;
        }
        if (i < optionPrestiges.Count)
        {
            optionPrestiges[i].Tier = hasBadge ? WeaponPrestigeTier.Diamond : WeaponPrestigeTier.None;
            optionPrestiges[i].SyncParentStyleNow();
        }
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

    static string DrinkFramePath(DrinkType t) => t switch
    {
        DrinkType.Heal => "res://assets/molduras/bar/cura.png",
        DrinkType.Damage => "res://assets/molduras/bar/dano.png",
        _ => "res://assets/molduras/bar/velocidade.png",
    };

    static string WhoFramePath(UpgradeTarget target)
    {
        if (target == UpgradeTarget.Player) return "res://assets/molduras/quem/player.png";
        var ws = PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        int slotIdx = UpgradeRoll.SlotIndexOf(target);
        if (ws != null && slotIdx < ws.Weapons.Count && ws.Weapons[slotIdx]?.Data != null)
            return SlotMachineUI.WeaponFramePath(ws.Weapons[slotIdx].Data);
        return target == UpgradeTarget.WeaponSlot2
            ? "res://assets/molduras/armas/escopeta.png"
            : "res://assets/molduras/armas/pistola.png";
    }

    static string WhatFramePath(UpgradeStat stat) => stat switch
    {
        UpgradeStat.MaxHp => "res://assets/molduras/o_que/vida.png",
        UpgradeStat.MoveSpeed => "res://assets/molduras/o_que/velocidade.png",
        UpgradeStat.DashCooldown => "res://assets/molduras/o_que/dash.png",
        UpgradeStat.Damage => "res://assets/molduras/o_que/dano.png",
        UpgradeStat.Magazine => "res://assets/molduras/o_que/balas.png",
        _ => "res://assets/molduras/o_que/recarga.png",
    };

    public static string PassiveFramePath(Passive p) => p switch
    {
        Passive.CalibrePesado => "res://assets/molduras/roleta/calibre_pesado.png",
        Passive.EfeitoDomino => "res://assets/molduras/roleta/efeito_domino.png",
        Passive.GeloNoCopo => "res://assets/molduras/roleta/gelo_no_copo.png",
        Passive.MaoQuente => "res://assets/molduras/roleta/mao_quente.png",
        Passive.AllIn => "res://assets/molduras/roleta/all_in.png",
        Passive.SaqueRapido => "res://assets/molduras/roleta/saque_rapido.png",
        Passive.VirarAMesa => "res://assets/molduras/roleta/virar_a_mesa.png",
        Passive.BlefePerfeito => "res://assets/molduras/roleta/blefe_perfeito.png",
        Passive.OpenBar => "res://assets/molduras/roleta/open_bar.png",
        Passive.TrocoEmSangue => "res://assets/molduras/roleta/troco_em_sangue.png",
        Passive.Critico777 => "res://assets/molduras/roleta/777.png",
        _ => "res://assets/molduras/roleta/sangue_frio.png",
    };

    // ---------- Balcão do Bar ----------

    static bool IsPlayerAtFullHp()
    {
        var player = PlayerController.Instance;
        return player != null && IsInstanceValid(player) && player.CurrentHp >= player.MaxHp - 0.01f;
    }

    static string DrinkKeyLabel(DrinkType t) => t switch
    {
        DrinkType.Heal => "Z",
        DrinkType.Damage => "X",
        _ => "C",
    };

    void ShowBar()
    {
        actionButton.Visible = false;
        float eff = RunState.Efficiency;
        string freeNote = RunState.HasPatricinhaFreeBar() ? "\nCartão Black: 1ª compra desta sala é GRÁTIS!" : "";
        body.Text = $"Guarde até 1 bebida de cada para usar quando quiser ([Z] Cura · [X] Dano · [C] Vel.).\n{ChipsLine}{freeNote}";
        SetOptions(DrinkRules.Count, true);
        bool canPay = GameManager.Instance != null && station.CanInteract(GameManager.Instance.Chips);
        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var t = (DrinkType)i;
            bool alreadyStored = RunState.HasStoredDrink(t);
            string header = DrinkRules.IsTimed(t)
                ? $"{DrinkRules.Name(t)} [{DrinkKeyLabel(t)}] · {RunState.ActiveDrinkDuration:0}s"
                : $"{DrinkRules.Name(t)} [{DrinkKeyLabel(t)}]";
            string stateTag = alreadyStored
                ? "\nGUARDADA"
                : (RunState.IsActive(t) ? $"\nAtiva ({Mathf.CeilToInt(RunState.TimeLeft(t))}s)" : "");
            SetOptionCard(i, header, DrinkFramePath(t), $"{DrinkRules.DescribeBarShort(t, eff)}{stateTag}");
            options[i].Disabled = !canPay || alreadyStored;
        }
    }

    void BuyDrink(DrinkType t)
    {
        if (RunState.HasStoredDrink(t))
        {
            ShowBar();
            result.Text = $"Você já tem {DrinkRules.Name(t)} guardada [{DrinkKeyLabel(t)}]!";
            return;
        }
        bool usedFree = station.TryPayFree();
        if (!usedFree && !station.TryPay()) return;
        RunState.StoreDrink(t);
        AchievementEngine.OnDrinkBought();
        GameManager.Instance?.SaveLoungeCheckpoint();
        ShowBar();
        result.Text = usedFree
            ? $"{DrinkRules.Name(t)} guardada GRÁTIS (Cartão Black)! Pressione [{DrinkKeyLabel(t)}] em combate para usar."
            : $"{DrinkRules.Name(t)} guardada! Pressione [{DrinkKeyLabel(t)}] em combate para usar.";
    }

    // ---------- Caça-níquel de Melhorias ----------

    void ShowUpgradeIdle()
    {
        body.Text = $"3 rolos: QUEM? · O QUÊ? · QUANTO? (5% a 30%)\n{ChipsLine}";
        SetOptions(3, false);
        SetOptionCard(0, "QUEM?", null);
        SetOptionCard(1, "O QUÊ?", null);
        SetOptionCard(2, "QUANTO?", null);
        actionButton.Visible = true;
        actionButton.Text = $"GIRAR ({station.Cost} FICHA)";
        actionButton.Disabled = !station.CanInteract(GameManager.Instance.Chips);
    }

    async void SpinUpgrade()
    {
        if (!station.TryPay()) return;
        int paidCost = station.Cost;
        busy = true;
        actionButton.Disabled = closeButton.Disabled = true;
        result.Text = "Girando...";
        AudioManager.Instance?.StartSlotSpin();

        // Sorte (Tabela B) decide o valor antes da animação.
        var ws = PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        int slotCount = ws != null && IsInstanceValid(ws) ? Mathf.Max(1, ws.Weapons.Count) : 1;
        int effectiveLuck = ExclusivePassiveRules.EffectiveLuckLevel(MetaProgress.LuckLevel, GameManager.Instance?.SelectedCharacterId, MetaProgress.HardcoreRun);
        var roll = UpgradeRoll.Roll(effectiveLuck, RunState.Rng, slotCount, RunState.IsStatAtCap);

        for (float t = 0f; t < SpinDuration; t += SpinTick)
        {
            var target = UpgradeRoll.RollTarget(RunState.Rng, slotCount);
            ShowUpgradeReels(target, UpgradeRoll.StatFor(target, RunState.Rng.Next(UpgradeRoll.StatsPerTarget)), 5 * (1 + RunState.Rng.Next(6)));
            var tree = GetTree();
            if (tree == null) return;
            await ToSignal(tree.CreateTimer(SpinTick), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
        }

        if (!IsInstanceValid(this) || !IsInsideTree() || station == null || !IsInstanceValid(station)) return;

        ShowUpgradeReels(roll.Target, roll.Stat, roll.Percent);
        AudioManager.Instance?.StopSlotSpin();
        bool refunded = RunState.TryRollDiceheadFreeUpgrade();
        if (refunded)
            GameManager.Instance?.AddChips(paidCost);
        RunState.ApplyUpgrade(roll);
        CodexProgress.RecordUpgradeCombo(roll);
        GameManager.Instance?.SaveLoungeCheckpoint();
        if (roll.Percent >= 25)
        {
            AudioManager.Instance?.PlayJackpot();
            GameFeel.Flash(this, GameFeel.Gold);
            GameFeel.Shake(9f, 0.35f);
            if (options.Count > 2 && IsInstanceValid(options[2]))
            {
                GameFeel.Burst(this, options[2].GetGlobalRect().GetCenter(), GameFeel.Gold, 48, 520f, 1.1f, 16f);
                GameFeel.Burst(this, options[2].GetGlobalRect().GetCenter(), GameFeel.Cyan, 20, 600f, 1.0f, 14f);
            }
        }
        else AudioManager.Instance?.PlaySlotWin();

        string verb = roll.Stat == UpgradeStat.DashCooldown || roll.Stat == UpgradeStat.Reload ? "-" : "+";
        float effectivePct = UpgradeRoll.EffectiveFraction(roll.Stat, roll.Percent) * 100f;
        string pctLabel = Mathf.Abs(effectivePct - Mathf.Round(effectivePct)) < 0.05f ? $"{effectivePct:0}" : $"{effectivePct:0.#}";
        string scaleNote = UpgradeRoll.IsScaledStat(roll.Stat) ? $" ({roll.Percent}% × 0,75)" : string.Empty;
        result.Text = $"{UpgradeRoll.TargetName(roll.Target)}: {verb}{pctLabel}% {FormatUpgradeStatName(roll.Stat)}{scaleNote} (permanente na run)";
        if (refunded)
        {
            string fichaWord = paidCost == 1 ? "FICHA" : "FICHAS";
            result.Text += $"\nMÃO DA CASA: +{paidCost} {fichaWord} (GRÁTIS)!";
        }
        body.Text = $"3 rolos: QUEM? · O QUÊ? · QUANTO? (5% a 30%)\n{ChipsLine}";
        busy = false;
        closeButton.Disabled = false;
        actionButton.Text = $"GIRAR DE NOVO ({station.Cost} FICHA)";
        actionButton.Disabled = GameManager.Instance == null || !station.CanInteract(GameManager.Instance.Chips);
    }

    static string FormatUpgradeStatName(UpgradeStat stat) =>
        stat == UpgradeStat.Reload ? "TEMPO DE RECARGA" : UpgradeRoll.StatName(stat);

    void ShowUpgradeReels(UpgradeTarget target, UpgradeStat stat, int percent)
    {
        SetOptionCard(0, UpgradeRoll.TargetName(target), WhoFramePath(target));
        SetOptionCard(1, FormatUpgradeStatName(stat), WhatFramePath(stat));
        SetOptionCard(2, $"{percent}%", $"res://assets/molduras/quanto/{percent}.png");
    }

    // ---------- Mesa de Roleta ----------

    public const int RouletteOptionsCount = 3;
    readonly List<Passive> offered = new List<Passive>(RouletteOptionsCount);

    /// <summary>
    /// Exclusivo do Tutorial (Fase 0, #116): garante que pelo menos 1 das 3 cartas sorteadas na Mesa de Roleta
    /// feche a evolução de uma arma equipada (selo ◆ EVOLUI: [Arma]), evitando depender de sorte pura na aula.
    /// </summary>
    internal static void EnsureTutorialEvolutionOffer(List<Passive> offer, IReadOnlyList<WeaponInstance> equippedWeapons)
    {
        if (GameManager.Instance?.TutorialActive != true || offer == null || offer.Count == 0 || equippedWeapons == null)
            return;

        for (int i = 0; i < offer.Count; i++)
            if (WeaponEvolutionCatalog.FindEvolvableWeaponLabelForPassive(offer[i], equippedWeapons) != null)
                return;

        // Prioriza uma arma equipada que já esteja no Nv 5+ para garantir evolução imediata no Tutorial.
        for (int pass = 0; pass < 2; pass++)
        {
            bool requireMinLevel = pass == 0;
            for (int wIdx = 0; wIdx < equippedWeapons.Count; wIdx++)
            {
                var w = equippedWeapons[wIdx];
                if (w == null || w.Data == null || w.IsEvolved) continue;
                if (requireMinLevel && w.Level < WeaponEvolutionCatalog.MinEvolutionLevel) continue;
                if (!WeaponEvolutionCatalog.TryGetRecipe(w.Data, out var spec)) continue;
                if (RunState.Has(spec.RequiredPassive) || offer.Contains(spec.RequiredPassive)) continue;
                offer[0] = spec.RequiredPassive;
                return;
            }
        }
    }

    void ShowRouletteIdle()
    {
        body.Text = $"Sorteia {RouletteOptionsCount} passivas únicas e você escolhe 1. Máx. 1 por sala.\n{ChipsLine}";
        SetOptions(0, false);
        actionButton.Visible = true;
        actionButton.Text = $"GIRAR ({station.Cost} FICHAS)";
        actionButton.Disabled = !station.CanInteract(GameManager.Instance.Chips);
    }

    async void SpinRoulette()
    {
        if (!station.TryPay()) return;
        busy = true;
        actionButton.Visible = false;
        closeButton.Visible = false; // já pagou: precisa escolher uma
        result.Text = "A roleta está girando...";
        AudioManager.Instance?.PlayRouletteSpin();

        var equippedWeapons = PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem")?.Weapons;
        offered.Clear();
        offered.AddRange(PassiveCatalog.DrawWeighted(
            RunState.Passives,
            RouletteOptionsCount,
            RunState.Rng,
            p => WeaponEvolutionCatalog.RouletteWeightFor(p, equippedWeapons)));
        EnsureTutorialEvolutionOffer(offered, equippedWeapons);
        SetOptions(offered.Count, false);

        for (float t = 0f; t < SpinDuration; t += SpinTick)
        {
            for (int i = 0; i < offered.Count; i++)
            {
                var rp = (Passive)RunState.Rng.Next(PassiveCatalog.Count);
                SetOptionCard(i, PassiveCatalog.Name(rp), PassiveFramePath(rp));
            }
            var tree = GetTree();
            if (tree == null) return;
            await ToSignal(tree.CreateTimer(SpinTick), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
        }

        if (!IsInstanceValid(this) || !IsInsideTree()) return;

        for (int i = 0; i < offered.Count; i++)
        {
            var p = offered[i];
            string evolvableWeapon = WeaponEvolutionCatalog.FindEvolvableWeaponLabelForPassive(p, equippedWeapons);
            string desc = PassiveCatalog.Description(p);
            bool hasEvo = !string.IsNullOrEmpty(evolvableWeapon);
            CasinoUiTheme.StyleOptionCardButton(options[i], hasEvo ? WeaponEvolutionCatalog.DiamondColor : CasinoUiTheme.PurpleAccent, highlighted: true);
            SetOptionCard(i, PassiveCatalog.Name(p), PassiveFramePath(p), desc, hasEvo ? $"◆ EVOLUI: {evolvableWeapon}" : null);
            options[i].Disabled = false;
        }
        AudioManager.Instance?.PlaySlotWin();
        result.Text = "Escolha 1 passiva";
        busy = false;
    }

    async void PickPassive(int i)
    {
        if (i >= offered.Count) return;
        busy = true;
        var p = offered[i];
        var ws = PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        var wasEvolved = new bool[ws != null && IsInstanceValid(ws) ? ws.Weapons.Count : 0];
        for (int wIdx = 0; wIdx < wasEvolved.Length; wIdx++)
            wasEvolved[wIdx] = ws.Weapons[wIdx].IsEvolved;

        RunState.AddPassive(p);
        AchievementEngine.OnPassivePurchased(p);
        GameManager.Instance?.SaveLoungeCheckpoint();

        List<string> evolvedNames = null;
        if (ws != null && IsInstanceValid(ws))
        {
            for (int wIdx = 0; wIdx < ws.Weapons.Count && wIdx < wasEvolved.Length; wIdx++)
            {
                if (!wasEvolved[wIdx] && ws.Weapons[wIdx].IsEvolved)
                {
                    evolvedNames ??= new List<string>(2);
                    evolvedNames.Add(ws.Weapons[wIdx].DisplayName.ToUpper());
                }
            }
        }

        SetOptions(offered.Count, false);
        AudioManager.Instance?.PlayJackpot();
        GameFeel.Flash(this, GameFeel.Neon);
        GameFeel.Shake(10f, 0.4f);
        GameFeel.Burst(this, options[i].GetGlobalRect().GetCenter(), GameFeel.Neon, 56, 560f, 1.2f, 16f);
        GameFeel.Burst(this, options[i].GetGlobalRect().GetCenter(), GameFeel.Cyan, 22, 620f, 1.0f, 14f);
        string evoSuffix = evolvedNames != null ? $" ★ EVOLUIU PARA {string.Join(" / ", evolvedNames)}!" : string.Empty;
        result.Text = $"{PassiveCatalog.Name(p)} equipada!{evoSuffix}";

        var tree = GetTree();
        if (tree == null) return;
        await ToSignal(tree.CreateTimer(CloseDelay), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        busy = false;
        Close();
    }
}
