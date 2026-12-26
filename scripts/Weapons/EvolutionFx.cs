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
        const float Duration = 0.22f;
        float elapsed;

        public LaserBeamNode() { }

        public LaserBeamNode(Vector2 from, Vector2 to, bool isCrit)
        {
            startPos = from;
            endPos = to;
            crit = isCrit;
            ZIndex = 12;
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
            float alpha = 1f - t * t;
            float widthScale = 1f - t * 0.55f;

            // Estilo Cassino VIP: halo rubi/diamante, feixe dourado e núcleo champanhe incandescente
            Color outerHalo = crit
                ? new Color(WeaponEvolutionCatalog.DiamondColor, alpha * 0.48f)
                : new Color(0.95f, 0.14f, 0.30f, alpha * 0.46f);
            Color goldMid = new Color(1f, 0.84f, 0.24f, alpha * 0.92f);
            Color core = new Color(1f, 0.99f, 0.92f, alpha);

            DrawLine(startPos, endPos, outerHalo, (crit ? 22f : 18f) * widthScale, antialiased: true);
            DrawLine(startPos, endPos, goldMid, (crit ? 10.5f : 8.5f) * widthScale, antialiased: true);
            DrawLine(startPos, endPos, core, (crit ? 4.5f : 3.4f) * widthScale, antialiased: true);

            // Detalhes de cassino ao longo do feixe: losangos de Ouros (♦) dourados/rubi cintilantes
            Vector2 delta = endPos - startPos;
            float length = delta.Length();
            if (length > 24f)
            {
                Vector2 dir = delta / length;
                Vector2 perp = dir.Orthogonal();
                const float spacing = 54f;
                int count = Mathf.Clamp((int)(length / spacing), 1, 24);
                for (int i = 1; i <= count; i++)
                {
                    float frac = (float)i / (count + 1);
                    Vector2 p = startPos.Lerp(endPos, frac);
                    float pulse = 0.72f + 0.28f * Mathf.Sin(i * 1.9f + t * 14f);
                    float rx = (crit ? 9.5f : 7.8f) * widthScale * pulse;
                    float ry = (crit ? 6.2f : 5.0f) * widthScale * pulse;
                    bool diamondAccent = crit || (i & 1) == 0;
                    Color fill = diamondAccent
                        ? new Color(1f, 0.90f, 0.36f, alpha * 0.95f)
                        : new Color(1f, 0.24f, 0.38f, alpha * 0.92f);
                    DrawDiamond(p, dir, perp, rx, ry, fill);
                    DrawDiamond(p, dir, perp, rx * 0.45f, ry * 0.45f, core);
                }
            }

            // Clarão estrela de Jackpot (4 pontas) na boca do cano e no impacto final
            DrawFourPointStar(startPos, (crit ? 14f : 10f) * widthScale, goldMid, core);
            DrawFourPointStar(endPos, (crit ? 22f : 17f) * widthScale, crit ? new Color(WeaponEvolutionCatalog.DiamondBright, alpha) : goldMid, core);
        }

        void DrawDiamond(Vector2 center, Vector2 dir, Vector2 perp, float rx, float ry, Color col)
        {
            var pts = new[]
            {
                center + dir * rx,
                center + perp * ry,
                center - dir * rx,
                center - perp * ry,
            };
            DrawColoredPolygon(pts, col);
        }

        void DrawFourPointStar(Vector2 center, float r, Color outer, Color inner)
        {
            float thin = r * 0.26f;
            var pts = new[]
            {
                center + new Vector2(0f, -r),
                center + new Vector2(thin, -thin),
                center + new Vector2(r, 0f),
                center + new Vector2(thin, thin),
                center + new Vector2(0f, r),
                center + new Vector2(-thin, thin),
                center + new Vector2(-r, 0f),
                center + new Vector2(-thin, -thin),
            };
            DrawColoredPolygon(pts, outer);
            DrawCircle(center, r * 0.24f, inner);
        }
    }
}
