using System;
using Godot;

/// <summary>
/// Aviso vermelho no chão (círculo, faixa ou cone) que se preenche até o golpe e então chama
/// <c>onStrike</c>. Só avança com o jogo rodando. Criado solto na cena atual, abaixo dos personagens.
/// </summary>
public partial class Telegraph : Node2D
{
    public enum Shape { Circle, Line, Cone }

    static readonly Color Warn = new Color(1f, 0.18f, 0.15f);

    public Shape TelegraphShape { get; private set; }
    Shape shape;
    Vector2 a, b;
    float radius, halfWidth, spread, duration, timer;
    Action onStrike;
    Func<bool> cancelled;
    Node2D follow;

    public static Telegraph Circle(Node context, Vector2 center, float radiusPx, float seconds, Action onStrike, Func<bool> cancelled = null, Node2D follow = null, bool sfx = true) =>
        Create(context, Shape.Circle, center, center, radiusPx, 0f, 0f, seconds, onStrike, cancelled, follow, sfx);

    public static Telegraph Line(Node context, Vector2 from, Vector2 to, float halfWidthPx, float seconds, Action onStrike, Func<bool> cancelled = null) =>
        Create(context, Shape.Line, from, to, 0f, halfWidthPx, 0f, seconds, onStrike, cancelled);

    public static Telegraph Cone(Node context, Vector2 origin, Vector2 aim, float lengthPx, float spreadDegrees, float seconds, Action onStrike, Func<bool> cancelled = null, bool sfx = true) =>
        Create(context, Shape.Cone, origin, origin + aim.Normalized() * lengthPx, lengthPx, 0f, Mathf.DegToRad(spreadDegrees), seconds, onStrike, cancelled, sfx: sfx);

    static Telegraph Create(Node context, Shape shape, Vector2 a, Vector2 b, float radius, float halfWidth, float spread, float seconds, Action onStrike, Func<bool> cancelled, Node2D follow = null, bool sfx = true)
    {
        if (sfx) AudioManager.Instance?.PlayEnemyCharge();
        var t = new Telegraph
        {
            shape = shape, a = a, b = b, radius = radius, halfWidth = halfWidth, spread = spread,
            duration = Mathf.Max(0.05f, seconds), onStrike = onStrike, cancelled = cancelled, follow = follow, ZIndex = 0,
            TelegraphShape = shape,
        };
        var root = (context.IsInsideTree() ? context.GetTree()?.CurrentScene : null) ?? context;
        root.AddChild(t);
        return t;
    }

    public override void _Process(double delta)
    {
        if (cancelled != null && cancelled()) { QueueFree(); return; }
        if (GameManager.Instance != null && (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxEnemiesPaused)) return;

        if (follow != null && IsInstanceValid(follow)) a = follow.GlobalPosition;
        timer += (float)delta;
        QueueRedraw();
        if (timer < duration) return;
        onStrike?.Invoke();
        QueueFree();
    }

    public override void _Draw()
    {
        float p = Mathf.Clamp(timer / duration, 0f, 1f);
        var fill = new Color(Warn, 0.14f + 0.22f * p);
        var edge = new Color(Warn, 0.9f);

        switch (shape)
        {
            case Shape.Circle:
                DrawCircle(a, radius, new Color(Warn, 0.12f));
                DrawCircle(a, radius * p, fill);
                DrawArc(a, radius, 0f, Mathf.Tau, 48, edge, 3f);
                break;

            case Shape.Line:
            {
                Vector2 delta = b - a;
                if (delta.LengthSquared() < 0.0001f) break;
                Vector2 dir = delta.Normalized();
                Vector2 n = dir.Orthogonal() * halfWidth;
                Vector2 tip = a + delta * p;
                DrawColoredPolygon(new[] { a + n, b + n, b - n, a - n }, new Color(Warn, 0.14f));
                DrawColoredPolygon(new[] { a + n, tip + n, tip - n, a - n }, fill);
                DrawPolyline(new[] { a + n, b + n, b - n, a - n, a + n }, edge, 3f);
                break;
            }

            case Shape.Cone:
            {
                float baseAngle = (b - a).Angle();
                const int steps = 16;
                var outer = new Vector2[steps + 2];
                var inner = new Vector2[steps + 2];
                var outline = new Vector2[steps + 3];
                outer[0] = inner[0] = outline[0] = a;
                for (int i = 0; i <= steps; i++)
                {
                    float ang = baseAngle - spread / 2f + spread * i / steps;
                    outer[i + 1] = a + Vector2.FromAngle(ang) * radius;
                    inner[i + 1] = a + Vector2.FromAngle(ang) * radius * p;
                    outline[i + 1] = outer[i + 1];
                }
                outline[steps + 2] = a;
                DrawColoredPolygon(outer, new Color(Warn, 0.14f));
                DrawColoredPolygon(inner, fill);
                DrawPolyline(outline, edge, 3f);
                break;
            }
        }
    }
}
