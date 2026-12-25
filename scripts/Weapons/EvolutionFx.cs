using Godot;

/// <summary>
/// Efeitos visuais leves em código para evoluções de armas (Canhão Royal Flush e Sniper Laser).
/// Auto-removem via QueueFree() ao fim da animação, sem depender de assets externos.
/// </summary>
public static partial class EvolutionFx
{
    public static void SpawnRoyalFlushWave(Node context, Vector2 origin, Vector2 dir, float rangePx, float halfAngleRad)
    {
        var root = context?.GetTree()?.CurrentScene;
        if (root is not Node2D) return;
        var fx = new RoyalFlushWaveNode(origin, dir.Angle(), rangePx, halfAngleRad);
        root.AddChild(fx);
    }

    public static void SpawnLaserBeam(Node context, Vector2 from, Vector2 to, bool isCrit)
    {
        var root = context?.GetTree()?.CurrentScene;
        if (root is not Node2D) return;
        var fx = new LaserBeamNode(from, to, isCrit);
        root.AddChild(fx);
    }

    sealed partial class RoyalFlushWaveNode : Node2D
    {
        readonly float angle;
        readonly float maxRange;
        readonly float halfAngle;
        const float Duration = 0.24f;
        float elapsed;

        public RoyalFlushWaveNode() { }

        public RoyalFlushWaveNode(Vector2 origin, float angleRad, float rangePx, float halfAngleRad)
        {
            GlobalPosition = origin;
            angle = angleRad;
            maxRange = rangePx;
            halfAngle = halfAngleRad;
            ZIndex = 7;
        }

        public override void _Process(double delta)
        {
            elapsed += (float)delta;
            if (elapsed >= Duration)
            {
                QueueFree();
                return;
            }
            QueueRedraw();
        }

        public override void _Draw()
        {
            float t = Mathf.Clamp(elapsed / Duration, 0f, 1f);
            float alpha = 1f - t;
            float r = Mathf.Lerp(maxRange * 0.28f, maxRange, Mathf.Sqrt(t));
            int segs = 14;

            // Preenchimento em cone translúcido
            var pts = new Vector2[segs + 2];
            pts[0] = Vector2.Zero;
            for (int i = 0; i <= segs; i++)
            {
                float a = angle - halfAngle + (2f * halfAngle * i / segs);
                pts[i + 1] = Vector2.FromAngle(a) * r;
            }
            DrawColoredPolygon(pts, new Color(1f, 0.56f, 0.14f, alpha * 0.26f));

            // Frente da onda explosiva dourada/laranja
            DrawArc(Vector2.Zero, r, angle - halfAngle, angle + halfAngle, segs, new Color(1f, 0.84f, 0.26f, alpha * 0.95f), 5.5f * (1f - t * 0.45f));
            DrawArc(Vector2.Zero, r * 0.78f, angle - halfAngle * 0.92f, angle + halfAngle * 0.92f, segs, new Color(1f, 0.40f, 0.12f, alpha * 0.70f), 3.0f);
        }
    }

    sealed partial class LaserBeamNode : Node2D
    {
        readonly Vector2 startPos;
        readonly Vector2 endPos;
        readonly bool crit;
        const float Duration = 0.18f;
        float elapsed;

        public LaserBeamNode() { }

        public LaserBeamNode(Vector2 from, Vector2 to, bool isCrit)
        {
            startPos = from;
            endPos = to;
            crit = isCrit;
            ZIndex = 9;
        }

        public override void _Process(double delta)
        {
            elapsed += (float)delta;
            if (elapsed >= Duration)
            {
                QueueFree();
                return;
            }
            QueueRedraw();
        }

        public override void _Draw()
        {
            float t = Mathf.Clamp(elapsed / Duration, 0f, 1f);
            float alpha = 1f - t;
            float widthScale = 1f - t * 0.65f;

            Color glow = crit ? new Color(1f, 0.86f, 0.22f, alpha * 0.45f) : new Color(0.86f, 0.30f, 1f, alpha * 0.45f);
            Color mid = crit ? new Color(1f, 0.92f, 0.48f, alpha * 0.85f) : new Color(0.95f, 0.52f, 1f, alpha * 0.85f);
            Color core = new Color(1f, 1f, 1f, alpha);

            DrawLine(startPos, endPos, glow, (crit ? 20f : 16f) * widthScale, antialiased: true);
            DrawLine(startPos, endPos, mid, (crit ? 10f : 8f) * widthScale, antialiased: true);
            DrawLine(startPos, endPos, core, (crit ? 4.5f : 3.5f) * widthScale, antialiased: true);
            DrawCircle(endPos, (crit ? 12f : 9f) * widthScale, mid);
        }
    }
}
