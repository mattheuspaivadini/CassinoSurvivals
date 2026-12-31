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
        QueueRedraw(); // desenha o placeholder imediatamente
    }

    /// <summary>Avança o ciclo (puro e testável): alterna Dourada/Inativa a cada CycleSeconds.</summary>
    public void Advance(float dt)
    {
        cycleTimer += dt;
        if (cycleTimer >= CycleSeconds)
        {
            cycleTimer -= CycleSeconds;
            phase = phase == Phase.Dourada ? Phase.Inativa : Phase.Dourada;
            QueueRedraw(); // redesenha ao trocar de fase (também sai da janela de aviso)
        }
    }

    public override void _Process(double delta)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;
        if (gm.IsSandboxEnemiesPaused) return; // pausa do Sandbox: congela ciclo e piscada
        bool wasWarning = IsWarning;
        Phase previous = phase;
        Advance((float)delta);
        if (phase != previous) AudioManager.Instance?.PlayRouletteZonePhase(phase == Phase.Dourada);
        else if (IsWarning && !wasWarning) AudioManager.Instance?.PlayRouletteZoneWarn();
        if (IsWarning) QueueRedraw(); // redesenha apenas durante a janela de aviso (últimos 2s)
    }

    /// <summary>
    /// Placeholder visual da zona no chão (até a arte final do #124): círculo dourado translúcido quando
    /// Dourada, cinza discreto quando Inativa, e piscada clara (~2 Hz) durante toda a janela IsWarning.
    /// </summary>
    public override void _Draw()
    {
        float r = RadiusUnits * Units.Px;
        Color fill;
        if (IsWarning)
        {
            // Piscada ~2 Hz (alternância on/off) durante os 2s de aviso, nas duas direções da troca.
            bool on = Mathf.PosMod(cycleTimer * 4f, 2f) < 1f;
            fill = phase == Phase.Dourada
                ? (on ? new Color(1f, 0.9f, 0.2f, 0.65f) : new Color(1f, 0.8f, 0.1f, 0.14f))
                : (on ? new Color(0.7f, 0.7f, 0.75f, 0.30f) : new Color(0.3f, 0.3f, 0.35f, 0.10f));
        }
        else
        {
            fill = phase == Phase.Dourada
                ? new Color(1f, 0.8f, 0.1f, 0.22f)
                : new Color(0.3f, 0.3f, 0.35f, 0.12f);
        }
        DrawCircle(Vector2.Zero, r, fill);
        DrawCircle(Vector2.Zero, r, new Color(1f, 1f, 1f, 0.35f), false); // borda sutil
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
