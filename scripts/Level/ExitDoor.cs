using Godot;

/// <summary>
/// Porta superior da sala: bloqueia a passagem até a horda ser limpa (ou começa aberta na Sala de
/// Descanso). Aberta, o gatilho no corredor encerra/avança a sala.
/// </summary>
public partial class ExitDoor : StaticBody2D
{
    public static ExitDoor Instance { get; private set; }

    [Export] public bool StartsOpen { get; set; } = false;

    public bool IsOpen { get; private set; }

    CollisionShape2D shape;
    CanvasItem bars;
    bool triggered;
    bool warnedUnspentChips;
    int warnedChipCount = -1;

    /// <summary>
    /// Regra pura do aviso de fichas gastáveis na Sala de Descanso (#60): só alerta uma vez quando
    /// há fichas e existe pelo menos uma estação pagável/disponível (respeita pós-Fase 14).
    /// </summary>
    public static bool ShouldWarnUnspentChips(bool inLounge, bool enemySandboxActive, int chips, bool hasUsableStation, bool alreadyWarned) =>
        inLounge && !enemySandboxActive && chips > 0 && hasUsableStation && !alreadyWarned;

    public override void _Ready()
    {
        Instance = this;
        shape = GetNode<CollisionShape2D>("Shape");
        bars = GetNode<CanvasItem>("Bars");
        GetNode<Area2D>("Trigger").BodyEntered += OnBodyEntered;
        if (StartsOpen)
        {
            IsOpen = true;
            shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            bars.Modulate = new Color(bars.Modulate.R, bars.Modulate.G, bars.Modulate.B, 0f);
        }
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
        CreateTween().TweenProperty(bars, "modulate:a", 0f, 0.6f);
    }

    void OnBodyEntered(Node2D body)
    {
        if (triggered || !IsOpen || body is not PlayerController) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.IsTransitioning) return;

        if (warnedUnspentChips && gm.Chips != warnedChipCount)
            warnedUnspentChips = false;

        bool hasUsable = gm.InLounge && Wayfinder.HasUsableLoungeStation(gm.Chips);
        if (ShouldWarnUnspentChips(gm.InLounge, gm.EnemySandboxActive, gm.Chips, hasUsable, warnedUnspentChips))
        {
            warnedUnspentChips = true;
            warnedChipCount = gm.Chips;
            string plural = gm.Chips == 1 ? "FICHA GASTÁVEL" : "FICHAS GASTÁVEIS";
            HUD.Instance?.ShowWarningBanner(
                $"VOCÊ AINDA TEM {gm.Chips} {plural}!\nENTRE NOVAMENTE NA PORTA PARA SAIR MESMO ASSIM.",
                4.5f);
            return;
        }

        if (gm.InLounge) OnboardingGuide.MarkCompleted();
        triggered = true;
        gm.AdvanceFromExit();
    }
}
