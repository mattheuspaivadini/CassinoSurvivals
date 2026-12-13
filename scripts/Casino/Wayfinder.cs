using System.Collections.Generic;
using Godot;

/// <summary>
/// Seta orbitando o jogador que aponta para a estação utilizável mais próxima na Sala de Descanso
/// (LoungeStation.All) ou para o caça-níquel legado (SlotMachine.All) enquanto houver fichas (#60).
/// </summary>
public partial class Wayfinder : Node2D
{
    [Export] public Node2D Arrow { get; set; }
    /// <summary>Unidades.</summary>
    [Export] public float OrbitRadius { get; set; } = 1.2f;

    /// <summary>
    /// Escolhe a estação disponível e pagável mais próxima na Sala de Descanso (respeitando remoção pós-F14,
    /// custo em fichas e limite da Roleta por sala/run).
    /// </summary>
    public static LoungeStation FindNearestUsableLounge(Vector2 from, int chips, IReadOnlyList<LoungeStation> stations) =>
        FindNearestUsableLounge(from, chips, stations, preferredType: null);

    /// <summary>
    /// Versão com preferência opcional de estação (ex.: Tutorial priorizando o Bar na Missão 7 e o Caça-níquel na Missão 8).
    /// Quando há estação utilizável do tipo preferido, retorna a mais próxima desse tipo; caso contrário faz fallback para a mais próxima geral.
    /// </summary>
    public static LoungeStation FindNearestUsableLounge(Vector2 from, int chips, IReadOnlyList<LoungeStation> stations, LoungeStationType? preferredType)
    {
        if (chips <= 0 || stations == null) return null;
        LoungeStation best = null;
        float bestSq = float.MaxValue;
        LoungeStation preferredBest = null;
        float preferredBestSq = float.MaxValue;
        for (int i = 0; i < stations.Count; i++)
        {
            var s = stations[i];
            if (s == null || !IsInstanceValid(s) || s.IsRemoved || !s.CanInteract(chips)) continue;
            float sq = (s.GlobalPosition - from).LengthSquared();
            if (preferredType.HasValue && s.StationType == preferredType.Value && sq < preferredBestSq)
            {
                preferredBestSq = sq;
                preferredBest = s;
            }
            if (sq < bestSq) { bestSq = sq; best = s; }
        }
        return preferredBest ?? best;
    }

    public static bool HasUsableLoungeStation(int chips) =>
        FindNearestUsableLounge(Vector2.Zero, chips, LoungeStation.All) != null;

    public override void _Process(double delta)
    {
        if (Arrow == null) return;
        var gm = GameManager.Instance;
        int chips = gm?.Chips ?? 0;
        Vector2 pos = GlobalPosition;

        LoungeStationType? preferred = gm?.TutorialActive == true
            && TutorialController.Instance != null
            && IsInstanceValid(TutorialController.Instance)
            ? TutorialController.Instance.RequiredStation
            : null;

        Node2D target = LoungeStation.All.Count > 0
            ? FindNearestUsableLounge(pos, chips, LoungeStation.All, preferred)
            : (chips > 0 && SlotMachine.All.Count > 0 ? SlotMachine.FindNearest(pos) : null);

        bool show = target != null;
        if (Arrow.Visible != show) Arrow.Visible = show;
        if (!show) return;

        Vector2 deltaPos = target.GlobalPosition - pos;
        if (deltaPos.LengthSquared() < 1f) return;
        Vector2 dir = deltaPos.Normalized();
        Arrow.GlobalPosition = pos + dir * OrbitRadius * Units.Px;
        Arrow.GlobalRotation = dir.Angle() + Mathf.Pi / 2f; // o sprite aponta para cima; no Godot +Y é para baixo
    }
}
