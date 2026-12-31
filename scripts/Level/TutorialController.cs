using System.Collections.Generic;
using Godot;

/// <summary>Etapas sequenciais da Fase 0 — Tutorial interativo com delay de 2s entre missões (#60, #116, #146).</summary>
public enum TutorialStep
{
    Move = 0,
    Dash = 1,
    DefeatFichona = 2,
    Streak = 3,
    Reload = 4,
    ToggleAim = 5,
    GoldenAndChips = 6,
    UseBar = 7,
    UseDrink = 8,
    UseWeaponSlot = 9,
    SwitchWeapon = 10,
    RerollAndRecycle = 11,
    UseRoulette = 12,
    DefeatWithNewWeapon = 13,
    HazardUnstableSlot = 14,
    HazardRouletteZone = 15,
    HazardVipSpotlight = 16,
    ExitDoor = 17,
}

/// <summary>
/// Controlador da Fase 0 (Tutorial jogável, #60, #116 e #146): guia o jogador em tempo real com delay de 2s
/// entre missões, leitura de Colisão Única, Fichona + Troco com HP real, Streak (Mão Quente), Elite Dourado (10 Fichas),
/// Balcão do Bar, uso de bebida [Z/X/C], Caça-níquel de Armas, troca de arma, Reroll (+1 Ficha) +
/// Reciclar Giro (+1 Nível), Evolução de Arma ao vivo na Mesa de Roleta, combate real com a forma evoluída,
/// demonstração 1-a-1 dos Hazards dos 3 Atos (Caça-Níquel Instável, Zona de Roleta e Holofote VIP) e proteção anti-morte.
/// </summary>
public partial class TutorialController : Node
{
    public const float StepTransitionDelay = 2.0f;
    /// <summary>Janela fluida de leitura/posicionamento antes de spawnar inimigos em etapas de combate/Hazard (#116).</summary>
    public const float StepIntroDelay = 1.8f;
    public const float MinTrainingSpawnDistancePx = 260f;

    [Export] public EnemyData FichaType { get; set; }
    [Export] public EnemyData FichonaType { get; set; }
    [Export] public NodePath ExitPath { get; set; }

    public static TutorialController Instance { get; private set; }

    public TutorialStep Step { get; private set; } = TutorialStep.Move;

    /// <summary>Estação exigida pela etapa atual do Tutorial (para o Wayfinder priorizar).</summary>
    public LoungeStationType? RequiredStation => Step switch
    {
        TutorialStep.UseBar => LoungeStationType.Bar,
        TutorialStep.UseWeaponSlot => LoungeStationType.WeaponSlot,
        TutorialStep.RerollAndRecycle => LoungeStationType.WeaponSlot,
        TutorialStep.UseRoulette => LoungeStationType.Roulette,
        _ => null,
    };

    /// <summary>Posição do Hazard ativo durante as etapas individuais dos 3 Atos (para o Wayfinder guiar).</summary>
    public Vector2? ObjectiveWorldPosition
    {
        get
        {
            if (waitingTransition) return null;
            return Step switch
            {
                TutorialStep.HazardUnstableSlot when demoUnstableSlot != null && IsInstanceValid(demoUnstableSlot) && !demoUnstableSlot.IsExploded
                    => demoUnstableSlot.GlobalPosition,
                TutorialStep.HazardRouletteZone when demoRouletteZone != null && IsInstanceValid(demoRouletteZone)
                    => demoRouletteZone.GlobalPosition,
                TutorialStep.HazardVipSpotlight when demoVipSpotlight != null && IsInstanceValid(demoVipSpotlight)
                    => demoVipSpotlight.GlobalPosition,
                _ => null,
            };
        }
    }

    const float RequiredMoveDistance = 240f;
    const int TrainingGoldenChips = 10; // 1 Bar + 2 Armas + 3 Reroll/Reciclar + 4 Roleta
    const int RequiredSpotlightKills = 2;
    const int RequiredStreakKills = 2;
    const float TrackerWidth = 434f;

    CanvasLayer uiLayer;
    PanelContainer trackerCard;
    Label headerCounterLabel;
    PanelContainer activeCard;
    Label activeTitleLabel;
    Label activeHintLabel;
    ColorRect progressBg;
    ColorRect progressFill;
    VBoxContainer miniListCol;
    float lastTrackerTop = -1f;

    SlotMachineUI boundSlotMachine;

    Vector2 lastPlayerPos;
    bool hasLastPlayerPos;
    float movedDistance;
    float transitionTimer;
    bool waitingTransition;
    float introTimer;
    bool waitingIntro;

    bool fichonaSpawned;
    int streakKills;
    bool initialAutoAim;
    bool goldenSpawned;
    bool goldenDead;
    int storedDrinksAtStepStart;
    int prevSelectedWeapon;

    // #116: Reroll (+1 Ficha) + Reciclar (+1 Nível)
    bool didReroll;
    bool didRecycle;

    // #116: Evolução de arma na Mesa de Roleta
    bool rouletteWrongPickNotified;

    // #116: Combate com arma evoluída (1 Fichona robusta + 2 Fichas resistentes)
    bool evolvedWaveSpawned;
    int lastSelectedWeaponForEvolvedHint = -1;

    // #116: Hazards dos 3 Atos (1 por etapa, limpo ao concluir)
    bool hazardStepInitialized;
    UnstableSlot demoUnstableSlot;
    RouletteZone demoRouletteZone;
    VipSpotlight demoVipSpotlight;
    PanelContainer activeHazardPlaque;
    Label activeHazardPlaqueLabel;

    bool lastAutoAimForHazardLabel;
    RouletteZone.Phase lastRouletteZonePhase;
    bool rouletteZoneEntered;
    bool rouletteZoneKillDone;
    int rouletteZoneMisses;
    int spotlightKills;
    int spotlightMisses;
    bool lastSpotlightKillWasLit;

    bool exitOpened;

    static readonly string[] StepTitles =
    {
        "Mova-se e observe a Colisão Única [WASD]",
        "Faça 1 Dash para esquivar [Espaço]",
        "Derrote a Fichona e o Troco",
        "Domine o Streak (Mão Quente): 2 abates seguidos",
        "Recarregue sua arma manualmente [R]",
        "Alterne a Mira Automática / Manual [T]",
        "Derrote o Elite Dourado e pegue as Fichas",
        "Compre e guarde uma Bebida no Bar [E]",
        "Use sua bebida guardada [Z / X / C]",
        "Pegue uma nova arma no Caça-níquel [E]",
        "Troque para a nova arma [1 / 2 ou Scroll]",
        "Use Reroll (+1 Ficha) e Reciclar (+1 Nv)",
        "Evolua sua arma na Mesa de Roleta [E]",
        "Teste a Arma Evoluída na mini-onda",
        "Ato 1: Exploda o Caça-Níquel Instável",
        "Ato 2: Lute dentro da Zona de Roleta",
        "Ato 3: Abata 2 Fichas sob o Holofote VIP",
        "Atravesse a porta superior!",
    };

    public static TutorialStep AdvanceStep(TutorialStep current) =>
        current < TutorialStep.ExitDoor ? current + 1 : TutorialStep.ExitDoor;

    /// <summary>Etapas de combate/Hazard ganham janela fluida de leitura antes do spawn dos inimigos (reutilizável em CP8/CP9).</summary>
    public static float IntroDelayForStep(TutorialStep step) => step switch
    {
        TutorialStep.DefeatFichona => StepIntroDelay,
        TutorialStep.Streak => StepIntroDelay,
        TutorialStep.GoldenAndChips => StepIntroDelay,
        TutorialStep.DefeatWithNewWeapon => StepIntroDelay,
        TutorialStep.HazardUnstableSlot => StepIntroDelay,
        TutorialStep.HazardRouletteZone => StepIntroDelay,
        TutorialStep.HazardVipSpotlight => StepIntroDelay,
        _ => 0f,
    };

    /// <summary>Estima o DPS efetivo de uma instância de arma (incluindo nível, passivas, melhorias e forma evoluída).</summary>
    public static float EstimateWeaponDps(WeaponInstance w)
    {
        if (w?.Data == null) return 40f;
        var d = w.Data;
        float dmgMult = 1f + RunState.WeaponDamageBonus(w.SlotIndex) + MetaProgress.DamageBonus;
        float perShot = d.Damage(w.Level) * Mathf.Max(1, d.ProjectilesPerShot) * dmgMult;

        if (d.Behavior == WeaponData.WeaponBehavior.Boomerang)
            perShot *= w.Evolution == WeaponEvolutionId.BolsaGiratoria ? 3.1f : 2.0f;

        perShot *= w.Evolution switch
        {
            WeaponEvolutionId.PistolasGemeas => 1.30f,
            WeaponEvolutionId.CanoDuplo => 1.35f,
            WeaponEvolutionId.BalaMarcada => 1.20f,
            WeaponEvolutionId.Granada => 1.60f,
            WeaponEvolutionId.BastaoDeChoque => 1.55f,
            _ => 1.0f,
        };

        float interval = Mathf.Max(0.08f, d.FireInterval * (w.Level >= 5 ? 1f / 1.15f : 1f));
        int mag = Mathf.Max(1, w.MagazineSize);
        float cycleTime = mag * interval + Mathf.Max(0.15f, w.EffectiveReloadTime());
        float sustained = (perShot * mag) / Mathf.Max(0.20f, cycleTime);

        if (d.Behavior == WeaponData.WeaponBehavior.HazardLob && d.PuddleDPS > 0f)
        {
            float puddleDps = d.PuddleDPS * (1f + 0.10f * Mathf.Max(0, w.Level - 1)) * dmgMult
                * (w.Evolution == WeaponEvolutionId.DrinkDaCasa ? WeaponEvolutionCatalog.HouseDrinkDpsMultiplier : 1f);
            sustained += puddleDps;
        }

        // Garante que armas de alto burst (Escopeta/Sniper/Bomba) não evaporem o alvo de treino em 1 tiro.
        float burstFloor = perShot * 0.85f;
        return Mathf.Max(40f, Mathf.Max(sustained, burstFloor));
    }

    /// <summary>Calcula multiplicador de HP calibrado pelo DPS real da build para o alvo durar ~targetSecondsToKill.</summary>
    public static float ComputeTrainingHpMultiplier(
        EnemyData baseEnemy,
        IReadOnlyList<WeaponInstance> weapons,
        float targetSecondsToKill,
        float minMultiplier = 1f,
        float maxMultiplier = 14f,
        float maxTargetHpCap = float.PositiveInfinity)
    {
        float baseHp = baseEnemy != null && baseEnemy.MaxHp > 1f ? baseEnemy.MaxHp : 22f;
        float bestDps = 40f;
        if (weapons != null)
        {
            for (int i = 0; i < weapons.Count; i++)
                bestDps = Mathf.Max(bestDps, EstimateWeaponDps(weapons[i]));
        }
        float desiredHp = Mathf.Min(maxTargetHpCap, bestDps * Mathf.Max(0.4f, targetSecondsToKill));
        return Mathf.Clamp(desiredHp / baseHp, minMultiplier, maxMultiplier);
    }

    /// <summary>Garante distância mínima segura entre um spawn de treino e o jogador (evita tiro à queima-roupa no frame 0).</summary>
    public static Vector2 PickSafeTrainingSpawn(Vector2 preferred, Vector2 playerPos, float minDistPx = MinTrainingSpawnDistancePx)
    {
        var arena = Arena.Instance;
        bool IsUsable(Vector2 p) =>
            p.DistanceTo(playerPos) >= minDistPx && (arena == null || !arena.IsSolid(p));

        if (IsUsable(preferred)) return preferred;

        Vector2[] candidates =
        {
            new Vector2(-preferred.X, preferred.Y),
            new Vector2(preferred.X, -preferred.Y),
            new Vector2(-preferred.X, -preferred.Y),
            new Vector2(0f, -210f),
            new Vector2(-260f, -80f),
            new Vector2(260f, -80f),
            new Vector2(0f, 180f),
        };
        for (int i = 0; i < candidates.Length; i++)
            if (IsUsable(candidates[i])) return candidates[i];
        return preferred;
    }

    public override void _Ready()
    {
        Instance = this;
        FichaType ??= GD.Load<EnemyData>("res://resources/enemies/CrupieVeloz.tres");
        FichonaType ??= GD.Load<EnemyData>("res://resources/enemies/Capanga.tres");

        // Contorno preto nítido no rótulo da saída do tutorial
        var exit = !string.IsNullOrEmpty(ExitPath) ? GetNodeOrNull<ExitDoor>(ExitPath) : ExitDoor.Instance;
        if (exit?.GetNodeOrNull<Label>("Label") is Label exitLbl)
        {
            exitLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            CasinoUiTheme.ApplyOutline(exitLbl, 5);
        }

        BuildTrackerUi();
        RefreshTrackerUi();

        if (EnemySpawner.Instance != null)
            EnemySpawner.Instance.EnemyRemoved += OnEnemyRemoved;
        Enemy.KilledUnderSpotlight += OnEnemyKilledUnderSpotlight;
        Enemy.KilledFromRouletteZone += OnEnemyKilledFromRouletteZone;

        CallDeferred(nameof(BindSlotMachineEvents));
        CallDeferred(nameof(ShowWelcomeBanner));
    }

    void BindSlotMachineEvents()
    {
        if (boundSlotMachine != null && IsInstanceValid(boundSlotMachine)) return;
        var slot = SlotMachineUI.Instance ?? GetTree()?.CurrentScene?.GetNodeOrNull<SlotMachineUI>("Canvas_SlotMachine");
        if (slot == null || !IsInstanceValid(slot)) return;
        boundSlotMachine = slot;
        boundSlotMachine.Rerolled += OnSlotRerolled;
        boundSlotMachine.Recycled += OnSlotRecycled;
    }

    void ShowWelcomeBanner()
    {
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        HUD.Instance?.ShowBanner("BEM-VINDO À FASE 0 — TUTORIAL!\nSIGA AS MISSÕES NO CANTO SUPERIOR ESQUERDO", CasinoUiTheme.Cyan, 3.8f);
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        if (EnemySpawner.Instance != null && IsInstanceValid(EnemySpawner.Instance))
            EnemySpawner.Instance.EnemyRemoved -= OnEnemyRemoved;
        Enemy.KilledUnderSpotlight -= OnEnemyKilledUnderSpotlight;
        Enemy.KilledFromRouletteZone -= OnEnemyKilledFromRouletteZone;
        if (boundSlotMachine != null && IsInstanceValid(boundSlotMachine))
        {
            boundSlotMachine.Rerolled -= OnSlotRerolled;
            boundSlotMachine.Recycled -= OnSlotRecycled;
            boundSlotMachine = null;
        }
    }

    void BuildTrackerUi()
    {
        uiLayer = new CanvasLayer { Layer = 5, ProcessMode = ProcessModeEnum.Pausable };
        AddChild(uiLayer);

        // Cartão auto-ajustável no canto superior esquerdo (nunca corta dicas longas nem sobrepõe a barra de HP)
        trackerCard = new PanelContainer
        {
            AnchorLeft = 0f, AnchorRight = 0f,
            AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = 14f, OffsetRight = 14f + TrackerWidth,
            OffsetTop = 88f, OffsetBottom = 88f,
            CustomMinimumSize = new Vector2(TrackerWidth, 0f),
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        CasinoUiTheme.StylePanel(trackerCard, CasinoUiTheme.Gold, marginH: 14, marginV: 11, bgAlpha: 0.92f);
        uiLayer.AddChild(trackerCard);

        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 7);
        trackerCard.AddChild(col);

        var headerRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        headerRow.AddThemeConstantOverride("separation", 8);
        col.AddChild(headerRow);

        headerCounterLabel = CasinoUiTheme.MakeSectionHeader($"MISSÃO 1/{StepTitles.Length} · FASE 0", CasinoUiTheme.Gold, 15);
        headerCounterLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        headerCounterLabel.VerticalAlignment = VerticalAlignment.Center;
        headerRow.AddChild(headerCounterLabel);

        var skipBtn = new Button
        {
            Text = "PULAR",
            CustomMinimumSize = new Vector2(80f, 30f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(skipBtn, UiTone.Slate, fontSize: 12, minHeight: 30f);
        skipBtn.Pressed += () =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            if (SlotMachineUI.IsOpen || LoungeModalUI.IsOpen || GetTree().Paused) return;
            GameManager.Instance?.FinishTutorial(skipped: true);
        };
        headerRow.AddChild(skipBtn);

        activeCard = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        CasinoUiTheme.StyleCard(activeCard, CasinoUiTheme.Cyan, new Color(0.14f, 0.08f, 0.28f, 0.96f), padH: 12, padV: 9, radius: 10);
        col.AddChild(activeCard);

        var activeCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        activeCol.AddThemeConstantOverride("separation", 5);
        activeCard.AddChild(activeCol);

        activeTitleLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        activeTitleLabel.AddThemeFontSizeOverride("font_size", 16);
        activeTitleLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        activeTitleLabel.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(activeTitleLabel, 3, shadow: false);
        activeCol.AddChild(activeTitleLabel);

        activeHintLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        activeHintLabel.AddThemeFontSizeOverride("font_size", 13);
        activeHintLabel.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        activeHintLabel.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        activeCol.AddChild(activeHintLabel);

        progressBg = new ColorRect
        {
            CustomMinimumSize = new Vector2(0f, 8f),
            Color = new Color(0.08f, 0.04f, 0.16f, 0.95f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        progressFill = new ColorRect
        {
            AnchorLeft = 0f, AnchorRight = 0f, AnchorTop = 0f, AnchorBottom = 1f,
            OffsetLeft = 0f, OffsetRight = 0f, OffsetTop = 0f, OffsetBottom = 0f,
            Color = CasinoUiTheme.Cyan,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        progressBg.AddChild(progressFill);
        activeCol.AddChild(progressBg);

        miniListCol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        miniListCol.AddThemeConstantOverride("separation", 3);
        col.AddChild(miniListCol);
    }

    void FitTrackerLayout(bool force = false)
    {
        if (trackerCard == null || !IsInstanceValid(trackerCard)) return;
        float topLeftBottom = HUD.Instance != null && IsInstanceValid(HUD.Instance)
            ? HUD.Instance.TopLeftPanelBottom
            : 76f;
        float desiredTop = Mathf.Max(88f, topLeftBottom + 12f);
        if (!force && Mathf.IsEqualApprox(lastTrackerTop, desiredTop)) return;
        lastTrackerTop = desiredTop;
        trackerCard.OffsetLeft = 14f;
        trackerCard.OffsetRight = 14f + TrackerWidth;
        trackerCard.OffsetTop = desiredTop;
        trackerCard.OffsetBottom = desiredTop;
        trackerCard.ResetSize();
        CallDeferred(nameof(ApplyTrackerDeferredResetSize));
    }

    void ApplyTrackerDeferredResetSize()
    {
        if (!IsInstanceValid(this) || trackerCard == null || !IsInstanceValid(trackerCard)) return;
        trackerCard.Size = new Vector2(TrackerWidth, 0f);
        trackerCard.ResetSize();
    }

    public override void _Process(double delta)
    {
        FitTrackerLayout();
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing || GetTree().Paused) return;

        var player = PlayerController.Instance;
        if (player == null || !IsInstanceValid(player)) return;

        // Proteção anti-morte no tutorial: nunca deixa o jogador perder na Fase 0.
        if (player.CurrentHp < player.MaxHp * 0.28f)
        {
            player.Heal(player.MaxHp * 0.65f);
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -38f), "TREINO: HP RESTAURADO!", CasinoUiTheme.Emerald, 20);
        }

        // Mantém a etiqueta compacta acompanhando o Holofote VIP enquanto ele está ativo
        if (Step == TutorialStep.HazardVipSpotlight && demoVipSpotlight != null && IsInstanceValid(demoVipSpotlight)
            && activeHazardPlaque != null && IsInstanceValid(activeHazardPlaque))
        {
            float halfW = activeHazardPlaque.Size.X > 10f ? activeHazardPlaque.Size.X * 0.5f : 120f;
            activeHazardPlaque.GlobalPosition = demoVipSpotlight.GlobalPosition + new Vector2(-halfW, -196f);
        }

        // Delay de 2s entre concluir uma missão e iniciar a próxima
        if (waitingTransition)
        {
            transitionTimer -= (float)delta;
            UpdateProgressBar(1f - Mathf.Clamp(transitionTimer / StepTransitionDelay, 0f, 1f));
            if (transitionTimer <= 0f)
            {
                waitingTransition = false;
                BeginStep(AdvanceStep(Step));
            }
            return;
        }

        // Janela fluida de leitura/posicionamento antes do spawn de inimigos (arma automática fica em silêncio!)
        if (waitingIntro)
        {
            introTimer -= (float)delta;
            float delay = Mathf.Max(0.1f, IntroDelayForStep(Step));
            UpdateProgressBar(1f - Mathf.Clamp(introTimer / delay, 0f, 1f));
            if (Step == TutorialStep.HazardUnstableSlot)
            {
                if (AimSettings.Auto != lastAutoAimForHazardLabel)
                {
                    lastAutoAimForHazardLabel = AimSettings.Auto;
                    if (activeHazardPlaqueLabel != null && IsInstanceValid(activeHazardPlaqueLabel))
                        activeHazardPlaqueLabel.Text = FormatUnstableSlotPlaque();
                }
                // Caso o jogador já exploda o Caça-Níquel durante a janela de apresentação, conclui imediatamente.
                if (demoUnstableSlot == null || !IsInstanceValid(demoUnstableSlot) || demoUnstableSlot.IsExploded)
                {
                    waitingIntro = false;
                    TickHazardUnstableSlot(player);
                    return;
                }
            }
            if (introTimer <= 0f)
            {
                waitingIntro = false;
                StartStepCombatAfterIntro(player);
                RefreshTrackerUi();
            }
            return;
        }

        switch (Step)
        {
            case TutorialStep.Move:
                TickMove(player);
                break;
            case TutorialStep.Dash:
                if (player.IsRolling) CompleteCurrentStep();
                break;
            case TutorialStep.DefeatFichona:
                TickFichonaWave();
                break;
            case TutorialStep.Reload:
                TickReload(player);
                break;
            case TutorialStep.ToggleAim:
                if (AimSettings.Auto != initialAutoAim || Input.IsActionJustPressed("toggle_aim"))
                    CompleteCurrentStep();
                break;
            case TutorialStep.GoldenAndChips:
                if (goldenDead && DropManager.CountPendingChips() == 0) CompleteCurrentStep();
                break;
            case TutorialStep.UseBar:
                TickUseBar(player, gm);
                break;
            case TutorialStep.UseDrink:
                TickUseDrink();
                break;
            case TutorialStep.UseWeaponSlot:
                TickUseWeaponSlot(player, gm);
                break;
            case TutorialStep.SwitchWeapon:
                TickSwitchWeapon(player);
                break;
            case TutorialStep.RerollAndRecycle:
                TickRerollAndRecycle(player, gm);
                break;
            case TutorialStep.UseRoulette:
                TickUseRoulette(player, gm);
                break;
            case TutorialStep.DefeatWithNewWeapon:
                TickEvolvedTestWave(player);
                break;
            case TutorialStep.HazardUnstableSlot:
                TickHazardUnstableSlot(player);
                break;
            case TutorialStep.HazardRouletteZone:
                TickHazardRouletteZone(player);
                break;
            case TutorialStep.HazardVipSpotlight:
                TickHazardVipSpotlight(player);
                break;
            case TutorialStep.ExitDoor:
                if (!exitOpened) OpenTutorialExit();
                break;
        }
    }

    void BeginStep(TutorialStep next)
    {
        CleanupCurrentHazardDemo();
        hazardStepInitialized = false;
        waitingIntro = false;
        introTimer = 0f;
        Step = next;

        var gm = GameManager.Instance;
        var player = PlayerController.Instance;
        var ws = player?.GetNodeOrNull<WeaponSystem>("WeaponSystem");

        if (Step == TutorialStep.DefeatFichona)
            HUD.Instance?.ShowBanner("UMA FICHONA VEM AÍ!\nAO MORRER ELA SE DIVIDE EM FICHAS MENORES", CasinoUiTheme.Gold, 3.0f);
        else if (Step == TutorialStep.Streak)
        {
            streakKills = 0;
            gm?.ResetStreak();
            HUD.Instance?.ShowBanner("STREAK EM JOGO!\nABATA OS INIMIGOS SEGUIDOS SEM LEVAR DANO DIRETO À VIDA", CasinoUiTheme.Cyan, 3.0f);
        }
        else if (Step == TutorialStep.ToggleAim)
            initialAutoAim = AimSettings.Auto;
        else if (Step == TutorialStep.GoldenAndChips)
            HUD.Instance?.ShowBanner($"ELITE DOURADO CHEGANDO!\nABATA-O PARA GANHAR {TrainingGoldenChips} FICHAS DE CASSINO", CasinoUiTheme.Gold, 3.2f);
        else if (Step == TutorialStep.UseDrink)
        {
            if (CountStoredDrinks() == 0)
                RunState.StoreDrink(DrinkType.Damage);
            storedDrinksAtStepStart = CountStoredDrinks();
        }
        else if (Step == TutorialStep.SwitchWeapon && ws != null)
            prevSelectedWeapon = ws.Selected;
        else if (Step == TutorialStep.RerollAndRecycle)
            PrepareRerollAndRecycleStep(player, ws, gm);
        else if (Step == TutorialStep.UseRoulette)
            PrepareEvolutionRouletteStep(player, ws, gm);
        else if (Step == TutorialStep.DefeatWithNewWeapon)
            HUD.Instance?.ShowBanner($"TESTE {GetEvolvedWeaponName(ws).ToUpper()}!\nPREPARE-SE PARA A MINI-ONDA DA ARMA EVOLUÍDA", WeaponEvolutionCatalog.DiamondBright, 3.2f, WeaponPrestigeTier.Diamond);
        else if (Step == TutorialStep.HazardUnstableSlot)
            PrepareUnstableSlotDemo(player);
        else if (Step == TutorialStep.HazardRouletteZone)
            PrepareRouletteZoneDemo(player);
        else if (Step == TutorialStep.HazardVipSpotlight)
            PrepareVipSpotlightDemo();
        else if (Step == TutorialStep.ExitDoor)
            OpenTutorialExit();

        float delay = IntroDelayForStep(Step);
        if (delay > 0f)
        {
            waitingIntro = true;
            introTimer = delay;
        }

        RefreshTrackerUi();
    }

    /// <summary>Disparado ao final da janela fluida de leitura (1,8s): spawna os inimigos calibrados pelo DPS real.</summary>
    void StartStepCombatAfterIntro(PlayerController player)
    {
        switch (Step)
        {
            case TutorialStep.DefeatFichona:
                SpawnTrainingFichona(player);
                break;
            case TutorialStep.Streak:
                SpawnStreakFichas(player);
                break;
            case TutorialStep.GoldenAndChips:
                SpawnTrainingGolden(player);
                break;
            case TutorialStep.DefeatWithNewWeapon:
                SpawnEvolvedTestWave(player);
                break;
            case TutorialStep.HazardUnstableSlot:
                SpawnUnstableSlotEnemies();
                break;
            case TutorialStep.HazardRouletteZone:
                SpawnRouletteZoneTarget(demoRouletteZone != null && IsInstanceValid(demoRouletteZone) ? demoRouletteZone.GlobalPosition : new Vector2(220f, 40f), player);
                break;
            case TutorialStep.HazardVipSpotlight:
                SpawnSpotlightFicha(demoVipSpotlight != null && IsInstanceValid(demoVipSpotlight) ? demoVipSpotlight.GlobalPosition : new Vector2(0f, -140f), player);
                break;
        }
    }

    void PrepareRerollAndRecycleStep(PlayerController player, WeaponSystem ws, GameManager gm)
    {
        BindSlotMachineEvents();
        didReroll = false;
        didRecycle = ws != null && !CanRecycleAnyWeapon(ws);

        if (ws != null && ws.Weapons.Count > 0 && ws.Weapons[0].Level < 4)
        {
            ws.Weapons[0].AddLevels(4 - ws.Weapons[0].Level);
            ws.CheckAutoEvolutions(notifyFeedback: true);
            ws.EmitSignal(WeaponSystem.SignalName.WeaponsChanged);
            if (player != null && IsInstanceValid(player))
                GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                    $"TREINO: {ws.Weapons[0].DisplayName.ToUpper()} → NV 4!", CasinoUiTheme.Cyan, 18);
        }

        int minChips = LoungeRules.WeaponSlotCost + SlotMachineUI.RerollCost;
        if (gm != null && gm.Chips < minChips && DropManager.CountPendingChips() == 0)
            gm.AddChips(minChips - gm.Chips);

        HUD.Instance?.ShowBanner("CAÇA-NÍQUEL AVANÇADO!\nTESTE REROLL (+1 FICHA) E RECICLAR (+1 NV)", CasinoUiTheme.Gold, 3.2f);
    }

    void PrepareEvolutionRouletteStep(PlayerController player, WeaponSystem ws, GameManager gm)
    {
        rouletteWrongPickNotified = false;
        if (HasAnyEvolvedWeapon(ws)) return;

        // Eleva TODAS as armas equipadas ainda não evoluídas para Nv 5+ para que qualquer carta ◆ EVOLUI
        // escolhida pelo jogador na Mesa de Roleta evolua instantaneamente, sem confusão.
        int upgradedCount = 0;
        string lastUpgradedName = null;
        if (ws != null && IsInstanceValid(ws))
        {
            for (int i = 0; i < ws.Weapons.Count; i++)
            {
                var w = ws.Weapons[i];
                if (w == null || w.IsEvolved || w.Level >= WeaponEvolutionCatalog.MinEvolutionLevel) continue;
                w.AddLevels(WeaponEvolutionCatalog.MinEvolutionLevel - w.Level);
                upgradedCount++;
                lastUpgradedName = w.DisplayName;
            }
            if (upgradedCount > 0)
            {
                ws.CheckAutoEvolutions(notifyFeedback: true);
                ws.EmitSignal(WeaponSystem.SignalName.WeaponsChanged);
                if (player != null && IsInstanceValid(player))
                {
                    string bannerTxt = upgradedCount > 1
                        ? $"TREINO: ARMAS → NV {WeaponEvolutionCatalog.MinEvolutionLevel}!"
                        : $"TREINO: {lastUpgradedName.ToUpper()} → NV {WeaponEvolutionCatalog.MinEvolutionLevel}!";
                    GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                        bannerTxt, WeaponEvolutionCatalog.DiamondBright, 19);
                }
            }
        }

        if (HasUsedStation(LoungeStationType.Roulette))
            ResetRouletteForTutorial();

        int cost = LoungeRules.GetCost(LoungeStationType.Roulette, 4);
        if (gm != null && gm.Chips < cost && DropManager.CountPendingChips() == 0)
            gm.AddChips(cost - gm.Chips);

        HUD.Instance?.ShowBanner("HORA DA EVOLUÇÃO!\nNA ROLETA, ESCOLHA A CARTA ◆ EVOLUI!", WeaponEvolutionCatalog.DiamondBright, 3.4f, WeaponPrestigeTier.Diamond);
    }

    void TickMove(PlayerController player)
    {
        if (!hasLastPlayerPos)
        {
            lastPlayerPos = player.GlobalPosition;
            hasLastPlayerPos = true;
            return;
        }
        float moved = player.GlobalPosition.DistanceTo(lastPlayerPos);
        lastPlayerPos = player.GlobalPosition;
        if (moved > 0.5f && moved < 200f)
        {
            movedDistance += moved;
            UpdateProgressBar(movedDistance / RequiredMoveDistance);
            if (movedDistance >= RequiredMoveDistance)
                CompleteCurrentStep();
        }
    }

    /// <summary>Cria cópia em memória de EnemyData sem drop aleatório de fichas (sem mutar o .tres em disco).</summary>
    static EnemyData CreateTrainingEnemy(EnemyData source)
    {
        var clone = source.CloneWithSharedFrames();
        clone.GuaranteedChip = false;
        clone.ChipDrops = 0;
        clone.ChipDropChance = 0f;
        return clone;
    }

    IReadOnlyList<WeaponInstance> CurrentPlayerWeapons() =>
        PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem")?.Weapons;

    void SpawnTrainingFichona(PlayerController player)
    {
        fichonaSpawned = true;
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichonaType == null) return;
        Vector2 pPos = player != null && IsInstanceValid(player) ? player.GlobalPosition : Vector2.Zero;
        Vector2 spawnPos = PickSafeTrainingSpawn(new Vector2(80f, -150f), pPos);
        spawner.Spawn(CreateTrainingEnemy(FichonaType), spawnPos, hpMultiplier: 1.0f, isExtra: false, damageMultiplier: 0.50f);
        GameFeel.PulseRing(spawner, spawnPos, 64f, CasinoUiTheme.Gold, 0.28f);
    }

    void SpawnStreakFichas(PlayerController player)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;
        Vector2 pPos = player != null && IsInstanceValid(player) ? player.GlobalPosition : Vector2.Zero;
        float hpMul = ComputeTrainingHpMultiplier(FichaType, CurrentPlayerWeapons(), targetSecondsToKill: 1.4f, minMultiplier: 1.0f, maxMultiplier: 4.0f);
        for (int i = 0; i < RequiredStreakKills; i++)
        {
            Vector2 spawnPos = PickSafeTrainingSpawn(new Vector2(-140f + 140f * i, -140f), pPos);
            spawner.Spawn(CreateTrainingEnemy(FichaType), spawnPos, hpMultiplier: hpMul, isExtra: false, damageMultiplier: 0.50f);
            GameFeel.PulseRing(spawner, spawnPos, 64f, CasinoUiTheme.Cyan, 0.28f);
        }
    }

    void TickFichonaWave()
    {
        int alive = EnemySpawner.Instance?.Active.Count ?? 0;
        activeTitleLabel.Text = alive > 0
            ? $"▶ Derrote a Fichona e o Troco (restam {alive})"
            : "▶ Derrote a Fichona e o Troco";
        if (fichonaSpawned && alive == 0)
            CompleteCurrentStep();
    }

    void TickReload(PlayerController player)
    {
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        bool reloadingNow = ws != null && ws.Weapons.Count > 0
            && ws.Weapons[Mathf.Clamp(ws.Selected, 0, ws.Weapons.Count - 1)].IsReloading;
        if (reloadingNow || Input.IsActionJustPressed("reload"))
            CompleteCurrentStep();
    }

    void SpawnTrainingGolden(PlayerController player)
    {
        goldenSpawned = true;
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;

        Vector2 pPos = player != null && IsInstanceValid(player) ? player.GlobalPosition : Vector2.Zero;
        Vector2 spawnPos = PickSafeTrainingSpawn(new Vector2(0f, -130f), pPos);
        var golden = EnemyData.CreateGoldenVariant(FichaType);
        golden.ChipDrops = TrainingGoldenChips;
        spawner.Spawn(golden, spawnPos, hpMultiplier: 1.0f, isExtra: false, damageMultiplier: 0.50f);
        GameFeel.PulseRing(spawner, spawnPos, 64f, CasinoUiTheme.GoldBright, 0.28f);
    }

    static bool HasUsedStation(LoungeStationType type)
    {
        for (int i = 0; i < LoungeStation.All.Count; i++)
        {
            var s = LoungeStation.All[i];
            if (s != null && IsInstanceValid(s) && s.StationType == type && s.UsesInRoom > 0)
                return true;
        }
        return false;
    }

    static void ResetRouletteForTutorial()
    {
        for (int i = 0; i < LoungeStation.All.Count; i++)
        {
            var s = LoungeStation.All[i];
            if (s != null && IsInstanceValid(s) && s.StationType == LoungeStationType.Roulette)
                s.ResetTutorialRoomUse();
        }
    }

    static bool CanRecycleAnyWeapon(WeaponSystem ws)
    {
        if (ws == null || !IsInstanceValid(ws)) return false;
        for (int i = 0; i < ws.Weapons.Count; i++)
            if (ws.Weapons[i].Level < WeaponInstance.MaxLevel) return true;
        return false;
    }

    static bool HasAnyEvolvedWeapon(WeaponSystem ws)
    {
        if (ws == null || !IsInstanceValid(ws)) return false;
        for (int i = 0; i < ws.Weapons.Count; i++)
            if (ws.Weapons[i].IsEvolved) return true;
        return false;
    }

    static string GetEvolvedWeaponName(WeaponSystem ws)
    {
        if (ws == null || !IsInstanceValid(ws)) return "sua Arma Evoluída";
        for (int i = 0; i < ws.Weapons.Count; i++)
            if (ws.Weapons[i].IsEvolved) return ws.Weapons[i].DisplayName;
        return "sua Arma Evoluída";
    }

    static bool HasAnyEligibleEvolutionPassive(WeaponSystem ws)
    {
        if (ws == null || !IsInstanceValid(ws)) return false;
        for (int i = 0; i < ws.Weapons.Count; i++)
        {
            var w = ws.Weapons[i];
            if (w == null || w.Data == null || w.IsEvolved) continue;
            if (WeaponEvolutionCatalog.TryGetRecipe(w.Data, out var spec) && !RunState.Has(spec.RequiredPassive))
                return true;
        }
        return false;
    }

    static void EnsureTrainingChips(PlayerController player, GameManager gm, int minimum)
    {
        if (gm == null || gm.Chips >= minimum || DropManager.CountPendingChips() > 0) return;
        int missing = minimum - gm.Chips;
        gm.AddChips(missing);
        if (player != null && IsInstanceValid(player))
        {
            string label = missing == 1 ? "TREINO: +1 FICHA!" : $"TREINO: +{missing} FICHAS!";
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -42f), label, CasinoUiTheme.Gold, 18);
        }
    }

    void TickUseBar(PlayerController player, GameManager gm)
    {
        if (HasUsedStation(LoungeStationType.Bar) && !LoungeModalUI.IsOpen)
        {
            CompleteCurrentStep();
            return;
        }
        if (!LoungeModalUI.IsOpen && !SlotMachineUI.IsOpen)
            EnsureTrainingChips(player, gm, LoungeRules.BarCost);
    }

    static int CountStoredDrinks()
    {
        int count = 0;
        for (int i = 0; i < DrinkRules.Count; i++)
            if (RunState.HasStoredDrink((DrinkType)i)) count++;
        return count;
    }

    void TickUseDrink()
    {
        int current = CountStoredDrinks();
        if (current == 0 || current < storedDrinksAtStepStart)
            CompleteCurrentStep();
    }

    void TickUseWeaponSlot(PlayerController player, GameManager gm)
    {
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        if (ws != null && ws.Weapons.Count >= 2 && !SlotMachineUI.IsOpen)
        {
            CompleteCurrentStep();
            return;
        }
        if (!SlotMachineUI.IsOpen && !LoungeModalUI.IsOpen && (ws == null || ws.Weapons.Count < 2))
            EnsureTrainingChips(player, gm, LoungeRules.WeaponSlotCost);
    }

    void TickSwitchWeapon(PlayerController player)
    {
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        if (ws != null && ws.Selected != prevSelectedWeapon)
            CompleteCurrentStep();
    }

    void OnSlotRerolled()
    {
        if (Step != TutorialStep.RerollAndRecycle || waitingTransition || didReroll) return;
        didReroll = true;
        RefreshTrackerUi();
    }

    void OnSlotRecycled(WeaponInstance _)
    {
        if (Step != TutorialStep.RerollAndRecycle || waitingTransition || didRecycle) return;
        didRecycle = true;
        RefreshTrackerUi();
    }

    void TickRerollAndRecycle(PlayerController player, GameManager gm)
    {
        BindSlotMachineEvents();
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        if (ws != null && !CanRecycleAnyWeapon(ws)) didRecycle = true;

        int done = (didReroll ? 1 : 0) + (didRecycle ? 1 : 0);
        UpdateProgressBar(done / 2f);

        if (didReroll && didRecycle && !SlotMachineUI.IsOpen)
        {
            CompleteCurrentStep();
            return;
        }

        if (!SlotMachineUI.IsOpen && !LoungeModalUI.IsOpen)
        {
            int needed = !didReroll
                ? LoungeRules.WeaponSlotCost + SlotMachineUI.RerollCost
                : LoungeRules.WeaponSlotCost;
            EnsureTrainingChips(player, gm, needed);
        }
    }

    void TickUseRoulette(PlayerController player, GameManager gm)
    {
        if (LoungeModalUI.IsOpen || SlotMachineUI.IsOpen) return;
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");

        if (HasAnyEvolvedWeapon(ws))
        {
            CompleteCurrentStep();
            return;
        }

        if (!HasAnyEligibleEvolutionPassive(ws))
        {
            CompleteCurrentStep();
            return;
        }

        int cost = LoungeRules.GetCost(LoungeStationType.Roulette, 4);
        if (HasUsedStation(LoungeStationType.Roulette))
        {
            ResetRouletteForTutorial();
            rouletteWrongPickNotified = true;
            EnsureTrainingChips(player, gm, cost);
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                "ESCOLHA A CARTA ◆ EVOLUI NA ROLETA!", WeaponEvolutionCatalog.DiamondBright, 19);
            RefreshTrackerUi();
            return;
        }

        EnsureTrainingChips(player, gm, cost);
    }

    // ---------- Missão 13: Mini-onda calibrada pelo DPS real da Arma Evoluída ----------

    void SpawnEvolvedTestWave(PlayerController player)
    {
        if (evolvedWaveSpawned) return;
        evolvedWaveSpawned = true;
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        var weapons = CurrentPlayerWeapons();
        Vector2 pPos = player != null && IsInstanceValid(player) ? player.GlobalPosition : Vector2.Zero;

        // HP calibrado pelo DPS real da build (~3,0s na Fichona + ~1,8s por Ficha): ritmo gostoso em TODAS as 13 evoluções!
        if (FichonaType != null)
        {
            float fichonaMul = ComputeTrainingHpMultiplier(FichonaType, weapons, targetSecondsToKill: 3.0f, minMultiplier: 1.8f, maxMultiplier: 8f);
            Vector2 pos = PickSafeTrainingSpawn(new Vector2(0f, -210f), pPos);
            spawner.Spawn(CreateTrainingEnemy(FichonaType), pos, hpMultiplier: fichonaMul, isExtra: false, damageMultiplier: 0.45f);
            GameFeel.PulseRing(spawner, pos, 74f, WeaponEvolutionCatalog.DiamondBright, 0.30f);
        }
        if (FichaType != null)
        {
            float fichaMul = ComputeTrainingHpMultiplier(FichaType, weapons, targetSecondsToKill: 1.8f, minMultiplier: 2.0f, maxMultiplier: 12f);
            var tf = CreateTrainingEnemy(FichaType);
            Vector2 leftPos = PickSafeTrainingSpawn(new Vector2(-260f, -60f), pPos);
            Vector2 rightPos = PickSafeTrainingSpawn(new Vector2(260f, -60f), pPos);
            spawner.Spawn(tf, leftPos, hpMultiplier: fichaMul, isExtra: false, damageMultiplier: 0.45f);
            spawner.Spawn(tf, rightPos, hpMultiplier: fichaMul, isExtra: false, damageMultiplier: 0.45f);
            GameFeel.PulseRing(spawner, leftPos, 54f, WeaponEvolutionCatalog.DiamondBright, 0.28f);
            GameFeel.PulseRing(spawner, rightPos, 54f, WeaponEvolutionCatalog.DiamondBright, 0.28f);
        }
    }

    void TickEvolvedTestWave(PlayerController player)
    {
        var ws = player.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        if (ws != null && ws.Selected != lastSelectedWeaponForEvolvedHint)
        {
            lastSelectedWeaponForEvolvedHint = ws.Selected;
            RefreshTrackerUi();
        }
        int alive = EnemySpawner.Instance?.Active.Count ?? 0;
        activeTitleLabel.Text = alive > 0
            ? $"▶ Teste a Arma Evoluída (restam {alive})"
            : "▶ Teste a Arma Evoluída na mini-onda";
        if (evolvedWaveSpawned && alive == 0)
            CompleteCurrentStep();
    }

    // ---------- Etapas 14, 15 e 16: Hazards dos 3 Atos (1 por vez, limpo e legível) ----------

    Node GetHazardsParent()
    {
        var scene = GetTree()?.CurrentScene;
        return scene?.GetNodeOrNull("Hazards") ?? scene ?? this;
    }

    Vector2 ResolveHazardMarkerPos(string markerName, Vector2 fallback)
    {
        var scene = GetTree()?.CurrentScene;
        if (scene?.GetNodeOrNull<Marker2D>($"Hazards/{markerName}") is Marker2D m)
            return m.GlobalPosition;
        return fallback;
    }

    void CleanupCurrentHazardDemo()
    {
        if (demoUnstableSlot != null && IsInstanceValid(demoUnstableSlot))
        {
            if (!demoUnstableSlot.IsExploded)
                Arena.Instance?.UnregisterSolid(new Rect2(demoUnstableSlot.GlobalPosition - UnstableSlot.ShapeSize / 2f, UnstableSlot.ShapeSize));
            demoUnstableSlot.QueueFree();
        }
        demoUnstableSlot = null;

        if (demoRouletteZone != null && IsInstanceValid(demoRouletteZone))
            demoRouletteZone.QueueFree();
        demoRouletteZone = null;

        if (demoVipSpotlight != null && IsInstanceValid(demoVipSpotlight))
            demoVipSpotlight.QueueFree();
        demoVipSpotlight = null;

        if (activeHazardPlaque != null && IsInstanceValid(activeHazardPlaque))
            activeHazardPlaque.QueueFree();
        activeHazardPlaque = null;
        activeHazardPlaqueLabel = null;
    }

    void AttachCompactHazardPlaque(Node parent, string text, Color accent, Vector2 centerPos)
    {
        if (activeHazardPlaque != null && IsInstanceValid(activeHazardPlaque))
            activeHazardPlaque.QueueFree();

        var plaque = new PanelContainer
        {
            ZIndex = 7,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        CasinoUiTheme.StyleCard(plaque, accent, new Color(0.05f, 0.02f, 0.11f, 0.86f), padH: 12, padV: 5, radius: 9);

        var lbl = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        lbl.AddThemeFontSizeOverride("font_size", 13);
        lbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        lbl.AddThemeColorOverride("font_color", accent);
        CasinoUiTheme.ApplyOutline(lbl, 3, shadow: false);
        plaque.AddChild(lbl);
        parent.AddChild(plaque);

        plaque.ResetSize();
        Vector2 sz = plaque.GetCombinedMinimumSize();
        plaque.Position = new Vector2(centerPos.X - sz.X * 0.5f, centerPos.Y);

        activeHazardPlaque = plaque;
        activeHazardPlaqueLabel = lbl;
    }

    void MarkActiveHazardPlaqueCompleted(string doneText)
    {
        if (activeHazardPlaque != null && IsInstanceValid(activeHazardPlaque))
            CasinoUiTheme.StyleCard(activeHazardPlaque, CasinoUiTheme.Emerald, new Color(0.05f, 0.18f, 0.10f, 0.90f), padH: 12, padV: 5, radius: 9);
        if (activeHazardPlaqueLabel != null && IsInstanceValid(activeHazardPlaqueLabel))
        {
            activeHazardPlaqueLabel.Text = doneText;
            activeHazardPlaqueLabel.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        }
    }

    // --- Etapa 14: Ato 1 — Caça-Níquel Instável ---

    void PrepareUnstableSlotDemo(PlayerController player)
    {
        if (hazardStepInitialized) return;
        hazardStepInitialized = true;
        lastAutoAimForHazardLabel = AimSettings.Auto;

        Node parent = GetHazardsParent();
        Vector2 slotPos = ResolveHazardMarkerPos("UnstableSlot_Demo", new Vector2(300f, -50f));
        // Evita nascer em cima do jogador (nunca prende dentro do sólido)
        if (player != null && IsInstanceValid(player) && player.GlobalPosition.DistanceTo(slotPos) < 130f)
            slotPos = new Vector2(-120f, -50f);

        demoUnstableSlot = new UnstableSlot { Name = "DemoUnstableSlot" };
        parent.AddChild(demoUnstableSlot);
        demoUnstableSlot.Setup(slotPos);
        Arena.Instance?.RegisterSolid(new Rect2(slotPos - UnstableSlot.ShapeSize / 2f, UnstableSlot.ShapeSize));
        GameFeel.PulseRing(demoUnstableSlot, slotPos, 90f, new Color(1f, 0.72f, 0.24f), 0.35f);

        AttachCompactHazardPlaque(parent, FormatUnstableSlotPlaque(), new Color(1f, 0.76f, 0.30f), slotPos + new Vector2(0f, -94f));

        HUD.Instance?.ShowBanner("HAZARD DO ATO 1 — CAÇA-NÍQUEL INSTÁVEL!\nATIRE NA MÁQUINA PARA EXPLODIR INIMIGOS PRÓXIMOS", new Color(1f, 0.76f, 0.30f), 3.4f);
    }

    void SpawnUnstableSlotEnemies()
    {
        if (demoUnstableSlot == null || !IsInstanceValid(demoUnstableSlot) || demoUnstableSlot.IsExploded) return;
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;

        // Teto de 105 HP garante que a explosão de 120 dano do Caça-Níquel Instável sempre evapore as 2 Fichas!
        float hpMul = ComputeTrainingHpMultiplier(FichaType, CurrentPlayerWeapons(), targetSecondsToKill: 1.6f, minMultiplier: 1.8f, maxMultiplier: 6f, maxTargetHpCap: 105f);
        Vector2 slotPos = demoUnstableSlot.GlobalPosition;
        var tf = CreateTrainingEnemy(FichaType);
        Vector2[] offsets = { new Vector2(-88f, -34f), new Vector2(88f, 34f) };
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 p = slotPos + offsets[i];
            if (Arena.Instance != null && Arena.Instance.IsSolid(p)) p = slotPos + new Vector2(0f, -86f);
            spawner.Spawn(tf, p, hpMultiplier: hpMul, isExtra: false, damageMultiplier: 0.40f);
            GameFeel.PulseRing(spawner, p, 48f, new Color(1f, 0.76f, 0.30f), 0.26f);
        }
    }

    string FormatUnstableSlotPlaque() => AimSettings.Auto
        ? "ATO 1 · CAÇA-NÍQUEL INSTÁVEL\n[T] Mira Manual → Atire p/ explodir!"
        : "ATO 1 · CAÇA-NÍQUEL INSTÁVEL\nAtire 40 HP → 120 Dano em área!";

    void TickHazardUnstableSlot(PlayerController player)
    {
        if (AimSettings.Auto != lastAutoAimForHazardLabel)
        {
            lastAutoAimForHazardLabel = AimSettings.Auto;
            if (activeHazardPlaqueLabel != null && IsInstanceValid(activeHazardPlaqueLabel))
                activeHazardPlaqueLabel.Text = FormatUnstableSlotPlaque();
            RefreshTrackerUi();
        }

        if (demoUnstableSlot == null || !IsInstanceValid(demoUnstableSlot) || demoUnstableSlot.IsExploded)
        {
            MarkActiveHazardPlaqueCompleted("✓ ATO 1 · EXPLOSÃO DE 120 DANO!");
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                "ATO 1 · EXPLOSÃO DE 120 DANO!", CasinoUiTheme.GoldBright, 20);
            ClearRemainingTrainingEnemies();
            CompleteCurrentStep();
        }
    }

    // --- Etapa 15: Ato 2 — Zona de Roleta ---

    void PrepareRouletteZoneDemo(PlayerController player)
    {
        if (hazardStepInitialized) return;
        hazardStepInitialized = true;
        rouletteZoneEntered = false;
        rouletteZoneKillDone = false;
        rouletteZoneMisses = 0;
        lastRouletteZonePhase = RouletteZone.Phase.Dourada;

        Node parent = GetHazardsParent();
        Vector2 zonePos = ResolveHazardMarkerPos("RouletteZone_Demo", new Vector2(220f, 40f));
        // Garante que o jogador precise andar conscientemente até a Zona (nunca nasce sob seus pés!)
        if (player != null && IsInstanceValid(player) && player.GlobalPosition.DistanceTo(zonePos) < 190f)
            zonePos = new Vector2(-180f, -20f);

        demoRouletteZone = new RouletteZone { Name = "DemoRouletteZone" };
        parent.AddChild(demoRouletteZone);
        demoRouletteZone.Setup(zonePos);
        GameFeel.PulseRing(demoRouletteZone, zonePos, RouletteZone.RadiusUnits * Units.Px, CasinoUiTheme.GoldBright, 0.35f);

        AttachCompactHazardPlaque(parent, "ATO 2 · ZONA DE ROLETA\nEntre Dourada (+20% Dano · +25% Pts)", CasinoUiTheme.GoldBright, zonePos + new Vector2(0f, -172f));

        HUD.Instance?.ShowBanner("HAZARD DO ATO 2 — ZONA DE ROLETA!\nENTRE NA ZONA DOURADA E ABATA A FICHA COM +20% DANO", CasinoUiTheme.GoldBright, 3.4f);
    }

    void SpawnRouletteZoneTarget(Vector2 zonePos, PlayerController player)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;
        Vector2 pPos = player != null && IsInstanceValid(player) ? player.GlobalPosition : Vector2.Zero;
        Vector2 preferred = new Vector2(zonePos.X > 0f ? -220f : 240f, -180f);
        Vector2 mobPos = PickSafeTrainingSpawn(preferred, pPos);
        float hpMul = ComputeTrainingHpMultiplier(FichaType, CurrentPlayerWeapons(), targetSecondsToKill: 2.6f, minMultiplier: 2.8f, maxMultiplier: 14f);
        spawner.Spawn(CreateTrainingEnemy(FichaType), mobPos, hpMultiplier: hpMul, isExtra: false, damageMultiplier: 0.40f);
        GameFeel.PulseRing(spawner, mobPos, 56f, CasinoUiTheme.GoldBright, 0.28f);
    }

    void OnEnemyKilledFromRouletteZone(Enemy _)
    {
        if (Step != TutorialStep.HazardRouletteZone || waitingTransition || rouletteZoneKillDone) return;
        rouletteZoneEntered = true;
        rouletteZoneKillDone = true;
        var player = PlayerController.Instance;
        if (player != null && IsInstanceValid(player))
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                "ZONA DOURADA: +20% DANO · +25% PTS!", CasinoUiTheme.GoldBright, 20);
    }

    void TickHazardRouletteZone(PlayerController player)
    {
        bool changed = false;
        if (demoRouletteZone != null && IsInstanceValid(demoRouletteZone) && demoRouletteZone.CurrentPhase != lastRouletteZonePhase)
        {
            lastRouletteZonePhase = demoRouletteZone.CurrentPhase;
            changed = true;
        }

        if (!rouletteZoneEntered && RouletteZone.PlayerDamageMultiplier(player.GlobalPosition) > 1.01f)
        {
            rouletteZoneEntered = true;
            changed = true;
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                "+20% DANO · +25% PONTOS ATIVO!", CasinoUiTheme.GoldBright, 19);
        }

        if (rouletteZoneKillDone)
        {
            // Mantém a Zona visível durante os 2s de celebração; limpeza definitiva ocorre em BeginStep(next).
            MarkActiveHazardPlaqueCompleted("✓ ATO 2 · ZONA DE ROLETA CONCLUÍDA!");
            ClearRemainingTrainingEnemies();
            CompleteCurrentStep();
            return;
        }

        int alive = EnemySpawner.Instance?.Active.Count ?? 0;
        if (alive == 0)
        {
            if (rouletteZoneEntered && rouletteZoneMisses >= 2)
            {
                MarkActiveHazardPlaqueCompleted("✓ ATO 2 · ZONA DE ROLETA CONCLUÍDA!");
                CompleteCurrentStep();
                return;
            }
            rouletteZoneMisses++;
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                "ENTRE NA ZONA DOURADA E ABATA A FICHA!", CasinoUiTheme.GoldBright, 18);
            Vector2 zonePos = demoRouletteZone != null && IsInstanceValid(demoRouletteZone) ? demoRouletteZone.GlobalPosition : new Vector2(220f, 40f);
            SpawnRouletteZoneTarget(zonePos, player);
        }

        UpdateProgressBar(rouletteZoneEntered ? 0.5f : 0f);
        if (changed) RefreshTrackerUi();
    }

    // --- Etapa 16: Ato 3 — Holofote VIP ---

    void PrepareVipSpotlightDemo()
    {
        if (hazardStepInitialized) return;
        hazardStepInitialized = true;
        spotlightKills = 0;
        spotlightMisses = 0;
        lastSpotlightKillWasLit = false;

        Node parent = GetHazardsParent();
        Vector2 spotlightPos = ResolveHazardMarkerPos("VipSpotlight_Demo", new Vector2(0f, -140f));

        demoVipSpotlight = new VipSpotlight { Name = "DemoVipSpotlight" };
        parent.AddChild(demoVipSpotlight);
        demoVipSpotlight.Setup(spotlightPos);
        GameFeel.PulseRing(demoVipSpotlight, spotlightPos, VipSpotlight.RadiusUnits * Units.Px, CasinoUiTheme.Cyan, 0.35f);

        AttachCompactHazardPlaque(parent, "ATO 3 · HOLOFOTE VIP\n+50% Pontos · Inimigos +15% Vel.", CasinoUiTheme.Cyan, spotlightPos + new Vector2(0f, -196f));

        HUD.Instance?.ShowBanner("HAZARD DO ATO 3 — HOLOFOTE VIP!\nABATA 2 FICHAS SOB A LUZ (+50% PONTOS)", CasinoUiTheme.Cyan, 3.4f);
    }

    void SpawnSpotlightFicha(Vector2 centerPos, PlayerController player)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || FichaType == null) return;
        // Nasce dentro do raio do Holofote VIP (150px), deslocada para o lado oposto ao jogador para evitar queima-roupa!
        Vector2 spawnPos = centerPos;
        if (player != null && IsInstanceValid(player))
        {
            Vector2 away = centerPos - player.GlobalPosition;
            if (away.LengthSquared() > 1f)
            {
                Vector2 shifted = centerPos + away.Normalized() * 75f;
                if (Arena.Instance == null || !Arena.Instance.IsSolid(shifted)) spawnPos = shifted;
            }
        }
        float hpMul = ComputeTrainingHpMultiplier(FichaType, CurrentPlayerWeapons(), targetSecondsToKill: 2.3f, minMultiplier: 2.8f, maxMultiplier: 14f);
        spawner.Spawn(CreateTrainingEnemy(FichaType), spawnPos, hpMultiplier: hpMul, isExtra: false, damageMultiplier: 0.40f);
        GameFeel.PulseRing(spawner, spawnPos, 54f, CasinoUiTheme.Cyan, 0.28f);
    }

    void OnEnemyKilledUnderSpotlight(Enemy _)
    {
        if (Step != TutorialStep.HazardVipSpotlight || waitingTransition) return;
        spotlightKills++;
        lastSpotlightKillWasLit = true;
        var player = PlayerController.Instance;
        if (player != null && IsInstanceValid(player))
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                $"HOLOFOTE VIP: +50% PONTOS! ({Mathf.Min(spotlightKills, RequiredSpotlightKills)}/{RequiredSpotlightKills})", CasinoUiTheme.Cyan, 19);
        RefreshTrackerUi();
    }

    void TickHazardVipSpotlight(PlayerController player)
    {
        UpdateProgressBar((float)spotlightKills / RequiredSpotlightKills);
        if (spotlightKills >= RequiredSpotlightKills)
        {
            // Mantém o Holofote visível durante os 2s de celebração; limpeza definitiva ocorre em BeginStep(ExitDoor).
            MarkActiveHazardPlaqueCompleted("✓ ATO 3 · HOLOFOTE VIP CONCLUÍDO!");
            ClearRemainingTrainingEnemies();
            CompleteCurrentStep();
            return;
        }

        int alive = EnemySpawner.Instance?.Active.Count ?? 0;
        if (alive == 0)
        {
            Vector2 pos = demoVipSpotlight != null && IsInstanceValid(demoVipSpotlight) ? demoVipSpotlight.GlobalPosition : new Vector2(0f, -140f);
            if (lastSpotlightKillWasLit)
            {
                lastSpotlightKillWasLit = false;
                SpawnSpotlightFicha(pos, player);
                return;
            }
            if (spotlightMisses >= 2)
            {
                MarkActiveHazardPlaqueCompleted("✓ ATO 3 · HOLOFOTE VIP CONCLUÍDO!");
                CompleteCurrentStep();
                return;
            }
            spotlightMisses++;
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f),
                "ABATA A FICHA DENTRO DA LUZ DO HOLOFOTE!", CasinoUiTheme.Cyan, 18);
            SpawnSpotlightFicha(pos, player);
        }
    }

    static void ClearRemainingTrainingEnemies()
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || spawner.Active.Count == 0) return;
        var snapshot = new List<Enemy>(spawner.Active);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var e = snapshot[i];
            if (e != null && IsInstanceValid(e) && !e.IsDead)
                e.Kill();
        }
    }

    void OpenTutorialExit()
    {
        CleanupCurrentHazardDemo();
        exitOpened = true;
        var exit = !string.IsNullOrEmpty(ExitPath) ? GetNodeOrNull<ExitDoor>(ExitPath) : ExitDoor.Instance;
        exit?.Open();
        AudioManager.Instance?.PlayStageClear();
        HUD.Instance?.ShowBanner("TUTORIAL CONCLUÍDO!\nATRAVESSE A PORTA SUPERIOR PARA COMEÇAR", CasinoUiTheme.Emerald, 5.0f);
    }

    void OnEnemyRemoved()
    {
        if (waitingTransition) return;

        if (Step == TutorialStep.GoldenAndChips && goldenSpawned && (EnemySpawner.Instance?.Active.Count ?? 0) == 0)
        {
            goldenDead = true;
            Drop.StartCollectAllChips();
        }
        else if (Step == TutorialStep.Streak && !waitingIntro)
        {
            streakKills++;
            activeTitleLabel.Text = $"▶ Derrote {streakKills}/{RequiredStreakKills} inimigos seguidos";
            UpdateProgressBar((float)streakKills / RequiredStreakKills);
            if (streakKills >= RequiredStreakKills)
                CompleteCurrentStep();
        }
    }

    void CompleteCurrentStep()
    {
        if (waitingTransition) return;
        AudioManager.Instance?.PlayPickup();
        var player = PlayerController.Instance;
        if (player != null && IsInstanceValid(player))
            GameFeel.FloatingText(player, player.GlobalPosition + new Vector2(0f, -44f), "MISSÃO CONCLUÍDA ✓", CasinoUiTheme.Emerald, 20);

        if (Step == TutorialStep.ExitDoor) return;

        waitingTransition = true;
        transitionTimer = StepTransitionDelay;
        CasinoUiTheme.StyleCard(activeCard, CasinoUiTheme.Emerald, new Color(0.08f, 0.22f, 0.14f, 0.96f), padH: 12, padV: 9, radius: 10);
        activeTitleLabel.Text = $"✓ {StepTitles[(int)Step]}";
        activeTitleLabel.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        activeHintLabel.Text = "Mandou bem! Preparando a próxima missão...";
        progressBg.Visible = true;
        progressFill.Color = CasinoUiTheme.Emerald;
        UpdateProgressBar(0f);
        FitTrackerLayout(force: true);
    }

    void UpdateProgressBar(float frac)
    {
        if (progressBg == null || progressFill == null) return;
        float w = progressBg.Size.X > 1f ? progressBg.Size.X : 374f;
        progressFill.OffsetRight = w * Mathf.Clamp(frac, 0f, 1f);
    }

    void RefreshTrackerUi()
    {
        if (activeCard == null) return;
        int cur = (int)Step;
        headerCounterLabel.Text = $"MISSÃO {cur + 1}/{StepTitles.Length} · FASE 0";

        bool evoStep = Step == TutorialStep.UseRoulette || Step == TutorialStep.DefeatWithNewWeapon;
        CasinoUiTheme.StyleCard(activeCard,
            evoStep ? WeaponEvolutionCatalog.DiamondColor : CasinoUiTheme.Cyan,
            new Color(0.14f, 0.08f, 0.28f, 0.96f), padH: 12, padV: 9, radius: 10);
        activeTitleLabel.AddThemeColorOverride("font_color", evoStep ? WeaponEvolutionCatalog.DiamondBright : CasinoUiTheme.GoldBright);

        int rerollDone = (didReroll ? 1 : 0) + (didRecycle ? 1 : 0);
        int aliveNow = EnemySpawner.Instance?.Active.Count ?? 0;
        activeTitleLabel.Text = Step switch
        {
            TutorialStep.RerollAndRecycle => $"▶ Reroll & Reciclar no Caça-níquel ({rerollDone}/2)",
            TutorialStep.DefeatWithNewWeapon => aliveNow > 0 ? $"▶ Teste a Arma Evoluída (restam {aliveNow})" : "▶ Teste a Arma Evoluída na mini-onda",
            TutorialStep.HazardVipSpotlight => $"▶ Ato 3: Holofote VIP ({Mathf.Min(spotlightKills, RequiredSpotlightKills)}/{RequiredSpotlightKills})",
            _ => $"▶ {StepTitles[cur]}",
        };

        var ws = PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        activeHintLabel.Text = Step switch
        {
            TutorialStep.Move => "Use WASD ou Setas. Móveis e pilares com sombra bloqueiam movimento e tiros (Colisão Única); dados sem sombra no chão são atravessáveis!",
            TutorialStep.Dash => "Aperte [Espaço]: o Dash atravessa inimigos sem travar!",
            TutorialStep.DefeatFichona => "Sua arma atira sozinha na Mira Automática. Observe a barra de vida e o Troco!",
            TutorialStep.Streak => "Abates seguidos sem levar dano direto à vida geram Streak: 15 = ×1,25, 30 = ×1,50, 50 = ×2,00 (JACKPOT) nos pontos!",
            TutorialStep.Reload => "Aperte [R] para recarregar sua arma antes do pente zerar.",
            TutorialStep.ToggleAim => "Aperte [T] para alternar entre Mira Automática e Mira do Mouse (clique atira).",
            TutorialStep.GoldenAndChips => $"Elites Dourados brilham em ouro e soltam Fichas ({TrainingGoldenChips} aqui) usadas nas estações!",
            TutorialStep.UseBar => "Vá ao Balcão do Bar [E] e guarde uma bebida (aparece acima do Dash)!",
            TutorialStep.UseDrink => "Pressione [Z] (Cura), [X] (Dano) ou [C] (Velocidade) para consumir a bebida guardada!",
            TutorialStep.UseWeaponSlot => "Vá ao Caça-níquel de Armas (à esquerda, 2 Fichas) [E] e pegue sua 2ª arma. Ele também tem Reroll e Reciclar!",
            TutorialStep.SwitchWeapon => "Aperte [2] (ou use o Scroll do mouse) para equipar sua nova arma.",
            TutorialStep.RerollAndRecycle => BuildRerollRecycleHint(),
            TutorialStep.UseRoulette => rouletteWrongPickNotified
                ? "Quase! Abra a Mesa de Roleta [E] de novo e clique na carta azul com o selo ◆ EVOLUI: [Arma] para evoluir!"
                : "No Nv 5+ com a passiva certa, a arma evolui! Abra a Roleta [E] e escolha a carta ◆ EVOLUI (no Caça-níquel, busque ◆ SINERGIA ATIVA).",
            TutorialStep.DefeatWithNewWeapon => BuildEvolvedCombatHint(ws),
            TutorialStep.HazardUnstableSlot => AimSettings.Auto
                ? "Ato 1: Caça-Níqueis Instáveis são sólidos e explodem após 40 de dano (120 dano em área)! Aperte [T] (Mira Manual) e atire na máquina!"
                : "Ato 1: Atire no Caça-Níquel Instável até explodir (40 HP → 120 dano nos inimigos ao redor e libera passagem)!",
            TutorialStep.HazardRouletteZone => BuildRouletteZoneHint(),
            TutorialStep.HazardVipSpotlight => "Ato 3: Inimigos sob o Holofote VIP ficam +15% mais rápidos, mas abates sob a luz rendem +50% pontos! Abata 2 Fichas dentro da luz.",
            _ => "Tudo pronto! Atravesse a porta superior para entrar no Cassino.",
        };

        bool showBar = waitingIntro
            || Step == TutorialStep.Move
            || Step == TutorialStep.Streak
            || Step == TutorialStep.RerollAndRecycle
            || Step == TutorialStep.HazardRouletteZone
            || Step == TutorialStep.HazardVipSpotlight;
        progressBg.Visible = showBar;
        progressFill.Color = waitingIntro
            ? CasinoUiTheme.GoldBright
            : (evoStep ? WeaponEvolutionCatalog.DiamondBright : CasinoUiTheme.Cyan);
        if (!showBar) UpdateProgressBar(0f);

        foreach (Node child in miniListCol.GetChildren())
        {
            miniListCol.RemoveChild(child);
            child.QueueFree();
        }

        if (Step == TutorialStep.RerollAndRecycle)
        {
            miniListCol.AddChild(MakeMiniLine(
                didReroll ? "✓ REROLL (+1 Ficha) usado" : "○ Clique em REROLL (1 FICHA) no giro",
                didReroll ? CasinoUiTheme.Emerald : CasinoUiTheme.TextSecondary));
            miniListCol.AddChild(MakeMiniLine(
                didRecycle ? "✓ RECICLAR (+1 Nível) usado" : "○ Clique em RECICLAR (+1 NV) para upar arma",
                didRecycle ? CasinoUiTheme.Emerald : CasinoUiTheme.TextSecondary));
        }
        else if (Step == TutorialStep.HazardRouletteZone)
        {
            miniListCol.AddChild(MakeMiniLine(
                rouletteZoneEntered ? "✓ Entrou na Zona de Roleta Dourada" : "○ Pise dentro da Zona de Roleta Dourada",
                rouletteZoneEntered ? CasinoUiTheme.Emerald : CasinoUiTheme.TextSecondary));
            miniListCol.AddChild(MakeMiniLine(
                rouletteZoneKillDone ? "✓ Abateu inimigo de dentro da Zona" : "○ Abata a Ficha estando na Zona Dourada",
                rouletteZoneKillDone ? CasinoUiTheme.Emerald : CasinoUiTheme.TextSecondary));
        }
        else
        {
            if (cur > 0)
                miniListCol.AddChild(MakeMiniLine($"✓ {StepTitles[cur - 1]}", CasinoUiTheme.Emerald));
            if (cur + 1 < StepTitles.Length)
                miniListCol.AddChild(MakeMiniLine($"○ Próxima: {StepTitles[cur + 1]}", CasinoUiTheme.TextMuted));
        }

        FitTrackerLayout(force: true);
    }

    string BuildRerollRecycleHint()
    {
        if (!didReroll && !didRecycle)
            return "Gire o Caça-níquel [E], teste REROLL (1 FICHA) para sortear de novo e conclua usando RECICLAR (+1 NV) para evoluir uma arma para Nv 5!";
        if (!didRecycle)
            return "Reroll feito! Agora gire o Caça-níquel [E] e use RECICLAR (+1 NV) para subir o nível da sua arma equipada.";
        return "Reciclar feito! Agora gire o Caça-níquel [E] e clique em REROLL (1 FICHA) antes de concluir.";
    }

    static string BuildEvolvedCombatHint(WeaponSystem ws)
    {
        string evoName = GetEvolvedWeaponName(ws);
        bool holdingEvolved = ws != null && ws.Weapons.Count > 0 && ws.Weapons[Mathf.Clamp(ws.Selected, 0, ws.Weapons.Count - 1)].IsEvolved;
        return holdingEvolved
            ? $"Sua arma evoluiu para {evoName}! Sinta o novo poder derrotando a Fichona e as Fichas."
            : $"Sua arma evoluiu para {evoName}! Aperte [1 / 2] para empunhá-la e derrote a mini-onda.";
    }

    string BuildRouletteZoneHint()
    {
        if (demoRouletteZone != null && IsInstanceValid(demoRouletteZone) && demoRouletteZone.CurrentPhase == RouletteZone.Phase.Inativa)
            return "A Zona de Roleta alterna a cada 12s (pisca 2s antes): aguarde ela voltar a ficar Dourada (+20% Dano / +25% Pts)!";
        return "Ato 2: A Zona de Roleta alterna entre Dourada (+20% Dano e +25% Pts) e Inativa a cada 12s. Entre nela e abata a Ficha!";
    }

    static Label MakeMiniLine(string text, Color color)
    {
        var l = new Label
        {
            Text = text,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        l.AddThemeFontSizeOverride("font_size", 12);
        l.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }
}
