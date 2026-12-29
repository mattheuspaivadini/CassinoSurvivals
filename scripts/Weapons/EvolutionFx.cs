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
    static ulong clockOriginMsec;
    static bool clockInitialized;

    /// <summary>Relógio monotônico compartilhado entre todos os overlays de prestígio (sem reset ao reconstruir UI).</summary>
    public static float GlobalAnimTime
    {
        get
        {
            ulong now = Time.GetTicksMsec();
            if (!clockInitialized)
            {
                clockOriginMsec = now;
                clockInitialized = true;
            }
            return (float)((now - clockOriginMsec) * 0.001);
        }
    }

    WeaponPrestigeTier tier = WeaponPrestigeTier.None;
    bool compact;
    bool dimmed;
    bool animateParentBg = true;

    public float AnimTime => GlobalAnimTime;

    public bool Dimmed
    {
        get => dimmed;
        set
        {
            if (dimmed == value) return;
            dimmed = value;
            SyncParentStyleNow();
            QueueRedraw();
        }
    }

    public WeaponPrestigeTier Tier
    {
        get => tier;
        set
        {
            if (tier == value) return;
            tier = value;
            Visible = tier != WeaponPrestigeTier.None;
            SyncParentStyleNow();
            QueueRedraw();
        }
    }

    public static PrestigeCardOverlay Attach(
        Control parent,
        WeaponPrestigeTier initialTier = WeaponPrestigeTier.None,
        bool compact = false,
        bool animateParentBg = true)
    {
        var overlay = new PrestigeCardOverlay
        {
            Name = "PrestigeCardOverlay",
            MouseFilter = MouseFilterEnum.Ignore,
            ClipContents = true,
            ProcessMode = ProcessModeEnum.Always,
            ZIndex = 2,
            compact = compact,
            animateParentBg = animateParentBg,
        };
        overlay.SetAnchorsPreset(LayoutPreset.FullRect);
        parent.AddChild(overlay);
        overlay.Tier = initialTier;
        overlay.Visible = initialTier != WeaponPrestigeTier.None;
        return overlay;
    }

    /// <summary>Sincroniza imediatamente borda (e fundo de PanelContainer) com a animação viva de prestígio.</summary>
    public void SyncParentStyleNow()
    {
        if (tier == WeaponPrestigeTier.None) return;
        Control parent = GetParent() as Control;
        if (parent == null || !IsInstanceValid(parent)) return;

        float time = GlobalAnimTime;
        Color border = tier switch
        {
            WeaponPrestigeTier.DiamondGold => WeaponEvolutionCatalog.EvaluateDiamondGoldColor(time, dimmed),
            WeaponPrestigeTier.Diamond => WeaponEvolutionCatalog.EvaluateDiamondBorder(time, dimmed),
            _ => WeaponEvolutionCatalog.EvaluateGoldBorder(time, dimmed),
        };

        if (parent is PanelContainer panel && panel.HasThemeStyleboxOverride("panel") &&
            panel.GetThemeStylebox("panel") is StyleBoxFlat panelBox)
        {
            panelBox.BorderColor = border;
            if (animateParentBg && !compact)
            {
                panelBox.BgColor = tier switch
                {
                    WeaponPrestigeTier.DiamondGold => WeaponEvolutionCatalog.EvaluateDiamondGoldBg(time, dimmed),
                    WeaponPrestigeTier.Diamond => dimmed
                        ? new Color(0.03f, 0.09f, 0.19f, 0.86f)
                        : WeaponEvolutionCatalog.DiamondDarkBg,
                    _ => dimmed
                        ? new Color(0.10f, 0.07f, 0.02f, 0.86f)
                        : WeaponEvolutionCatalog.GoldDarkBg,
                };
            }
        }
        else if (parent is Button btn)
        {
            if (btn.HasThemeStyleboxOverride("normal") && btn.GetThemeStylebox("normal") is StyleBoxFlat normalBox)
                normalBox.BorderColor = border;
            if (btn.HasThemeStyleboxOverride("hover") && btn.GetThemeStylebox("hover") is StyleBoxFlat hoverBox)
                hoverBox.BorderColor = border.Lightened(0.20f);
        }
    }

    public override void _Process(double delta)
    {
        if (tier == WeaponPrestigeTier.None || !IsVisibleInTree()) return;
        SyncParentStyleNow();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (tier == WeaponPrestigeTier.None) return;
        Vector2 sz = Size;
        if (sz.X < 16f || sz.Y < 14f) return;

        float time = GlobalAnimTime;

        bool isDiamond = tier == WeaponPrestigeTier.Diamond || tier == WeaponPrestigeTier.DiamondGold;
        bool isGold = tier == WeaponPrestigeTier.Gold || tier == WeaponPrestigeTier.DiamondGold;
        bool isBoth = tier == WeaponPrestigeTier.DiamondGold;
        float dimMul = dimmed ? 0.65f : 1f;
        float dgPhase = isBoth ? WeaponEvolutionCatalog.EvaluateDiamondGoldPhase(time) : 0f;

        // 1. Facetas sutis de lapidação nos cantos (identidade de pedra preciosa sem obstruir ícone ou texto)
        if (isBoth)
        {
            float fx = Mathf.Min(sz.X * 0.22f, compact ? 24f : 58f);
            float fy = Mathf.Min(sz.Y * 0.62f, compact ? 18f : 52f);
            float diamondWeight = Mathf.Lerp(1.0f, 0.55f, dgPhase) * dimMul;
            float goldWeight = Mathf.Lerp(0.55f, 1.0f, dgPhase) * dimMul;

            // Canto superior direito: plano facetado azul-diamante
            DrawColoredPolygon(new[] { new Vector2(sz.X, 0f), new Vector2(sz.X - fx, 0f), new Vector2(sz.X, fy) },
                new Color(WeaponEvolutionCatalog.DiamondColor, 0.17f * diamondWeight));
            DrawColoredPolygon(new[] { new Vector2(sz.X - fx * 0.45f, 0f), new Vector2(sz.X - fx * 1.10f, 0f), new Vector2(sz.X, fy * 0.55f) },
                new Color(WeaponEvolutionCatalog.DiamondFacet, 0.12f * diamondWeight));
            DrawLine(new Vector2(sz.X - fx, 0f), new Vector2(sz.X, fy),
                new Color(WeaponEvolutionCatalog.DiamondBright, 0.26f * diamondWeight), 1.2f, antialiased: true);

            // Canto inferior direito: plano facetado dourado
            DrawColoredPolygon(new[] { new Vector2(sz.X, sz.Y), new Vector2(sz.X - fx, sz.Y), new Vector2(sz.X, sz.Y - fy) },
                new Color(WeaponEvolutionCatalog.DiamondGoldColor, 0.18f * goldWeight));
            DrawLine(new Vector2(sz.X - fx, sz.Y), new Vector2(sz.X, sz.Y - fy),
                new Color(1f, 0.92f, 0.52f, 0.24f * goldWeight), 1.2f, antialiased: true);

            // Reflexo discreto no canto superior esquerdo (pequeno, fora da área do ícone)
            float tlx = Mathf.Min(sz.X * 0.11f, compact ? 14f : 26f);
            float tly = Mathf.Min(sz.Y * 0.30f, compact ? 12f : 24f);
            Color tlCol = WeaponEvolutionCatalog.EvaluateDiamondGoldColor(time);
            DrawColoredPolygon(new[] { Vector2.Zero, new Vector2(tlx, 0f), new Vector2(0f, tly) },
                new Color(tlCol, 0.14f * dimMul));
        }
        else if (isDiamond)
        {
            float fx = Mathf.Min(sz.X * 0.22f, compact ? 24f : 56f);
            float fy = Mathf.Min(sz.Y * 0.62f, compact ? 18f : 52f);
            DrawColoredPolygon(new[] { new Vector2(sz.X, 0f), new Vector2(sz.X - fx, 0f), new Vector2(sz.X, fy) },
                new Color(WeaponEvolutionCatalog.DiamondColor, 0.17f * dimMul));
            DrawColoredPolygon(new[] { new Vector2(sz.X - fx * 0.50f, 0f), new Vector2(sz.X - fx * 1.12f, 0f), new Vector2(sz.X, fy * 0.58f) },
                new Color(WeaponEvolutionCatalog.DiamondFacet, 0.12f * dimMul));
            DrawLine(new Vector2(sz.X - fx, 0f), new Vector2(sz.X, fy),
                new Color(WeaponEvolutionCatalog.DiamondBright, 0.26f * dimMul), 1.2f, antialiased: true);
            DrawColoredPolygon(new[] { new Vector2(sz.X, sz.Y), new Vector2(sz.X - fx * 0.85f, sz.Y), new Vector2(sz.X, sz.Y - fy * 0.85f) },
                new Color(WeaponEvolutionCatalog.DiamondPrismatic, 0.13f * dimMul));
        }
        else if (isGold)
        {
            float fx = Mathf.Min(sz.X * 0.20f, compact ? 22f : 48f);
            float fy = Mathf.Min(sz.Y * 0.55f, compact ? 18f : 44f);
            DrawColoredPolygon(new[] { new Vector2(sz.X, 0f), new Vector2(sz.X - fx, 0f), new Vector2(sz.X, fy) },
                new Color(1f, 0.90f, 0.42f, 0.12f * dimMul));
            DrawColoredPolygon(new[] { new Vector2(sz.X, sz.Y), new Vector2(sz.X - fx, sz.Y), new Vector2(sz.X, sz.Y - fy) },
                new Color(1f, 0.72f, 0.16f, 0.12f * dimMul));
        }

        // 2. Faixa diagonal especular (shimmer) correndo periodicamente
        float cycle = isBoth ? 2.6f : 3.2f;
        float phase = (time % cycle) / cycle;
        if (phase < 0.42f)
        {
            float p = phase / 0.42f;
            float bandW = compact ? 16f : 32f;
            float x = Mathf.Lerp(-bandW - sz.Y * 0.5f, sz.X + bandW, p);
            float slant = sz.Y * 0.45f;
            Color shineCol = isBoth
                ? new Color(1f, 0.90f, 0.46f, 0.18f * dimMul)
                : isDiamond
                    ? new Color(WeaponEvolutionCatalog.DiamondBright, 0.18f * dimMul)
                    : new Color(1f, 0.92f, 0.50f, 0.14f * dimMul);
            DrawColoredPolygon(new[]
            {
                new Vector2(x, 0f),
                new Vector2(x + bandW, 0f),
                new Vector2(x + bandW - slant, sz.Y),
                new Vector2(x - slant, sz.Y),
            }, shineCol);

            if (isBoth || isDiamond)
            {
                float x2 = x - bandW * 0.52f;
                Color trailCol = isBoth
                    ? new Color(WeaponEvolutionCatalog.DiamondColor, 0.20f * dimMul)
                    : new Color(WeaponEvolutionCatalog.DiamondColor, 0.14f * dimMul);
                DrawColoredPolygon(new[]
                {
                    new Vector2(x2, 0f),
                    new Vector2(x2 + bandW * 0.42f, 0f),
                    new Vector2(x2 + bandW * 0.42f - slant, sz.Y),
                    new Vector2(x2 - slant, sz.Y),
                }, trailCol);
            }
        }

        // 3. Filete especular superior/inferior respeitando cantos arredondados (sem retângulo quadrado interno)
        if (!compact && sz.X > 48f && sz.Y > 40f)
        {
            const float insetTop = 14f;
            const float insetBot = 18f;
            if (isBoth)
            {
                Color topCol = WeaponEvolutionCatalog.EvaluateDiamondGoldColor(time);
                Color botCol = WeaponEvolutionCatalog.EvaluateDiamondGoldColor(time + Mathf.Pi / 2.8f);
                DrawLine(new Vector2(insetTop, 3f), new Vector2(sz.X - insetTop, 3f),
                    new Color(topCol, 0.72f * dimMul), 1.6f, antialiased: true);
                DrawLine(new Vector2(insetBot, sz.Y - 3.5f), new Vector2(sz.X - insetBot, sz.Y - 3.5f),
                    new Color(botCol, 0.58f * dimMul), 1.3f, antialiased: true);
            }
            else if (isDiamond)
            {
                DrawLine(new Vector2(insetTop, 3f), new Vector2(sz.X - insetTop, 3f),
                    new Color(WeaponEvolutionCatalog.DiamondBright, 0.60f * dimMul), 1.4f, antialiased: true);
                DrawLine(new Vector2(insetBot, sz.Y - 3.5f), new Vector2(sz.X - insetBot, sz.Y - 3.5f),
                    new Color(WeaponEvolutionCatalog.DiamondFacet, 0.45f * dimMul), 1.2f, antialiased: true);
            }
            else if (isGold)
            {
                DrawLine(new Vector2(insetTop, 3f), new Vector2(sz.X - insetTop, 3f),
                    new Color(1f, 0.92f, 0.50f, 0.50f * dimMul), 1.3f, antialiased: true);
            }
        }

        // 4. Micro-estrelinhas (sparkles ✦) posicionadas na margem direita para nunca cobrir o ícone ou textos
        float s1 = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 4.2f), 2f);
        float s2 = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 3.7f + 2.1f), 2f);
        float starR = compact ? 4.8f : 7.0f;

        if (isBoth)
        {
            float s3 = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(time * 4.8f + 4.0f), 2f);
            DrawSparkle(new Vector2(sz.X - 13f, 13f), starR * s1, new Color(WeaponEvolutionCatalog.DiamondColor, 0.96f * s1 * dimMul));
            DrawSparkle(new Vector2(sz.X - 13f, sz.Y - 13f), starR * 0.92f * s2, new Color(WeaponEvolutionCatalog.DiamondGoldColor, 0.96f * s2 * dimMul));
            if (!compact)
                DrawSparkle(new Vector2(sz.X - 30f, 11f), starR * 0.72f * s3, new Color(WeaponEvolutionCatalog.EvaluateDiamondGoldColor(time), 0.88f * s3 * dimMul));
        }
        else if (isDiamond)
        {
            DrawSparkle(new Vector2(sz.X - 13f, 12f), starR * s1, new Color(WeaponEvolutionCatalog.DiamondColor, 0.96f * s1 * dimMul));
            if (!compact)
                DrawSparkle(new Vector2(sz.X - 13f, sz.Y - 13f), starR * 0.80f * s2, new Color(WeaponEvolutionCatalog.DiamondBright, 0.88f * s2 * dimMul));
        }
        else if (isGold)
        {
            DrawSparkle(new Vector2(sz.X - 13f, 12f), starR * 0.85f * s1, new Color(1f, 0.92f, 0.44f, 0.88f * s1 * dimMul));
        }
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
/// Efeitos visuais leves em código para evoluções de armas (Cano Duplo e Mira Laser).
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
        const float Duration = 0.17f;
        float elapsed;

        public LaserBeamNode() { }

        public LaserBeamNode(Vector2 from, Vector2 to, bool isCrit)
        {
            startPos = from;
            endPos = to;
            crit = isCrit;
            ZIndex = 4;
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

            // Estilo Cassino VIP: halo rubi/diamante translúcido, feixe dourado e núcleo champanhe (sem tampar o flash do inimigo)
            Color outerHalo = crit
                ? new Color(WeaponEvolutionCatalog.DiamondColor, alpha * 0.36f)
                : new Color(0.95f, 0.14f, 0.30f, alpha * 0.36f);
            Color goldMid = new Color(1f, 0.84f, 0.24f, alpha * 0.88f);
            Color core = new Color(1f, 0.99f, 0.92f, alpha);

            DrawLine(startPos, endPos, outerHalo, (crit ? 18f : 15f) * widthScale, antialiased: true);
            DrawLine(startPos, endPos, goldMid, (crit ? 8.5f : 7.0f) * widthScale, antialiased: true);
            DrawLine(startPos, endPos, core, (crit ? 3.8f : 2.8f) * widthScale, antialiased: true);

            // Detalhes de cassino ao longo do feixe: losangos de Ouros (♦) dourados/rubi cintilantes
            Vector2 delta = endPos - startPos;
            float length = delta.Length();
            if (length > 24f)
            {
                Vector2 dir = delta / length;
                Vector2 perp = dir.Orthogonal();
                const float spacing = 54f;
                int count = Mathf.Clamp((int)(length / spacing), 1, 48);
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
