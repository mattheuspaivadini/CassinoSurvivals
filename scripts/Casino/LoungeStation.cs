using System.Collections.Generic;
using Godot;

/// <summary>
/// Estação interativa da Sala de Descanso (Blockout 3): Bar (1 ficha), Melhorias (1 ficha),
/// Armas (2 fichas) e Roleta (4–5 fichas, máx. 1/sala e 3–4/run).
/// </summary>
public partial class LoungeStation : Node2D
{
    public static readonly List<LoungeStation> All = new List<LoungeStation>(8);
    public static int RouletteUsesInRun { get; set; }
    /// <summary>Usos da Roleta na Sala de Descanso atual; restaurado ao continuar um checkpoint de Sala.</summary>
    public static int RouletteUsesInCurrentLounge { get; set; }

    [Export] public LoungeStationType StationType { get; set; } = LoungeStationType.WeaponSlot;
    [Export] public int Cost { get; set; } = 1;
    [Export] public int MaxUsesPerRoom { get; set; } = 0;
    [Export] public int MaxUsesPerRun { get; set; } = 0;
    [Export] public int CurrentStage { get; set; } = 1;
    [Export] public bool RemoveAfterStage14 { get; set; } = false;
    [Export] public float InteractRadius { get; set; } = 2.4f;
    [Export] public Label Prompt { get; set; }
    [Export] public Label TitleLabel { get; set; }
    [Export] public Node2D VisualObstacle { get; set; }

    public int UsesInRoom { get; private set; }
    public bool IsRemoved { get; private set; }

    int promptState = int.MinValue;

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.CampaignActive)
            CurrentStage = gm.CurrentStage;

        Cost = LoungeRules.GetCost(StationType, Cost);
        MaxUsesPerRoom = LoungeRules.GetMaxUsesPerRoom(StationType);
        MaxUsesPerRun = StationType == LoungeStationType.Roulette
            ? Mathf.Clamp(MaxUsesPerRun > 0 ? MaxUsesPerRun : LoungeRules.RouletteDefaultRunLimit, LoungeRules.RouletteMinRunLimit, LoungeRules.RouletteMaxRunLimit)
            : 0;
        RemoveAfterStage14 = LoungeRules.IsRemovedAfterStage14(StationType);
        if (StationType == LoungeStationType.Roulette)
            UsesInRoom = System.Math.Max(0, RouletteUsesInCurrentLounge);

        if (!LoungeRules.IsAvailableInStage(StationType, CurrentStage))
        {
            IsRemoved = true;
            Visible = false;
            if (VisualObstacle != null)
            {
                VisualObstacle.Visible = false;
                RemoveSolidAndDisable(VisualObstacle);
            }
            SpawnVanishedDebris();
            return;
        }

        RefreshTitleLabel();
    }

    static void RemoveSolidAndDisable(Node node)
    {
        if (node.IsInGroup("solid")) node.RemoveFromGroup("solid");
        foreach (Node child in node.GetChildren())
        {
            if (child is CollisionShape2D cs)
                cs.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            RemoveSolidAndDisable(child);
        }
    }

    void SpawnVanishedDebris()
    {
        var parent = GetParent();
        if (parent == null) return;
        var spot = new Node2D { Position = Position };
        spot.AddChild(new ColorRect
        {
            Color = new Color(0.08f, 0.04f, 0.10f, 0.85f),
            Position = new Vector2(-46f, -24f),
            Size = new Vector2(92f, 48f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        var wire1 = new ColorRect { Color = new Color(1f, 0.25f, 0.35f, 0.9f), Position = new Vector2(-24f, -4f), Size = new Vector2(26f, 4f), MouseFilter = Control.MouseFilterEnum.Ignore };
        var wire2 = new ColorRect { Color = new Color(0.25f, 0.85f, 1f, 0.9f), Position = new Vector2(4f, 4f), Size = new Vector2(24f, 4f), MouseFilter = Control.MouseFilterEnum.Ignore };
        spot.AddChild(wire1);
        spot.AddChild(wire2);
        var lbl = new Label
        {
            Text = "FIOS SOLTOS...",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-80f, -52f),
            Size = new Vector2(160f, 24f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        lbl.AddThemeFontSizeOverride("font_size", 16);
        lbl.AddThemeColorOverride("font_color", new Color(1f, 0.45f, 0.35f));
        spot.AddChild(lbl);
        // Chamado no _Ready: o pai ainda está montando os filhos, então o AddChild direto falha
        // e os "fios soltos" não apareciam. Adia para o fim do frame.
        parent.CallDeferred(Node.MethodName.AddChild, spot);
    }

    public override void _Process(double delta)
    {
        if (IsRemoved) { SetPrompt(-1, string.Empty); return; }

        var player = PlayerController.Instance;
        var gm = GameManager.Instance;
        if (player == null || gm == null || gm.State != GameState.Playing)
        {
            SetPrompt(-1, string.Empty);
            return;
        }

        float r = InteractRadius * Units.Px;
        bool inRange = (player.GlobalPosition - GlobalPosition).LengthSquared() <= r * r;
        if (!inRange)
        {
            SetPrompt(-1, string.Empty);
            return;
        }

        int state = GetAvailabilityState(gm, out string msg);
        SetPrompt(state, msg);

        if (state == 1 && Input.IsActionJustPressed("interact"))
            Activate(gm);
    }

    static bool SandboxIgnoresLimits => GameManager.Instance?.EnemySandboxActive == true;

    public bool CanInteract(int currentChips)
    {
        if (IsRemoved || NoPassivesLeft || BarInventoryFull) return false;
        if (StationType == LoungeStationType.Bar && RunState.HasPatricinhaFreeBar()) return true;
        if (SandboxIgnoresLimits) return currentChips >= Cost;
        int usesInRun = StationType == LoungeStationType.Roulette ? RouletteUsesInRun : 0;
        int runLimit = MaxUsesPerRun > 0 ? MaxUsesPerRun : LoungeRules.RouletteDefaultRunLimit;
        return LoungeRules.CanUse(StationType, currentChips, UsesInRoom, usesInRun, CurrentStage, Cost, runLimit);
    }

    public void RecordUse()
    {
        UsesInRoom++;
        if (StationType == LoungeStationType.Roulette)
        {
            RouletteUsesInRun++;
            RouletteUsesInCurrentLounge = UsesInRoom;
        }
        promptState = int.MinValue;
    }

    /// <summary>
    /// Exclusivo da Fase 0 (Tutorial, #116): destrava o uso da estação na sala de treino para impedir softlock
    /// caso o jogador tenha girado a Roleta antes da hora ou escolhido uma carta sem evolução. No-op fora do Tutorial.
    /// </summary>
    public bool ResetTutorialRoomUse()
    {
        if (GameManager.Instance?.TutorialActive != true) return false;
        if (StationType == LoungeStationType.Roulette && UsesInRoom > 0)
        {
            RouletteUsesInRun = System.Math.Max(0, RouletteUsesInRun - UsesInRoom);
            RouletteUsesInCurrentLounge = 0;
        }
        UsesInRoom = 0;
        promptState = int.MinValue;
        return true;
    }

    /// <summary>Roleta sem passivas restantes no catálogo fica indisponível.</summary>
    bool NoPassivesLeft => StationType == LoungeStationType.Roulette && PassiveCatalog.Remaining(RunState.Passives) <= 0;

    /// <summary>Bar com as 3 bebidas já guardadas no inventário fica indisponível até o jogador consumir alguma.</summary>
    bool BarInventoryFull => StationType == LoungeStationType.Bar && RunState.AllDrinksStored;

    /// <summary>Cobra as fichas e conta o uso. Chamado pelo modal no momento do giro/compra.</summary>
    public bool TryPay()
    {
        var gm = GameManager.Instance;
        if (gm == null || !CanInteract(gm.Chips)) return false;
        for (int i = 0; i < Cost; i++) gm.TrySpendChip();
        RecordUse();
        gm.SaveLoungeCheckpoint(); // gasto confirmado: fechar o jogo não devolve a ficha nem permite re-rolar
        return true;
    }

    /// <summary>Consome a 1ª compra grátis do Balcão do Bar da Patricinha (Nv 3+) e salva checkpoint sem cobrar ficha.</summary>
    public bool TryPayFree()
    {
        if (StationType != LoungeStationType.Bar || IsRemoved || NoPassivesLeft || BarInventoryFull) return false;
        var gm = GameManager.Instance;
        if (gm == null || !RunState.TryConsumePatricinhaFreeBar()) return false;
        RecordUse();
        gm.SaveLoungeCheckpoint();
        return true;
    }

    int GetAvailabilityState(GameManager gm, out string text)
    {
        if (NoPassivesLeft)
        {
            text = "SEM PASSIVAS RESTANTES";
            return 2;
        }
        if (BarInventoryFull)
        {
            text = "BEBIDAS CHEIAS (Z/X/C)";
            return 2;
        }
        int usesInRun = StationType == LoungeStationType.Roulette ? RouletteUsesInRun : 0;
        if (!SandboxIgnoresLimits && MaxUsesPerRun > 0 && usesInRun >= MaxUsesPerRun)
        {
            text = $"LIMITE DA RUN ({usesInRun}/{MaxUsesPerRun})";
            return 2;
        }
        if (!SandboxIgnoresLimits && MaxUsesPerRoom > 0 && UsesInRoom >= MaxUsesPerRoom)
        {
            text = $"USADA NESTA SALA ({UsesInRoom}/{MaxUsesPerRoom})";
            return 3;
        }
        if (StationType == LoungeStationType.Bar && RunState.HasPatricinhaFreeBar())
        {
            text = "[E] USAR (GRÁTIS)";
            return 1;
        }
        if (gm.Chips < Cost)
        {
            string plural = Cost == 1 ? "FICHA" : "FICHAS";
            text = $"PRECISA DE {Cost} {plural}";
            return 0;
        }

        string fichaLabel = Cost == 1 ? "1 FICHA" : $"{Cost} FICHAS";
        text = $"[E] USAR ({fichaLabel})";
        return 1;
    }

    /// <summary>Abre o modal da estação; as fichas só saem quando o jogador gira/compra lá dentro.</summary>
    void Activate(GameManager gm)
    {
        if (!CanInteract(gm.Chips)) return;
        if (StationType == LoungeStationType.WeaponSlot) SlotMachineUI.Instance?.Open(this);
        else LoungeModalUI.Open(this);
    }

    void RefreshTitleLabel()
    {
        if (TitleLabel == null) return;
        string costText = StationType == LoungeStationType.Roulette
            ? $"{Cost} Fichas · máx 1/sala"
            : Cost == 1 ? "1 Ficha" : $"{Cost} Fichas";
        TitleLabel.Text = $"{LoungeRules.GetDisplayName(StationType)}\n({costText})";
        TitleLabel.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        CasinoUiTheme.ApplyOutline(TitleLabel, 5);
        if (Prompt != null)
        {
            Prompt.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            CasinoUiTheme.ApplyOutline(Prompt, 5);
        }
    }

    void SetPrompt(int state, string text)
    {
        if (Prompt == null) return;
        if (state == promptState && Prompt.Text == text) return;
        promptState = state;
        Prompt.Visible = state >= 0;
        if (state >= 0)
        {
            Prompt.Text = text;
            Prompt.AddThemeColorOverride("font_color", state == 1 ? CasinoUiTheme.GoldBright : CasinoUiTheme.Crimson);
        }
    }
}
