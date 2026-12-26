using Godot;

/// <summary>Nível visual de prestígio de uma arma/card: Normal, Dourada (Nv 10), Diamante (Evoluída) ou Diamante+Ouro.</summary>
public enum WeaponPrestigeTier
{
    None = 0,
    Gold = 1,
    Diamond = 2,
    DiamondGold = 3,
}

/// <summary>
/// Overlay UI leve e reutilizável que aplica acabamento real de Ouro, Diamante lapidado
/// ou Diamante + Ouro (facetas cristalinas sutis, brilho diagonal e estrelinhas cintilantes)
/// sobre cards do HUD, Sala de Descanso e Resumo da Build sem poluir o texto.
/// </summary>
public partial class PrestigeCardOverlay : Control
{
    WeaponPrestigeTier tier = WeaponPrestigeTier.None;
    float time;
    bool compact;

    public WeaponPrestigeTier Tier
    {
        get => tier;
        set
        {
            if (tier == value) return;
            tier = value;
            Visible = tier != WeaponPrestigeTier.None;
            QueueRedraw();
        }
    }

    public static PrestigeCardOverlay Attach(Control parent, WeaponPrestigeTier initialTier = WeaponPrestigeTier.None, bool compact = false)
    {
        var overlay = new PrestigeCardOverlay
        {
            Name = "PrestigeCardOverlay",
            MouseFilter = MouseFilterEnum.Ignore,
            ClipContents = true,
            ProcessMode = ProcessModeEnum.Always,
            ZIndex = 2,
            compact = compact,
        };
        overlay.SetAnchorsPreset(LayoutPreset.FullRect);
        parent.AddChild(overlay);
        overlay.Tier = initialTier;
        overlay.Visible = initialTier != WeaponPrestigeTier.None;
        return overlay;
    }

    public override void _Process(double delta)
    {
        if (tier == WeaponPrestigeTier.None || !IsVisibleInTree()) return;
        time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (tier == WeaponPrestigeTier.None) return;
        Vector2 sz = Size;
        if (sz.X < 16f || sz.Y < 14f) return;

        bool isDiamond = tier == WeaponPrestigeTier.Diamond || tier == WeaponPrestigeTier.DiamondGold;
        bool isGold = tier == WeaponPrestigeTier.Gold || tier == WeaponPrestigeTier.DiamondGold;
        bool isBoth = tier == WeaponPrestigeTier.DiamondGold;

        // 1. Facetas sutis de lapidação nos cantos (identidade cristalina de Diamante / Ouro+Diamante)
        if (isDiamond)
        {
            float fx = Mathf.Min(sz.X * 0.24f, compact ? 28f : 62f);
            float fy = Mathf.Min(sz.Y * 0.65f, compact ? 22f : 56f);
            Color facetTop = isBoth
                ? new Color(WeaponEvolutionCatalog.DiamondBright, 0.13f)
                : new Color(WeaponEvolutionCatalog.DiamondBright, 0.15f);
            Color facetBot = isBoth
                ? new Color(WeaponEvolutionCatalog.DiamondGoldColor, 0.14f)
                : new Color(WeaponEvolutionCatalog.DiamondPrismatic, 0.11f);
            DrawColoredPolygon(new[] { Vector2.Zero, new Vector2(fx, 0f), new Vector2(0f, fy) }, facetTop);
            DrawColoredPolygon(new[] { new Vector2(fx * 0.55f, 0f), new Vector2(fx * 1.15f, 0f), new Vector2(0f, fy * 0.68f) },
                new Color(WeaponEvolutionCatalog.DiamondFacet, 0.08f));
            DrawColoredPolygon(new[] { new Vector2(sz.X, sz.Y), new Vector2(sz.X - fx, sz.Y), new Vector2(sz.X, sz.Y - fy) }, facetBot);
        }
        else if (isGold)
        {
            float fx = Mathf.Min(sz.X * 0.22f, compact ? 24f : 52f);
            float fy = Mathf.Min(sz.Y * 0.60f, compact ? 20f : 48f);
            DrawColoredPolygon(new[] { Vector2.Zero, new Vector2(fx, 0f), new Vector2(0f, fy) }, new Color(1f, 0.92f, 0.45f, 0.11f));
            DrawColoredPolygon(new[] { new Vector2(sz.X, sz.Y), new Vector2(sz.X - fx, sz.Y), new Vector2(sz.X, sz.Y - fy) }, new Color(1f, 0.72f, 0.16f, 0.11f));
        }

        // 2. Faixa diagonal especular (shimmer) correndo periodicamente
        float cycle = isBoth ? 2.6f : 3.4f;
        float phase = (time % cycle) / cycle;
        if (phase < 0.42f)
        {
            float p = phase / 0.42f;
            float bandW = compact ? 18f : 34f;
            float x = Mathf.Lerp(-bandW - sz.Y * 0.5f, sz.X + bandW, p);
            float slant = sz.Y * 0.45f;
            Color shineCol = isBoth
                ? new Color(1f, 0.97f, 0.82f, 0.18f)
                : isDiamond
                    ? new Color(0.95f, 0.99f, 1f, 0.18f)
                    : new Color(1f, 0.94f, 0.55f, 0.14f);
            DrawColoredPolygon(new[]
            {
                new Vector2(x, 0f),
                new Vector2(x + bandW, 0f),
                new Vector2(x + bandW - slant, sz.Y),
                new Vector2(x - slant, sz.Y),
            }, shineCol);

            if (isBoth)
            {
                // Segundo reflexo fino azul-diamante ao lado do reflexo dourado
                float x2 = x - bandW * 0.55f;
                DrawColoredPolygon(new[]
                {
                    new Vector2(x2, 0f),
                    new Vector2(x2 + bandW * 0.35f, 0f),
                    new Vector2(x2 + bandW * 0.35f - slant, sz.Y),
                    new Vector2(x2 - slant, sz.Y),
                }, new Color(WeaponEvolutionCatalog.DiamondColor, 0.16f));
            }
        }

        // 3. Moldura interna de brilho lapidado (especialmente marcante em Diamante e Diamante+Ouro)
        if (isBoth)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.6f);
            Color innerBorder = WeaponEvolutionCatalog.DiamondBright.Lerp(WeaponEvolutionCatalog.DiamondGoldColor, pulse * 0.45f);
            DrawRect(new Rect2(4f, 4f, sz.X - 8f, sz.Y - 8f), new Color(innerBorder, 0.65f), filled: false, width: 1.5f);
            // Pequenos losangos de joia nas 4 quinas
            float d = compact ? 3.5f : 5.0f;
            DrawGemDiamond(new Vector2(8f, 8f), d, WeaponEvolutionCatalog.DiamondBright);
            DrawGemDiamond(new Vector2(sz.X - 8f, 8f), d, WeaponEvolutionCatalog.DiamondGoldColor);
            DrawGemDiamond(new Vector2(8f, sz.Y - 8f), d, WeaponEvolutionCatalog.DiamondGoldColor);
            DrawGemDiamond(new Vector2(sz.X - 8f, sz.Y - 8f), d, WeaponEvolutionCatalog.DiamondBright);
        }
        else if (isDiamond)
        {
            DrawRect(new Rect2(4f, 4f, sz.X - 8f, sz.Y - 8f), new Color(WeaponEvolutionCatalog.DiamondBright, 0.45f), filled: false, width: 1.2f);
            if (!compact)
            {
                DrawGemDiamond(new Vector2(8f, 8f), 4.2f, WeaponEvolutionCatalog.DiamondBright);
                DrawGemDiamond(new Vector2(sz.X - 8f, sz.Y - 8f), 4.2f, WeaponEvolutionCatalog.DiamondFacet);
            }
        }

        // 4. Micro-estrelinhas (sparkles ✦) cintilantes discretas nos cantos
        float s1 = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 4.2f), 2f);
        float s2 = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 3.7f + 2.1f), 2f);
        float starR = compact ? 5.2f : 7.5f;

        if (isBoth)
        {
            float s3 = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 4.8f + 4.0f), 2f);
            DrawSparkle(new Vector2(sz.X - 14f, 13f), starR * s1, new Color(WeaponEvolutionCatalog.DiamondBright, 0.95f * s1));
            DrawSparkle(new Vector2(14f, sz.Y - 13f), starR * 0.9f * s2, new Color(WeaponEvolutionCatalog.DiamondGoldColor, 0.95f * s2));
            if (!compact)
                DrawSparkle(new Vector2(sz.X - 28f, sz.Y - 12f), starR * 0.85f * s3, new Color(WeaponEvolutionCatalog.DiamondBright, 0.88f * s3));
        }
        else if (isDiamond)
        {
            DrawSparkle(new Vector2(sz.X - 14f, 12f), starR * s1, new Color(WeaponEvolutionCatalog.DiamondBright, 0.95f * s1));
            if (!compact)
                DrawSparkle(new Vector2(14f, sz.Y - 12f), starR * 0.8f * s2, new Color(WeaponEvolutionCatalog.DiamondFacet, 0.85f * s2));
        }
        else if (isGold)
        {
            DrawSparkle(new Vector2(sz.X - 14f, 12f), starR * 0.85f * s1, new Color(1f, 0.95f, 0.55f, 0.88f * s1));
        }
    }

    void DrawGemDiamond(Vector2 c, float r, Color col)
    {
        DrawColoredPolygon(new[]
        {
            c + new Vector2(0f, -r),
            c + new Vector2(r * 0.78f, 0f),
            c + new Vector2(0f, r),
            c + new Vector2(-r * 0.78f, 0f),
        }, col);
    }

    void DrawSparkle(Vector2 c, float r, Color col)
    {
        if (r < 1.2f) return;
        float t = r * 0.24f;
        DrawColoredPolygon(new[]
        {
            c + new Vector2(0f, -r),
            c + new Vector2(t, -t),
            c + new Vector2(r, 0f),
            c + new Vector2(t, t),
            c + new Vector2(0f, r),
            c + new Vector2(-t, t),
            c + new Vector2(-r, 0f),
            c + new Vector2(-t, -t),
        }, col);
        DrawCircle(c, r * 0.22f, new Color(Colors.White, col.A));
    }
}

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
