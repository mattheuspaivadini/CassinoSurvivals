using System.Collections.Generic;
using Godot;

/// <summary>
/// Raiz de uma fase: lê os obstáculos (grupo "solid"), monta a grade de navegação e mantém o flow
/// field apontando para o jogador. Também responde a colisão de projéteis sem consultas de física.
/// </summary>
public partial class Arena : Node2D
{
    public static Arena Instance { get; private set; }

    /// <summary>Meia área interna jogável, em unidades.</summary>
    [Export] public Vector2 HalfExtents { get; set; } = new Vector2(20f, 26f);
    /// <summary>Folga em volta dos obstáculos na grade (unidades), ~raio de um inimigo.</summary>
    [Export] public float Inflate { get; set; } = 0.5f;
    /// <summary>Margem da câmera além da arena (unidades); o topo ganha espaço extra pela saída.</summary>
    [Export] public float CameraMargin { get; set; } = 2f;
    [Export] public float CameraTopExtra { get; set; } = 4f;
    /// <summary>Sala de Descanso (Blockout 3): trava a câmera em 1 tela fixa (1920x1080) sem scroll.</summary>
    [Export] public bool FixedCamera { get; set; } = false;
    /// <summary>Ato visual desta arena (1 = Salão das Fichas, 2 = High Stakes, 3 = Sala VIP).</summary>
    [Export] public int ActNumber { get; set; } = 1;
    /// <summary>Indica se esta cena usa o layout reduzido de Arena de Boss (Blockout 2).</summary>
    [Export] public bool IsBossArena { get; set; } = false;

    public Rect2 Bounds { get; private set; }
    public ArenaGrid Grid { get; private set; }

    readonly List<Rect2> solids = new List<Rect2>();
    public IReadOnlyList<Rect2> Solids => solids;
    FlowField flow;
    Vector2I lastPlayerCell = new Vector2I(int.MinValue, int.MinValue);

    public override void _Ready()
    {
        Instance = this;
        Vector2 half = HalfExtents * Units.Px;
        Bounds = new Rect2(-half, half * 2f);

        foreach (Node n in GetTree().GetNodesInGroup("solid"))
        {
            if (n is CanvasItem ci && (!ci.Visible || !ci.IsVisibleInTree())) continue;
            foreach (Node child in n.GetChildren())
                if (child is CollisionShape2D cs && !cs.Disabled && cs.Shape is RectangleShape2D rect)
                    solids.Add(new Rect2(cs.GlobalPosition - rect.Size / 2f, rect.Size));
        }

        Grid = new ArenaGrid(Bounds, Units.Px, solids, Inflate * Units.Px);
        flow = new FlowField(Grid);
        LimitCamera();
        if (IsBossArena) ApplyActTheme(ResolveInitialBossAct());
    }

    int ResolveInitialBossAct()
    {
        var gm = GameManager.Instance;
        if (gm != null)
        {
            if (gm.EnemySandboxActive)
            {
                if (gm.SandboxStageToRun > 0)
                    return CampaignRules.ForStage(gm.SandboxStageToRun).Act;
                return ActNumber;
            }
            if (gm.CampaignActive && gm.CurrentStage > 0)
                return CampaignRules.ForStage(gm.CurrentStage).Act;
        }
        return ActNumber;
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        var player = PlayerController.Instance;
        if (player == null) return;
        var cell = Grid.ToCell(player.GlobalPosition);
        if (cell == lastPlayerCell) return;
        lastPlayerCell = cell;
        flow.Compute(cell);
    }

    /// <summary>Linha livre até o alvo: vai direto. Senão segue o flow field quando o alvo é o jogador, ou contorna tangencialmente o obstáculo.</summary>
    public Vector2 Steer(Vector2 from, Vector2 target)
    {
        Vector2 delta = target - from;
        if (delta.LengthSquared() < 1e-6f) return Vector2.Zero;
        Vector2 direct = delta.Normalized();
        if (Grid.LineClear(from, target)) return direct;

        var player = PlayerController.Instance;
        float flowRange = 2f * Units.Px;
        if (player != null && GodotObject.IsInstanceValid(player)
            && target.DistanceSquaredTo(player.GlobalPosition) <= flowRange * flowRange)
        {
            Vector2 d = flow.Direction(from);
            if (d.LengthSquared() > 1e-6f) return d;
        }

        return SteerAroundObstacle(from, direct);
    }

    Vector2 SteerAroundObstacle(Vector2 from, Vector2 direct)
    {
        const int AngleSteps = 6; // ±22.5° até ±135°
        const float StepRad = Mathf.Pi / 8f;
        float checkDist = 2.0f * Units.Px;
        float tieBreakDist = 4.0f * Units.Px;

        for (int k = 1; k <= AngleSteps; k++)
        {
            float angle = k * StepRad;
            Vector2 posDir = direct.Rotated(angle);
            Vector2 negDir = direct.Rotated(-angle);
            bool posClear = IsGridRayClear(from, posDir, checkDist);
            bool negClear = IsGridRayClear(from, negDir, checkDist);
            if (posClear && !negClear) return posDir;
            if (negClear && !posClear) return negDir;
            if (posClear && negClear)
                return MeasureClearDistance(from, posDir, tieBreakDist, useGrid: true)
                    >= MeasureClearDistance(from, negDir, tieBreakDist, useGrid: true)
                    ? posDir : negDir;
        }

        // Fallback caso o ponto inicial esteja colado em células infladas: testa apenas sólidos reais.
        for (int k = 1; k <= AngleSteps; k++)
        {
            float angle = k * StepRad;
            Vector2 posDir = direct.Rotated(angle);
            Vector2 negDir = direct.Rotated(-angle);
            bool posClear = IsSolidRayClear(from, posDir, 1.5f * Units.Px);
            bool negClear = IsSolidRayClear(from, negDir, 1.5f * Units.Px);
            if (posClear && !negClear) return posDir;
            if (negClear && !posClear) return negDir;
            if (posClear && negClear)
                return MeasureClearDistance(from, posDir, tieBreakDist, useGrid: false)
                    >= MeasureClearDistance(from, negDir, tieBreakDist, useGrid: false)
                    ? posDir : negDir;
        }

        return direct;
    }

    bool IsGridRayClear(Vector2 from, Vector2 dir, float dist)
    {
        float step = 0.5f * Units.Px;
        for (float t = step; t <= dist; t += step)
            if (Grid.IsBlocked(Grid.ToCell(from + dir * t))) return false;
        return true;
    }

    bool IsSolidRayClear(Vector2 from, Vector2 dir, float dist)
    {
        float step = 0.5f * Units.Px;
        for (float t = step; t <= dist; t += step)
            if (IsSolid(from + dir * t)) return false;
        return true;
    }

    float MeasureClearDistance(Vector2 from, Vector2 dir, float maxDist, bool useGrid)
    {
        float step = 0.5f * Units.Px;
        for (float t = step; t <= maxDist; t += step)
        {
            Vector2 p = from + dir * t;
            if (useGrid ? Grid.IsBlocked(Grid.ToCell(p)) : IsSolid(p)) return t - step;
        }
        return maxDist;
    }

    /// <summary>Colisão única do PDF: obstáculos e tudo fora da área interna bloqueiam projéteis.</summary>
    public bool IsSolid(Vector2 p)
    {
        if (!Bounds.HasPoint(p)) return true;
        for (int i = 0; i < solids.Count; i++)
            if (solids[i].HasPoint(p)) return true;
        return false;
    }

    /// <summary>
    /// Registra dinamicamente um sólido criado após o _Ready (ex.: Caça-Níquel Instável sob demanda no Tutorial)
    /// na lista de sólidos, grade de navegação e flow field. Simétrico a UnregisterSolid.
    /// </summary>
    public void RegisterSolid(Rect2 rect)
    {
        for (int i = 0; i < solids.Count; i++)
            if (solids[i].Position == rect.Position && solids[i].Size == rect.Size) return;
        solids.Add(rect);
        if (Grid == null) return;
        Grid = new ArenaGrid(Bounds, Units.Px, solids, Inflate * Units.Px);
        flow = new FlowField(Grid);
        lastPlayerCell = new Vector2I(int.MinValue, int.MinValue);
    }

    /// <summary>
    /// Remove um sólido liberado em jogo (Caça-Níquel Instável explodido, #117) e reconstrói a grade e
    /// o flow field: inimigos e projéteis voltam a atravessar o espaço da máquina.
    /// </summary>
    public void UnregisterSolid(Rect2 rect)
    {
        int before = solids.Count;
        solids.RemoveAll(s => s.Position == rect.Position && s.Size == rect.Size);
        if (solids.Count == before) return;
        if (Grid == null) return;
        Grid = new ArenaGrid(Bounds, Units.Px, solids, Inflate * Units.Px);
        flow = new FlowField(Grid);
        lastPlayerCell = new Vector2I(int.MinValue, int.MinValue); // força recomputar o flow field
    }

    /// <summary>Tiro livre entre dois pontos (amostra a cada 20px contra os sólidos reais, sem inflar).</summary>
    public bool ShotClear(Vector2 a, Vector2 b)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 20f));
        for (int i = 1; i < steps; i++)
            if (IsSolid(a.Lerp(b, (float)i / steps))) return false;
        return true;
    }

    /// <summary>Aplica a paleta visual (carpete, corredor, passadeiras, paredes e neon) de um dos 3 Atos.</summary>
    public void ApplyActTheme(int act)
    {
        ActNumber = Mathf.Clamp(act, 1, CampaignRules.ActsCount);
        ActTheme theme = CampaignRules.GetActTheme(ActNumber);

        var carpet = GetNodeOrNull<Sprite2D>("Floor/Carpet");
        if (carpet != null) carpet.Modulate = theme.CarpetModulate;

        var corridorCarpet = GetNodeOrNull<Sprite2D>("Floor/CorridorCarpet");
        if (corridorCarpet != null) corridorCarpet.Modulate = theme.CarpetModulate;

        var floor = GetNodeOrNull<Node>("Floor");
        if (floor != null)
        {
            foreach (Node child in floor.GetChildren())
            {
                if (child is Sprite2D s && s.Name.ToString().StartsWith("Rug"))
                    s.Modulate = theme.RugModulate;
            }
        }

        var walls = GetNodeOrNull<Node>("Walls");
        if (walls != null)
        {
            foreach (Node child in walls.GetChildren())
            {
                if (child is Sprite2D direct && direct.Name == "NorthTrim")
                {
                    direct.Modulate = theme.NeonTrimColor;
                    continue;
                }
                foreach (Node sub in child.GetChildren())
                {
                    if (sub is not Sprite2D sp) continue;
                    if (sp.Name == "Trim") sp.Modulate = theme.NeonTrimColor;
                    else if (sp.Name == "Sprite") sp.Modulate = theme.WallModulate;
                }
            }
        }

        var doors = GetNodeOrNull<Node>("Doors");
        if (doors != null)
        {
            foreach (Node door in doors.GetChildren())
            {
                var neonA = door.GetNodeOrNull<Sprite2D>("PanelA/Neon");
                if (neonA != null) neonA.Modulate = theme.NeonTrimColor;
                var neonB = door.GetNodeOrNull<Sprite2D>("PanelB/Neon");
                if (neonB != null) neonB.Modulate = theme.NeonTrimColor;
            }
        }
    }

    void LimitCamera()
    {
        var cam = PlayerController.Instance?.GetNodeOrNull<Camera2D>("Camera");
        if (cam == null) return;
        if (FixedCamera)
        {
            cam.PositionSmoothingEnabled = false;
            cam.LimitLeft = -960;
            cam.LimitRight = 960;
            cam.LimitTop = -540;
            cam.LimitBottom = 540;
            return;
        }
        float m = CameraMargin * Units.Px;
        cam.LimitLeft = Mathf.FloorToInt(Bounds.Position.X - m);
        cam.LimitRight = Mathf.CeilToInt(Bounds.End.X + m);
        cam.LimitTop = Mathf.FloorToInt(Bounds.Position.Y - m - CameraTopExtra * Units.Px);
        cam.LimitBottom = Mathf.CeilToInt(Bounds.End.Y + m);
    }
}
