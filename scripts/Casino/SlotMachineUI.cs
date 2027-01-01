using System.Collections.Generic;
using Godot;

/// <summary>
/// Modal do Caça-níquel de Armas: pausa o jogo, exibe confirmação (GIRAR / SAIR sem custo),
/// cobra o giro ao confirmar, sorteia o tier pela Tabela A de Sorte e anima os 3 rolos.
/// O jogador escolhe 1 slot (com opção VOLTAR na substituição) ou RECUSA o giro (a ficha não volta).
/// </summary>
public partial class SlotMachineUI : CanvasLayer
{
    public static SlotMachineUI Instance { get; private set; }
    public static bool IsOpen => Instance != null && IsInstanceValid(Instance) && Instance.panel != null && Instance.panel.Visible;

    /// <summary>Eventos leves observados pelo Tutorial (#116) para validar Reroll (+1 Ficha) e Reciclar (+1 Nível).</summary>
    public event System.Action Rerolled;
    public event System.Action<WeaponInstance> Recycled;

    /// <summary>Banco de armas sorteáveis.</summary>
    [Export] public Godot.Collections.Array<WeaponData> WeaponPool { get; set; }
    [Export] public WeaponSystem WeaponSystem { get; set; }

    [Export] public float SpinDuration { get; set; } = 1.2f;
    [Export] public float SpinTick { get; set; } = 0.06f;
    [Export] public float CloseDelay { get; set; } = 1.3f;

    enum ModalPhase { Closed, Idle, Spinning, Choosing, Replacing, Recycling, Closing }

    WeaponData[] reels = new WeaponData[3];
    readonly Button[] buttons = new Button[3];
    readonly ColorRect[] colors = new ColorRect[3];
    readonly TextureRect[] icons = new TextureRect[3];
    readonly Label[] labels = new Label[3];
    readonly PanelContainer[] synergyBadgePanels = new PanelContainer[3];
    readonly Label[] synergyBadges = new Label[3];
    readonly PrestigeCardOverlay[] slotPrestiges = new PrestigeCardOverlay[3];
    readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    Control panel;
    Label infoLabel;
    Label resultText;
    Button spinButton;
    Button exitButton;
    Button rerollButton;
    Button recycleButton;
    Button declineButton;
    Control replaceBox;
    Label replacePrompt;
    Button replaceSlot1Button, replaceSlot2Button, backToReelsButton, discardWeaponButton;
    LoungeStation activeStation;
    WeaponData pendingWeapon;
    int pendingMatches, pendingLevels;
    ModalPhase phase = ModalPhase.Closed;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always; // roda com o jogo pausado
        panel = GetNode<Control>("Panel");
        resultText = GetNode<Label>("Panel/Result");
        resultText.AnchorLeft = 0.5f; resultText.AnchorRight = 0.5f;
        resultText.AnchorTop = 0.5f; resultText.AnchorBottom = 0.5f;
        resultText.OffsetLeft = -490f; resultText.OffsetRight = 490f;
        resultText.OffsetTop = 132f; resultText.OffsetBottom = 188f;
        resultText.HorizontalAlignment = HorizontalAlignment.Center;
        resultText.VerticalAlignment = VerticalAlignment.Center;
        resultText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        resultText.AddThemeFontSizeOverride("font_size", 24);
        resultText.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        resultText.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(resultText, 5);

        infoLabel = new Label
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -480f, OffsetRight = 480f, OffsetTop = -184f, OffsetBottom = -152f,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        infoLabel.AddThemeFontSizeOverride("font_size", 20);
        infoLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        infoLabel.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        CasinoUiTheme.ApplyOutline(infoLabel, 3, shadow: false);
        panel.AddChild(infoLabel);

        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            buttons[i] = GetNode<Button>($"Panel/Slot{i}");
            buttons[i].OffsetBottom = 126f;
            colors[i] = GetNode<ColorRect>($"Panel/Slot{i}/Color");
            labels[i] = GetNode<Label>($"Panel/Slot{i}/Label");
            buttons[i].Flat = false;
            CasinoUiTheme.StyleOptionCardButton(buttons[i], CasinoUiTheme.Gold, highlighted: true);
            colors[i].Visible = false;
            labels[i].AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            labels[i].HorizontalAlignment = HorizontalAlignment.Center;
            labels[i].VerticalAlignment = VerticalAlignment.Center;
            labels[i].AutowrapMode = TextServer.AutowrapMode.WordSmart;
            CasinoUiTheme.ApplyOutline(labels[i], 4);

            icons[i] = new TextureRect
            {
                AnchorLeft = 0f, AnchorRight = 1f, AnchorTop = 0f, AnchorBottom = 1f,
                OffsetLeft = 14f, OffsetRight = -14f, OffsetTop = 10f, OffsetBottom = -72f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            buttons[i].AddChild(icons[i]);
            buttons[i].MoveChild(icons[i], labels[i].GetIndex());

            var badgePanel = new PanelContainer
            {
                AnchorLeft = 0f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
                OffsetLeft = 14f, OffsetRight = -14f, OffsetTop = -44f, OffsetBottom = -10f,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            badgePanel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = WeaponEvolutionCatalog.DiamondDarkBg,
                BorderColor = WeaponEvolutionCatalog.DiamondColor,
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 8, ContentMarginRight = 14, ContentMarginTop = 3, ContentMarginBottom = 3,
            });
            var badgeLbl = new Label
            {
                Text = "◆ SINERGIA ATIVA",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            badgeLbl.AddThemeFontSizeOverride("font_size", 14);
            badgeLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            badgeLbl.AddThemeColorOverride("font_color", WeaponEvolutionCatalog.DiamondBright);
            CasinoUiTheme.ApplyOutline(badgeLbl, 3, shadow: false);
            badgePanel.AddChild(badgeLbl);
            PrestigeCardOverlay.Attach(badgePanel, WeaponPrestigeTier.Diamond, compact: true);
            buttons[i].AddChild(badgePanel);
            synergyBadgePanels[i] = badgePanel;
            synergyBadges[i] = badgeLbl;
            slotPrestiges[i] = PrestigeCardOverlay.Attach(buttons[i]);

            ApplyWeaponLabelLayout(i);
            buttons[i].Pressed += () => Choose(idx);
        }

        var bottomRow = new HBoxContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -490f, OffsetRight = 490f, OffsetTop = 196f, OffsetBottom = 254f,
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        bottomRow.AddThemeConstantOverride("separation", 16);
        panel.AddChild(bottomRow);

        spinButton = new Button
        {
            CustomMinimumSize = new Vector2(270f, 54f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(spinButton, UiTone.Gold, fontSize: 21, minHeight: 54f);
        spinButton.Pressed += OnSpinPressed;
        bottomRow.AddChild(spinButton);

        exitButton = new Button
        {
            Text = "SAIR  (ESC)",
            CustomMinimumSize = new Vector2(220f, 54f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(exitButton, UiTone.Slate, fontSize: 21, minHeight: 54f);
        exitButton.Pressed += CloseImmediate;
        bottomRow.AddChild(exitButton);

        rerollButton = new Button
        {
            Text = $"REROLL ({RerollCost} FICHA)",
            CustomMinimumSize = new Vector2(230f, 54f),
            FocusMode = Control.FocusModeEnum.None,
            Visible = false,
        };
        CasinoUiTheme.StyleButton(rerollButton, UiTone.Cyan, fontSize: 19, minHeight: 54f);
        rerollButton.Pressed += OnRerollPressed;
        bottomRow.AddChild(rerollButton);

        recycleButton = new Button
        {
            Text = "RECICLAR (+1 NV)",
            CustomMinimumSize = new Vector2(230f, 54f),
            FocusMode = Control.FocusModeEnum.None,
            Visible = false,
        };
        CasinoUiTheme.StyleButton(recycleButton, UiTone.Gold, fontSize: 19, minHeight: 54f);
        recycleButton.Pressed += OnRecyclePressed;
        bottomRow.AddChild(recycleButton);

        declineButton = new Button
        {
            Text = "RECUSAR GIRO",
            CustomMinimumSize = new Vector2(220f, 54f),
            FocusMode = Control.FocusModeEnum.None,
            Visible = false,
        };
        CasinoUiTheme.StyleButton(declineButton, UiTone.Slate, fontSize: 19, minHeight: 54f);
        declineButton.Pressed += Decline;
        bottomRow.AddChild(declineButton);

        BuildReplacementModal();
        panel.Visible = false;
    }

    void ApplyCenteredLabelLayout(int i, int fontSize)
    {
        labels[i].AnchorLeft = 0f; labels[i].AnchorRight = 1f;
        labels[i].AnchorTop = 0f; labels[i].AnchorBottom = 1f;
        labels[i].OffsetLeft = 8f; labels[i].OffsetRight = -8f;
        labels[i].OffsetTop = 8f; labels[i].OffsetBottom = -8f;
        labels[i].VerticalAlignment = VerticalAlignment.Center;
        labels[i].AddThemeFontSizeOverride("font_size", fontSize);
    }

    void ApplyWeaponLabelLayout(int i, bool reserveSynergySlot = false)
    {
        icons[i].OffsetTop = reserveSynergySlot ? 12f : 14f;
        icons[i].OffsetBottom = reserveSynergySlot ? -112f : -84f;
        labels[i].AnchorLeft = 0f; labels[i].AnchorRight = 1f;
        labels[i].AnchorTop = 1f; labels[i].AnchorBottom = 1f;
        labels[i].OffsetLeft = 8f; labels[i].OffsetRight = -8f;
        labels[i].OffsetTop = reserveSynergySlot ? -108f : -80f;
        labels[i].OffsetBottom = reserveSynergySlot ? -48f : -12f;
        labels[i].VerticalAlignment = VerticalAlignment.Center;
        labels[i].AddThemeFontSizeOverride("font_size", reserveSynergySlot ? 17 : 18);
    }

    void BuildReplacementModal()
    {
        var backdrop = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.55f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            Visible = false,
        };
        backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        panel.AddChild(backdrop);
        replaceBox = backdrop;

        var box = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -460f, OffsetRight = 460f, OffsetTop = -195f, OffsetBottom = 195f,
        };
        CasinoUiTheme.StylePanel(box, CasinoUiTheme.Gold, marginH: 28, marginV: 22, bgAlpha: 0.98f);
        backdrop.AddChild(box);

        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 18);
        box.AddChild(col);

        replacePrompt = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        replacePrompt.AddThemeFontSizeOverride("font_size", 22);
        replacePrompt.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        replacePrompt.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(replacePrompt, 4);
        col.AddChild(replacePrompt);

        var slotsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        slotsRow.AddThemeConstantOverride("separation", 18);
        col.AddChild(slotsRow);

        replaceSlot1Button = MakeReplaceButton(slotsRow, () => OnModalSlotPressed(0), UiTone.Cyan, 380f, 80f, 19);
        replaceSlot2Button = MakeReplaceButton(slotsRow, () => OnModalSlotPressed(1), UiTone.Purple, 380f, 80f, 19);

        var actionsRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        actionsRow.AddThemeConstantOverride("separation", 18);
        col.AddChild(actionsRow);

        backToReelsButton = MakeReplaceButton(actionsRow, BackToReels, UiTone.Gold, 250f, 54f, 19);
        backToReelsButton.Text = "VOLTAR";
        discardWeaponButton = MakeReplaceButton(actionsRow, DiscardPending, UiTone.Slate, 250f, 54f, 19);
        discardWeaponButton.Text = "DESCARTAR";
    }

    static Button MakeReplaceButton(Container parent, System.Action onPressed, UiTone tone, float minWidth, float minHeight, int fontSize)
    {
        var b = new Button
        {
            CustomMinimumSize = new Vector2(minWidth, minHeight),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(b, tone, fontSize: fontSize, minHeight: minHeight);
        b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        AudioManager.Instance?.StopSlotSpin(); // o player é do autoload: sem isto o loop sobreviveria à cena
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (panel == null || !panel.Visible || !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled(); // impede o PauseMenu de abrir por cima durante giro/escolha
        if (phase == ModalPhase.Idle)
            CloseImmediate();
        else if (phase == ModalPhase.Replacing || phase == ModalPhase.Recycling)
            BackToReels();
    }

    /// <summary>Abre o modal em estado inicial sem cobrar fichas; sem estação (arena/sandbox), custa 1 ficha.</summary>
    public void Open(LoungeStation fromStation = null)
    {
        var gm = GameManager.Instance;
        if (gm == null || panel == null || !IsInstanceValid(panel) || panel.Visible || WeaponPool == null || WeaponPool.Count == 0) return;
        if (fromStation != null ? !fromStation.CanInteract(gm.Chips) : gm.Chips <= 0) return;

        activeStation = fromStation;
        pendingWeapon = null;
        if (replaceBox != null) replaceBox.Visible = false;

        gm.SetPaused(true);
        panel.Visible = true;
        ShowIdle();
    }

    int CurrentCost => activeStation != null && IsInstanceValid(activeStation) ? activeStation.Cost : 1;
    int CurrentStage => GameManager.Instance != null && GameManager.Instance.CampaignActive ? GameManager.Instance.CurrentStage : 1;
    public const int RerollCost = 1;

    bool CanAffordReroll() =>
        RunState.HasDiceheadFreeReroll() || (GameManager.Instance != null && GameManager.Instance.Chips >= RerollCost);

    void UpdateRerollButtonLabel()
    {
        if (rerollButton == null) return;
        rerollButton.Text = RunState.HasDiceheadFreeReroll()
            ? "REROLL (GRÁTIS)"
            : $"REROLL ({RerollCost} FICHA)";
    }

    bool CanRecycleAnyWeapon()
    {
        if (WeaponSystem == null || !IsInstanceValid(WeaponSystem)) return false;
        for (int i = 0; i < WeaponSystem.Weapons.Count; i++)
            if (WeaponSystem.Weapons[i].Level < WeaponInstance.MaxLevel) return true;
        return false;
    }

    bool CanAffordSpin()
    {
        var gm = GameManager.Instance;
        if (gm == null) return false;
        return activeStation != null && IsInstanceValid(activeStation)
            ? activeStation.CanInteract(gm.Chips)
            : gm.Chips > 0;
    }

    void RefreshChipsInfo()
    {
        var gm = GameManager.Instance;
        int chips = gm != null ? gm.Chips : 0;
        int cost = CurrentCost;
        string costText = cost == 1 ? "1 FICHA" : $"{cost} FICHAS";
        infoLabel.Text = $"FICHAS: {chips}   ·   CUSTO: {costText}";
    }

    void ShowIdle()
    {
        phase = ModalPhase.Idle;
        RefreshChipsInfo();
        for (int i = 0; i < 3; i++)
        {
            icons[i].Visible = false;
            colors[i].Visible = false;
            if (synergyBadgePanels[i] != null) synergyBadgePanels[i].Visible = false;
            if (slotPrestiges[i] != null) slotPrestiges[i].Tier = WeaponPrestigeTier.None;
            CasinoUiTheme.StyleOptionCardButton(buttons[i], CasinoUiTheme.Gold, highlighted: true);
            ApplyCenteredLabelLayout(i, 56);
            labels[i].AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
            labels[i].Text = "?";
            buttons[i].Disabled = true;
        }

        int cost = CurrentCost;
        string costText = cost == 1 ? "1 FICHA" : $"{cost} FICHAS";
        resultText.Text = "Sorteie 3 armas e escolha 1 para equipar ou evoluir.";
        spinButton.Text = $"GIRAR ({costText})";
        spinButton.Visible = true;
        spinButton.Disabled = !CanAffordSpin();
        exitButton.Visible = true;
        exitButton.Disabled = false;
        rerollButton.Visible = false;
        rerollButton.Disabled = true;
        recycleButton.Visible = false;
        recycleButton.Disabled = true;
        declineButton.Visible = false;
        declineButton.Disabled = true;
    }

    void OnSpinPressed()
    {
        if (phase != ModalPhase.Idle) return;
        var gm = GameManager.Instance;
        if (gm == null) return;

        bool paid;
        if (activeStation != null)
        {
            if (!IsInstanceValid(activeStation)) return;
            paid = activeStation.TryPay(); // cobra as fichas, contabiliza o uso e salva o checkpoint 1 única vez
        }
        else
        {
            paid = gm.TrySpendChip();
            if (paid) gm.SaveLoungeCheckpoint();
        }
        if (!paid) return;

        RefreshChipsInfo();
        Spin();
    }

    public const float EquippedWeaponRollWeight = 2.2f;

    float[] BuildPoolWeights(IReadOnlyList<WeaponData> pool)
    {
        var weights = new float[pool.Count];
        bool hasWs = WeaponSystem != null && IsInstanceValid(WeaponSystem);
        for (int i = 0; i < pool.Count; i++)
        {
            var owned = hasWs ? WeaponSystem.Find(pool[i]) : null;
            weights[i] = owned != null && owned.Level < WeaponInstance.MaxLevel ? EquippedWeaponRollWeight : 1f;
        }
        return weights;
    }

    List<WeaponData> BuildEligiblePool()
    {
        var eligible = new List<WeaponData>(WeaponPool.Count);
        bool hasWs = WeaponSystem != null && IsInstanceValid(WeaponSystem);
        for (int i = 0; i < WeaponPool.Count; i++)
        {
            var w = WeaponPool[i];
            if (w == null) continue;
            var owned = hasWs ? WeaponSystem.Find(w) : null;
            if (owned != null && owned.Level >= WeaponInstance.MaxLevel) continue;
            eligible.Add(w);
        }
        if (eligible.Count > 0) return eligible;

        // Fallback caso todas as armas do pool já estejam no nível máximo (Nv 10).
        for (int i = 0; i < WeaponPool.Count; i++)
            if (WeaponPool[i] != null) eligible.Add(WeaponPool[i]);
        return eligible;
    }

    /// <summary>Atraso do loop da roleta no Reroll: o loop é ~7 dB mais alto e encobriria o clique.</summary>
    const float RerollSpinSoundDelay = 0.25f;

    async void Spin(float spinSoundDelay = 0f)
    {
        phase = ModalPhase.Spinning;
        spinButton.Visible = false;
        exitButton.Visible = false;
        rerollButton.Visible = true;
        recycleButton.Visible = true;
        declineButton.Visible = true;
        SetButtons(false);
        resultText.Text = "Girando...";
        bool spinSoundStarted = false;

        var eligiblePool = BuildEligiblePool();
        var weights = BuildPoolWeights(eligiblePool);
        // Sorte (Tabela A) decide o tier ANTES da animação; os rolos só exibem o resultado.
        int effectiveLuck = ExclusivePassiveRules.EffectiveLuckLevel(MetaProgress.LuckLevel, GameManager.Instance?.SelectedCharacterId, MetaProgress.HardcoreRun);
        int tier = LuckTables.RollWeaponTier(effectiveLuck, RunState.Rng);
        reels = WeaponSlotRoll.BuildReels(eligiblePool, tier, RunState.Rng, weights);

        for (float t = 0f; t < SpinDuration; t += SpinTick)
        {
            if (!spinSoundStarted && t >= spinSoundDelay)
            {
                spinSoundStarted = true;
                AudioManager.Instance?.StartSlotSpin();
            }
            for (int i = 0; i < 3; i++) ShowReel(i, RandomWeapon(eligiblePool));
            var tree = GetTree();
            if (tree == null) return;
            await ToSignal(tree.CreateTimer(SpinTick), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
        }

        if (!IsInstanceValid(this) || !IsInsideTree() || panel == null || !IsInstanceValid(panel)) return;

        bool anyBottomBadge = false;
        var equippedForSynergy = WeaponSystem != null && IsInstanceValid(WeaponSystem) ? WeaponSystem.Weapons : null;
        for (int i = 0; i < 3; i++)
        {
            bool evolvedOwned = WeaponSystem != null && IsInstanceValid(WeaponSystem) && WeaponSystem.Find(reels[i])?.IsEvolved == true;
            if (evolvedOwned || WeaponEvolutionCatalog.HasActiveSynergy(reels[i], equippedForSynergy, RunState.Has))
                anyBottomBadge = true;
        }

        for (int i = 0; i < 3; i++) ShowReel(i, reels[i], finalResult: true, reserveSynergySlot: anyBottomBadge);
        AudioManager.Instance?.StopSlotSpin();

        bool jackpot = SlotRules.IsJackpot(reels);
        resultText.Text = jackpot ? "JACKPOT!!! Escolha sua arma" : "Escolha uma arma ou recuse o giro";
        if (jackpot)
        {
            AudioManager.Instance?.PlayJackpot();
            JackpotFx();
        }
        else AudioManager.Instance?.PlaySlotWin();
        phase = ModalPhase.Choosing;
        SetButtons(true);
    }

    void Choose(int index)
    {
        if (phase != ModalPhase.Choosing || WeaponSystem == null || !IsInstanceValid(WeaponSystem)) return;
        SetButtons(false);

        var chosen = reels[index];
        int matches = SlotRules.CountMatches(reels, chosen);
        int levels = SlotRules.LevelsFor(matches);

        if (WeaponSystem.NeedsSlotReplacement(chosen))
        {
            phase = ModalPhase.Replacing;
            ShowReplacementModal(chosen, matches, levels);
            return;
        }

        var existing = WeaponSystem.Find(chosen);
        bool owned = existing != null;
        bool wasEvolved = existing?.IsEvolved == true;
        int before = owned ? existing.Level : 0;
        int addLevels = owned ? levels : WeaponSystem.NewWeaponLevel(levels, CurrentStage);
        WeaponSystem.AddOrUpgrade(chosen, addLevels);
        AchievementEngine.OnWeaponPurchased(chosen);
        GameManager.Instance?.SaveLoungeCheckpoint();

        var after = WeaponSystem.Find(chosen);
        int now = after != null ? after.Level : before;
        int gained = now - before;
        string shownName = wasEvolved && after != null ? after.DisplayName : chosen.WeaponName;
        string golden = now >= WeaponInstance.MaxLevel ? " (ARMA DOURADA!)" : "";
        string evolvedSuffix = after != null && after.IsEvolved && !wasEvolved ? $" ★ EVOLUIU PARA {after.DisplayName.ToUpper()}!" : "";
        if (!owned)
        {
            resultText.Text = $"{shownName} x{matches}: EQUIPADA no Slot {WeaponSystem.Weapons.Count} (Nv {now})!{evolvedSuffix}";
        }
        else if (gained <= 0)
        {
            resultText.Text = $"{shownName} já está no nível máximo (Nv {now})!{evolvedSuffix}";
        }
        else
        {
            string lvlWord = gained == 1 ? "nível" : "níveis";
            resultText.Text = $"{shownName} x{matches}: +{gained} {lvlWord}! Agora Nv {now}{golden}{evolvedSuffix}";
        }
        CloseLater();
    }

    void OnModalSlotPressed(int slotIndex)
    {
        if (phase == ModalPhase.Replacing) ConfirmReplace(slotIndex);
        else if (phase == ModalPhase.Recycling) ConfirmRecycle(slotIndex);
    }

    void OnRerollPressed()
    {
        if (phase != ModalPhase.Choosing) return;
        var gm = GameManager.Instance;
        if (gm == null) return;
        bool usedFree = RunState.TryConsumeDiceheadFreeReroll();
        if (!usedFree && !gm.TrySpendChip()) return;
        UpdateRerollButtonLabel();
        gm.SaveLoungeCheckpoint();
        RefreshChipsInfo();
        AudioManager.Instance?.PlayReroll();
        Rerolled?.Invoke();
        Spin(RerollSpinSoundDelay);
    }

    void OnRecyclePressed()
    {
        if (phase != ModalPhase.Choosing || WeaponSystem == null || !IsInstanceValid(WeaponSystem)) return;
        var eligible = new List<int>(2);
        for (int i = 0; i < WeaponSystem.Weapons.Count; i++)
            if (WeaponSystem.Weapons[i].Level < WeaponInstance.MaxLevel) eligible.Add(i);
        if (eligible.Count == 0) return;
        if (eligible.Count == 1)
        {
            ApplyRecycle(eligible[0]);
            return;
        }

        phase = ModalPhase.Recycling;
        SetButtons(false);
        var s1 = WeaponSystem.Weapons[eligible[0]];
        var s2 = WeaponSystem.Weapons[eligible[1]];
        replacePrompt.Text = "RECICLAR GIRO (+1 NÍVEL)\nEscolha qual arma equipada recebe +1 nível:";
        replaceSlot1Button.Text = $"SLOT {eligible[0] + 1}\n{s1.DisplayName} (Nv {s1.Level} → Nv {s1.Level + 1})";
        replaceSlot2Button.Text = $"SLOT {eligible[1] + 1}\n{s2.DisplayName} (Nv {s2.Level} → Nv {s2.Level + 1})";
        discardWeaponButton.Visible = false;
        replaceBox.Visible = true;
    }

    void ConfirmRecycle(int slotIndex)
    {
        if (phase != ModalPhase.Recycling) return;
        replaceBox.Visible = false;
        discardWeaponButton.Visible = true;
        ApplyRecycle(slotIndex);
    }

    void ApplyRecycle(int slotIndex)
    {
        if (WeaponSystem == null || !IsInstanceValid(WeaponSystem) || slotIndex < 0 || slotIndex >= WeaponSystem.Weapons.Count) return;
        var target = WeaponSystem.Weapons[slotIndex];
        if (target.Level >= WeaponInstance.MaxLevel) return;
        bool wasEvolved = target.IsEvolved;
        SetButtons(false);
        WeaponSystem.AddOrUpgrade(target.Data, 1);
        AchievementEngine.OnWeaponSlotRecycled();
        GameManager.Instance?.SaveLoungeCheckpoint();
        if (target.IsEvolved == wasEvolved) AudioManager.Instance?.PlayRecycle(); // ao evoluir, só o jingle toca
        Recycled?.Invoke(target);
        string golden = target.Level >= WeaponInstance.MaxLevel ? " (ARMA DOURADA!)" : "";
        string shownName = wasEvolved ? target.DisplayName : target.Data.WeaponName;
        string evolvedSuffix = target.IsEvolved && !wasEvolved ? $" ★ EVOLUIU PARA {target.DisplayName.ToUpper()}!" : "";
        resultText.Text = $"Giro reciclado! {shownName} +1 nível (agora Nv {target.Level}){golden}{evolvedSuffix}";
        CloseLater();
    }

    void ShowReplacementModal(WeaponData chosen, int matches, int levels)
    {
        pendingWeapon = chosen;
        pendingMatches = matches;
        pendingLevels = levels;

        var s1 = WeaponSystem.Weapons[0];
        var s2 = WeaponSystem.Weapons[1];
        int stage = CurrentStage;
        int newLv1 = WeaponSystem.InheritedSwapLevel(s1.Level, levels, stage);
        int newLv2 = WeaponSystem.InheritedSwapLevel(s2.Level, levels, stage);
        replacePrompt.Text = $"2 SLOTS OCUPADOS! {chosen.WeaponName} x{matches} (tier {matches}x)\nHerança de 70% (ou Piso do Ato): a nova arma mantém o maior valor!";
        replaceSlot1Button.Text = $"SUBSTITUIR SLOT 1\n{s1.DisplayName} (Nv {s1.Level}) → Nv {newLv1}";
        replaceSlot2Button.Text = $"SUBSTITUIR SLOT 2\n{s2.DisplayName} (Nv {s2.Level}) → Nv {newLv2}";
        discardWeaponButton.Visible = true;
        replaceBox.Visible = true;
    }

    void BackToReels()
    {
        if (phase != ModalPhase.Replacing && phase != ModalPhase.Recycling) return;
        AudioManager.Instance?.PlaySelect();
        pendingWeapon = null;
        replaceBox.Visible = false;
        discardWeaponButton.Visible = true;
        phase = ModalPhase.Choosing;
        SetButtons(true);
    }

    void ConfirmReplace(int slotIndex)
    {
        if (phase != ModalPhase.Replacing || pendingWeapon == null || WeaponSystem == null || !IsInstanceValid(WeaponSystem)) return;
        string oldName = slotIndex < WeaponSystem.Weapons.Count ? WeaponSystem.Weapons[slotIndex].DisplayName : $"Slot {slotIndex + 1}";
        var w = pendingWeapon;
        int matches = pendingMatches;
        int levels = pendingLevels;
        pendingWeapon = null;
        replaceBox.Visible = false;

        WeaponSystem.ReplaceSlot(slotIndex, w, levels, inheritLevel: true, stage: CurrentStage);
        AchievementEngine.OnWeaponPurchased(w);
        var installed = slotIndex < WeaponSystem.Weapons.Count ? WeaponSystem.Weapons[slotIndex] : null;
        int finalLevel = installed != null ? installed.Level : levels;
        string evolvedSuffix = installed != null && installed.IsEvolved ? $" ★ EVOLUIU PARA {installed.DisplayName.ToUpper()}!" : "";
        GameManager.Instance?.SaveLoungeCheckpoint();
        resultText.Text = $"Slot {slotIndex + 1} ({oldName}) substituído por {w.WeaponName} x{matches} (Nv {finalLevel})!{evolvedSuffix}";
        CloseLater();
    }

    void DiscardPending()
    {
        if (phase != ModalPhase.Replacing || pendingWeapon == null) return;
        var w = pendingWeapon;
        pendingWeapon = null;
        replaceBox.Visible = false;
        resultText.Text = $"{w.WeaponName} descartada. Suas armas continuam as mesmas.";
        CloseLater();
    }

    void Decline()
    {
        if (phase != ModalPhase.Choosing) return;
        SetButtons(false);
        resultText.Text = "Giro recusado. Suas armas continuam as mesmas.";
        CloseLater();
    }

    void CloseImmediate()
    {
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (phase != ModalPhase.Idle) return;
        AudioManager.Instance?.StopSlotSpin();
        phase = ModalPhase.Closed;
        activeStation = null;
        pendingWeapon = null;
        if (replaceBox != null) replaceBox.Visible = false;
        if (panel != null && IsInstanceValid(panel)) panel.Visible = false;
        GameManager.Instance?.SetPaused(false);
    }

    async void CloseLater()
    {
        phase = ModalPhase.Closing;
        var tree = GetTree();
        if (tree == null) return;
        await ToSignal(tree.CreateTimer(CloseDelay), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (panel == null || !IsInstanceValid(panel) || !panel.Visible) return;
        phase = ModalPhase.Closed;
        activeStation = null;
        pendingWeapon = null;
        panel.Visible = false;
        GameManager.Instance?.SetPaused(false);
    }

    /// <summary>Jackpot: clarão dourado e confete saindo dos 3 rolos.</summary>
    void JackpotFx()
    {
        GameFeel.Flash(this, GameFeel.Gold);
        GameFeel.Shake(10f, 0.4f);
        for (int i = 0; i < 3; i++)
            GameFeel.Burst(this, buttons[i].GetGlobalRect().GetCenter(), i == 1 ? GameFeel.Gold : GameFeel.Neon, 40, 520f, 1.1f, 16f);
        GameFeel.Burst(this, buttons[1].GetGlobalRect().GetCenter(), GameFeel.Cyan, 24, 620f, 1.0f, 14f);
    }

    WeaponData RandomWeapon(IReadOnlyList<WeaponData> pool) =>
        pool != null && pool.Count > 0 ? pool[RunState.Rng.Next(pool.Count)] : WeaponPool[RunState.Rng.Next(WeaponPool.Count)];

    /// <summary>
    /// Formata a linha de nível exibida sob o nome da arma no rolo final do Caça-níquel:
    /// deixa claro o nível atual → novo nível (para arma equipada) ou o nível inicial/herdado (para arma nova).
    /// </summary>
    public static string FormatReelLevelLine(int ownedLevel, int rolledMatches, bool needsReplacement, int slot1Level, int slot2Level, int stage = 1)
    {
        int gain = SlotRules.LevelsFor(rolledMatches);
        if (ownedLevel >= WeaponInstance.MaxLevel)
            return $"Nv {ownedLevel} (MÁX)";
        if (ownedLevel > 0)
        {
            int nextLv = Mathf.Min(WeaponInstance.MaxLevel, ownedLevel + gain);
            int diff = nextLv - ownedLevel;
            return nextLv >= WeaponInstance.MaxLevel
                ? $"Nv {ownedLevel} → Nv {nextLv} ★ (+{diff})"
                : $"Nv {ownedLevel} → Nv {nextLv} (+{diff})";
        }
        int floorLv = WeaponSystem.NewWeaponLevel(gain, stage);
        if (needsReplacement)
        {
            int lv1 = WeaponSystem.InheritedSwapLevel(slot1Level, gain, stage);
            int lv2 = WeaponSystem.InheritedSwapLevel(slot2Level, gain, stage);
            if (lv1 == lv2)
                return lv1 > floorLv ? $"Nova · Nv {lv1} (herda)" : $"Nova · Nv {lv1}";
            int lo = Mathf.Min(lv1, lv2);
            int hi = Mathf.Max(lv1, lv2);
            return $"Nova · Nv {lo} ou {hi}";
        }
        return rolledMatches > 1 ? $"Nova · Nv {floorLv} ({rolledMatches}x)" : $"Nova · Nv {floorLv}";
    }

    void ShowReel(int i, WeaponData w, bool finalResult = false, bool reserveSynergySlot = false)
    {
        var tex = LoadTexture(WeaponFramePath(w));
        icons[i].Texture = tex;
        icons[i].Visible = tex != null;
        colors[i].Visible = false;

        if (tex != null) ApplyWeaponLabelLayout(i, reserveSynergySlot: finalResult && reserveSynergySlot);
        else ApplyCenteredLabelLayout(i, 22);

        bool hasWs = WeaponSystem != null && IsInstanceValid(WeaponSystem);
        var owned = hasWs ? WeaponSystem.Find(w) : null;
        string weaponTitle = owned != null && owned.IsEvolved ? owned.DisplayName : w.WeaponName;
        if (!finalResult)
        {
            if (synergyBadgePanels[i] != null) synergyBadgePanels[i].Visible = false;
            if (slotPrestiges[i] != null) slotPrestiges[i].Tier = WeaponPrestigeTier.None;
            if (tex != null) ApplyWeaponLabelLayout(i, reserveSynergySlot: false);
            CasinoUiTheme.StyleOptionCardButton(buttons[i], CasinoUiTheme.Gold, highlighted: true);
            if (owned != null && owned.Level >= WeaponInstance.MaxLevel)
            {
                labels[i].AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
                labels[i].Text = $"{weaponTitle}\nNv {owned.Level} (MÁX)";
            }
            else if (owned != null)
            {
                labels[i].AddThemeColorOverride("font_color", CasinoUiTheme.Cyan);
                labels[i].Text = $"{weaponTitle}\nNv {owned.Level}";
            }
            else
            {
                labels[i].AddThemeColorOverride("font_color", Colors.White);
                labels[i].Text = $"{w.WeaponName}\nNova";
            }
            return;
        }

        bool isAlreadyEvolved = owned?.IsEvolved == true;
        bool hasSynergy = WeaponEvolutionCatalog.HasActiveSynergy(w, hasWs ? WeaponSystem.Weapons : null, RunState.Has);
        if (synergyBadgePanels[i] != null)
        {
            synergyBadgePanels[i].Visible = hasSynergy || isAlreadyEvolved;
            synergyBadges[i].Text = hasSynergy ? "◆ SINERGIA ATIVA" : "◆ EVOLUÍDA";
        }
        bool willBeGold = owned != null && (owned.Level >= WeaponInstance.MaxLevel || owned.Level + SlotRules.LevelsFor(SlotRules.CountMatches(reels, w)) >= WeaponInstance.MaxLevel);
        bool willBeDiamond = hasSynergy || isAlreadyEvolved;
        CasinoUiTheme.StyleOptionCardButton(buttons[i],
            (willBeGold && willBeDiamond) ? WeaponEvolutionCatalog.DiamondGoldColor
            : willBeDiamond ? WeaponEvolutionCatalog.DiamondColor
            : CasinoUiTheme.Gold,
            highlighted: true);
        if (slotPrestiges[i] != null)
        {
            slotPrestiges[i].Tier = (willBeGold && willBeDiamond)
                ? WeaponPrestigeTier.DiamondGold
                : willBeDiamond
                    ? WeaponPrestigeTier.Diamond
                    : willBeGold
                        ? WeaponPrestigeTier.Gold
                        : WeaponPrestigeTier.None;
            slotPrestiges[i].SyncParentStyleNow();
        }

        int matches = SlotRules.CountMatches(reels, w);
        bool needsReplace = hasWs && WeaponSystem.NeedsSlotReplacement(w);
        int s1Lv = hasWs && WeaponSystem.Weapons.Count > 0 ? WeaponSystem.Weapons[0].Level : 1;
        int s2Lv = hasWs && WeaponSystem.Weapons.Count > 1 ? WeaponSystem.Weapons[1].Level : 1;
        int ownedLv = owned != null ? owned.Level : 0;
        string levelLine = FormatReelLevelLine(ownedLv, matches, needsReplace, s1Lv, s2Lv, CurrentStage);

        if (owned != null && (owned.Level >= WeaponInstance.MaxLevel || owned.Level + SlotRules.LevelsFor(matches) >= WeaponInstance.MaxLevel))
            labels[i].AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        else if (owned != null)
            labels[i].AddThemeColorOverride("font_color", CasinoUiTheme.Cyan);
        else
            labels[i].AddThemeColorOverride("font_color", Colors.White);

        labels[i].Text = $"{weaponTitle}\n{levelLine}";
    }

    public static string WeaponFramePath(WeaponData w)
    {
        if (w == null) return "res://assets/molduras/armas/pistola.png";
        string key = (w.WeaponName + " " + w.ResourcePath).ToLowerInvariant();
        if (key.Contains("revolver") || key.Contains("revólver")) return "res://assets/molduras/armas/revolver.png";
        if (key.Contains("escopeta") || key.Contains("shotgun")) return "res://assets/molduras/armas/escopeta.png";
        if (key.Contains("metralhadora") || key.Contains("smg") || key.Contains("machine")) return "res://assets/molduras/armas/metralhadora.png";
        if (key.Contains("ak47") || key.Contains("ak-47")) return "res://assets/molduras/armas/ak47.png";
        if (key.Contains("m4")) return "res://assets/molduras/armas/m4.png";
        if (key.Contains("sniper")) return "res://assets/molduras/armas/sniper.png";
        if (key.Contains("rifle") || key.Contains("fuzil") || key.Contains("lancadados")) return "res://assets/molduras/armas/rifle.png";
        return "res://assets/molduras/armas/pistola.png";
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

    void SetButtons(bool on)
    {
        for (int i = 0; i < 3; i++)
            buttons[i].Disabled = !on;
        UpdateRerollButtonLabel();
        rerollButton.Disabled = !on || !CanAffordReroll();
        recycleButton.Disabled = !on || !CanRecycleAnyWeapon();
        declineButton.Disabled = !on;
    }
}
