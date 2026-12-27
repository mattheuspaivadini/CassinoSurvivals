using System.Collections.Generic;
using Godot;

/// <summary>
/// Zona de Roleta (Ato 2, #117): área do chão que alterna a cada 12s entre Dourada (+20% de dano do
/// jogador e +25% de pontos) e Inativa, com aviso de 2s antes de cada troca. O bônus vale enquanto o
/// jogador estiver dentro do raio de uma zona Dourada. Criada pelo ArenaHazardSpawner (marcadores
/// RouletteZone_* do #109).
/// </summary>
public partial class RouletteZone : Node2D
{
    public enum Phase { Dourada, Inativa }

    /// <summary>Duração de cada fase do ciclo (spec #117).</summary>
    public const float CycleSeconds = 12f;
    /// <summary>Aviso antes de cada troca (spec #117).</summary>
    public const float WarnSeconds = 2f;
    /// <summary>Bônus de dano do jogador dentro de uma zona Dourada (spec #117).</summary>
    public const float DamageBonus = 0.20f;
    /// <summary>Bônus de pontos do jogador dentro de uma zona Dourada (spec #117).</summary>
    public const float ScoreBonus = 0.25f;
    /// <summary>Raio da zona: a spec não fixa; placeholder até o balanceamento do #124.</summary>
    public const float RadiusUnits = 2.0f;

    /// <summary>Zonas vivas na fase (consultas estáticas de dano/pontos e testes do SelfCheck).</summary>
    public static readonly List<RouletteZone> ActiveZones = new List<RouletteZone>();

    float cycleTimer;
    Phase phase = Phase.Dourada; // começa Dourada (spec #117)

    public Phase CurrentPhase => phase;
    /// <summary>True nos últimos 2s da fase atual: telegraph de troca iminente.</summary>
    public bool IsWarning => cycleTimer >= CycleSeconds - WarnSeconds;

    public override void _ExitTree() => ActiveZones.Remove(this);

    /// <summary>Chamar depois de AddChild (ou direto no SelfCheck, sem árvore).</summary>
    public void Setup(Vector2 pos)
    {
        GlobalPosition = pos;
        ZIndex = -2; // decalque no chão, abaixo dos atores
        if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
    }

    /// <summary>Avança o ciclo (puro e testável): alterna Dourada/Inativa a cada CycleSeconds.</summary>
    public void Advance(float dt)
    {
        cycleTimer += dt;
        if (cycleTimer >= CycleSeconds)
        {
            cycleTimer -= CycleSeconds;
            phase = phase == Phase.Dourada ? Phase.Inativa : Phase.Dourada;
        }
    }

    public override void _Process(double delta)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;
        Advance((float)delta);
    }

    bool InRadius(Vector2 p)
    {
        float r = RadiusUnits * Units.Px;
        return p.DistanceSquaredTo(GlobalPosition) <= r * r;
    }

    /// <summary>Multiplicador de dano do jogador na posição dada (zona Dourada: ×1,20). Zonas sobrepostas compõem.</summary>
    public static float PlayerDamageMultiplier(Vector2 playerPos)
    {
        float mult = 1f;
        foreach (var z in ActiveZones)
            if (z.phase == Phase.Dourada && z.InRadius(playerPos)) mult *= 1f + DamageBonus;
        return mult;
    }

    /// <summary>Multiplicador de pontos do jogador na posição dada (zona Dourada: ×1,25). Zonas sobrepostas compõem.</summary>
    public static float PlayerScoreMultiplier(Vector2 playerPos)
    {
        float mult = 1f;
        foreach (var z in ActiveZones)
            if (z.phase == Phase.Dourada && z.InRadius(playerPos)) mult *= 1f + ScoreBonus;
        return mult;
    }
}
