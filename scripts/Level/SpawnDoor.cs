using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Porta lateral de spawn (PDF, seção 10): pisca um alerta ~1s, abre, solta os inimigos da fila um a um
/// e fecha. A frente da porta fica sempre desobstruída no layout.
/// Visual (filhos): "PanelA"/"PanelB" são as folhas que encolhem para dentro da parede ao abrir,
/// "Lamp" é a lâmpada sobre o vão e "Alert" o brilho no chão durante o alerta.
/// </summary>
public partial class SpawnDoor : Node2D
{
    enum DoorState { Idle, Alert, Open }

    /// <summary>Direção para dentro da arena.</summary>
    [Export] public Vector2 Inward { get; set; } = Vector2.Right;
    [Export] public float AlertTime { get; set; } = 1f;
    [Export] public float ReleaseInterval { get; set; } = 0.35f;
    [Export] public float CloseDelay { get; set; } = 0.5f;
    /// <summary>Unidades a partir da porta: onde o inimigo nasce e até onde anda antes de perseguir.</summary>
    [Export] public float SpawnDistance { get; set; } = 0.9f;
    [Export] public float EntryDistance { get; set; } = 3f;
    [Export] public float SlideTime { get; set; } = 0.25f;
    [Export] public Color LampIdle { get; set; } = new Color(0.35f, 0.08f, 0.1f);
    [Export] public Color LampAlert { get; set; } = new Color(1f, 0.15f, 0.2f);

    public Vector2 SpawnPosition => GlobalPosition + Inward.Normalized() * SpawnDistance * Units.Px;
    public Vector2 InwardDir => Inward.Normalized();
    public Vector2 EntryPosition => GlobalPosition + Inward.Normalized() * EntryDistance * Units.Px;

    readonly struct PendingSpawn
    {
        public readonly Action<SpawnDoor> Spawn;
        public readonly int CountWeight;
        public readonly object Tag;
        public readonly bool CountsAsQueued;
        public readonly Action OnCancelled;

        public PendingSpawn(Action<SpawnDoor> spawn, int countWeight, object tag, bool countsAsQueued, Action onCancelled)
        {
            Spawn = spawn;
            CountWeight = countWeight;
            Tag = tag;
            CountsAsQueued = countsAsQueued;
            OnCancelled = onCancelled;
        }
    }

    readonly List<PendingSpawn> pending = new List<PendingSpawn>();
    Node2D panelA, panelB;
    CanvasItem alert, lamp;
    Tween slide;
    DoorState state;
    float timer;

    public override void _Ready()
    {
        panelA = GetNode<Node2D>("PanelA");
        panelB = GetNode<Node2D>("PanelB");
        lamp = GetNode<CanvasItem>("Lamp");
        alert = GetNode<CanvasItem>("Alert");
        alert.Visible = false;
        lamp.Modulate = LampIdle;
    }

    /// <summary>Agenda um spawn; a ação recebe a porta quando ela estiver aberta.</summary>
    public void Enqueue(Action<SpawnDoor> spawn, int countWeight = 1, object tag = null, bool countsAsQueued = false, Action onCancelled = null) =>
        pending.Add(new PendingSpawn(spawn, Mathf.Max(0, countWeight), tag, countsAsQueued, onCancelled));

    /// <summary>Cancela qualquer spawn pendente na porta, fecha as folhas e retorna o peso total cancelado (spawns + splits pré-contados).</summary>
    public int ClearPending() => ClearPending(out _);

    /// <summary>Cancela qualquer spawn pendente na porta, retornando o peso total cancelado e a parcela da horda planejada.</summary>
    public int ClearPending(out int cancelledHordeWeight)
    {
        int cancelledWeight = 0;
        cancelledHordeWeight = 0;
        for (int i = 0; i < pending.Count; i++)
        {
            cancelledWeight += pending[i].CountWeight;
            if (pending[i].CountsAsQueued) cancelledHordeWeight += pending[i].CountWeight;
            pending[i].OnCancelled?.Invoke();
        }
        pending.Clear();
        if (alert != null) alert.Visible = false;
        if (lamp != null) lamp.Modulate = LampIdle;
        if (state != DoorState.Idle)
        {
            Slide(false);
            state = DoorState.Idle;
        }
        timer = 0f;
        return cancelledWeight;
    }

    /// <summary>Cancela apenas spawns pendentes associados a <paramref name="tag"/> (ex.: reforços de um Boss derrotado).</summary>
    public int CancelByTag(object tag)
    {
        if (tag == null || pending.Count == 0) return 0;
        int cancelledWeight = 0;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (!ReferenceEquals(pending[i].Tag, tag)) continue;
            cancelledWeight += pending[i].CountWeight;
            var onCancelled = pending[i].OnCancelled;
            pending.RemoveAt(i);
            onCancelled?.Invoke();
        }
        if (pending.Count == 0 && state != DoorState.Idle)
        {
            if (alert != null) alert.Visible = false;
            if (lamp != null) lamp.Modulate = LampIdle;
            if (state == DoorState.Open) Slide(false);
            state = DoorState.Idle;
            timer = 0f;
        }
        return cancelledWeight;
    }

    public override void _Process(double delta)
    {
        if (GameManager.Instance != null && (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused)) return;
        float dt = (float)delta;
        switch (state)
        {
            case DoorState.Idle:
                if (pending.Count == 0) return;
                state = DoorState.Alert;
                timer = AlertTime;
                alert.Visible = true;
                break;

            case DoorState.Alert:
                timer -= dt;
                float pulse = Mathf.Abs(Mathf.Sin(timer * 12f));
                alert.Modulate = new Color(alert.Modulate, 0.35f + 0.65f * pulse);
                lamp.Modulate = LampIdle.Lerp(LampAlert, pulse);
                if (timer > 0f) return;
                alert.Visible = false;
                lamp.Modulate = LampAlert;
                Slide(true);
                state = DoorState.Open;
                timer = 0f;
                break;

            case DoorState.Open:
                timer -= dt;
                if (timer > 0f) return;
                if (pending.Count > 0)
                {
                    var next = pending[0];
                    pending.RemoveAt(0);
                    next.Spawn?.Invoke(this);
                    timer = ReleaseInterval;
                }
                else if (timer <= -CloseDelay)
                {
                    Slide(false);
                    lamp.Modulate = LampIdle;
                    state = DoorState.Idle;
                }
                break;
        }
    }

    /// <summary>As folhas têm o pivô na ponta presa à parede: encolher em Y = deslizar para dentro dela.</summary>
    void Slide(bool open)
    {
        slide?.Kill();
        float y = open ? 0.06f : 1f;
        slide = CreateTween().SetParallel();
        slide.TweenProperty(panelA, "scale:y", y, SlideTime);
        slide.TweenProperty(panelB, "scale:y", y, SlideTime);
    }
}
