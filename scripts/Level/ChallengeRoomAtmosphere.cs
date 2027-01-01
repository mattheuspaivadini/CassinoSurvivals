using Godot;

/// <summary>
/// Atmosfera visual da Sala de Desafio (Issue #137):
/// faixas de perigo diante das 4 portas de spawn, sombra perimetral suave,
/// 4 sirenes montadas diretamente nas paredes alternando entre APAGADA (escura, sem luz)
/// e ACESA (único tom de vermelho com gradiente radial contínuo, sem anéis concêntricos).
/// </summary>
public partial class ChallengeRoomAtmosphere : Node2D
{
    const string VignetteShaderCode = @"
shader_type canvas_item;
uniform float pulse_alpha : hint_range(0.0, 1.0) = 0.28;
void fragment() {
    vec2 centered = (UV - vec2(0.5)) * 2.0;
    float dist = length(centered);
    float edge = smoothstep(0.48, 1.16, dist);
    COLOR = vec4(0.04, 0.008, 0.025, edge * pulse_alpha);
}
";

    readonly struct WallSiren
    {
        public readonly Vector2 Position;
        public readonly Vector2 Normal;
        public readonly float Phase;

        public WallSiren(Vector2 position, Vector2 normal, float phase)
        {
            Position = position;
            Normal = normal;
            Phase = phase;
        }
    }

    static readonly WallSiren[] Sirens =
    {
        new WallSiren(new Vector2(-520f, -985f), Vector2.Down, 0f),        // Parede Norte esquerda
        new WallSiren(new Vector2(520f, -985f), Vector2.Down, Mathf.Pi),   // Parede Norte direita
        new WallSiren(new Vector2(-1336f, 735f), Vector2.Right, Mathf.Pi), // Parede Oeste sul
        new WallSiren(new Vector2(1336f, 735f), Vector2.Left, 0f),         // Parede Leste sul
    };

    [Export] public Vector2 ArenaHalfSizePx { get; set; } = new Vector2(1320f, 960f);
    [Export] public bool EnableVignette { get; set; } = true;

    ShaderMaterial vignetteMaterial;
    Node2D fixturesLayer;
    Sprite2D[] glowSprites;
    float time;

    public override void _Ready()
    {
        ZIndex = -7;

        fixturesLayer = new Node2D { Name = "WallSirenFixtures", ZIndex = 4 };
        fixturesLayer.Draw += DrawSirenFixtures;
        AddChild(fixturesLayer);

        // Textura radial contínua (único tom de vermelho, sem anéis ou degraus)
        var gradient = new Gradient { Offsets = new[] { 0.0f, 0.48f, 1.0f } };
        gradient.Colors = new[]
        {
            new Color(1.0f, 0.14f, 0.18f, 0.58f),
            new Color(1.0f, 0.14f, 0.18f, 0.18f),
            new Color(1.0f, 0.14f, 0.18f, 0.0f),
        };
        var glowTex = new GradientTexture2D
        {
            Gradient = gradient,
            Width = 256,
            Height = 256,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0.0f),
        };
        var addMat = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

        glowSprites = new Sprite2D[Sirens.Length];
        for (int i = 0; i < Sirens.Length; i++)
        {
            var s = Sirens[i];
            var sp = new Sprite2D
            {
                Name = $"SirenGlow_{i}",
                Texture = glowTex,
                Material = addMat,
                Position = s.Position + s.Normal * 28f,
                Scale = new Vector2(2.2f, 2.2f),
                ZIndex = 5,
                Visible = false,
            };
            glowSprites[i] = sp;
            AddChild(sp);
        }

        if (!EnableVignette) return;

        var layer = new CanvasLayer
        {
            Name = "VignetteLayer",
            Layer = 0, // abaixo de Canvas_Static / Canvas_HUD (Layer 1)
        };
        var rect = new ColorRect
        {
            Name = "VignetteRect",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);

        var shader = new Shader { Code = VignetteShaderCode };
        vignetteMaterial = new ShaderMaterial { Shader = shader };
        vignetteMaterial.SetShaderParameter("pulse_alpha", 0.28f);
        rect.Material = vignetteMaterial;

        layer.AddChild(rect);
        AddChild(layer);
    }

    public override void _Process(double delta)
    {
        time += (float)delta;
        if (vignetteMaterial != null)
        {
            float alpha = 0.28f + 0.02f * Mathf.Sin(time * 2.2f);
            vignetteMaterial.SetShaderParameter("pulse_alpha", alpha);
        }

        if (glowSprites != null)
        {
            for (int i = 0; i < Sirens.Length; i++)
            {
                float on = GetSirenOnAmount(Sirens[i].Phase);
                var sp = glowSprites[i];
                if (on <= 0.01f)
                {
                    sp.Visible = false;
                }
                else
                {
                    sp.Visible = true;
                    sp.Modulate = new Color(1f, 1f, 1f, on);
                }
            }
        }

        QueueRedraw();
        fixturesLayer?.QueueRedraw();
    }

    float GetSirenOnAmount(float phase) =>
        Mathf.SmoothStep(0.15f, 0.45f, Mathf.Sin(time * 3.0f + phase));

    public override void _Draw()
    {
        float breath = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
        DrawPerimeterShadow();
        DrawDoorHazardZones(breath);
    }

    void DrawPerimeterShadow()
    {
        float w = ArenaHalfSizePx.X;
        float h = ArenaHalfSizePx.Y;
        float[] depths = { 160f, 95f, 45f };
        float[] alphas = { 0.08f, 0.12f, 0.16f };

        for (int i = 0; i < depths.Length; i++)
        {
            float d = depths[i];
            Color c = new Color(0.02f, 0.004f, 0.014f, alphas[i]);
            DrawRect(new Rect2(-w, -h, w * 2f, d), c, filled: true);
            DrawRect(new Rect2(-w, h - d, w * 2f, d), c, filled: true);
            DrawRect(new Rect2(-w, -h + d, d, (h - d) * 2f), c, filled: true);
            DrawRect(new Rect2(w - d, -h + d, d, (h - d) * 2f), c, filled: true);
        }
    }

    void DrawDoorHazardZones(float breath)
    {
        // Faixas diante das 4 portas de spawn (-1320, ±480) e (1320, ±480)
        const float ZoneW = 84f;
        const float ZoneH = 216f;
        float[] doorYs = { -480f, 480f };
        Color bg = new Color(0.06f, 0.03f, 0.04f, 0.78f);
        Color stripe = new Color(0.92f, 0.65f, 0.12f, 0.72f);
        Color border = new Color(1.0f, 0.18f, 0.28f, 0.75f + 0.20f * breath);

        foreach (float y in doorYs)
        {
            DrawSingleHazardRect(new Rect2(-ArenaHalfSizePx.X, y - ZoneH * 0.5f, ZoneW, ZoneH), bg, stripe, border);
            DrawSingleHazardRect(new Rect2(ArenaHalfSizePx.X - ZoneW, y - ZoneH * 0.5f, ZoneW, ZoneH), bg, stripe, border);
        }
    }

    void DrawSingleHazardRect(Rect2 rect, Color bg, Color stripeColor, Color borderColor)
    {
        DrawRect(rect, bg, filled: true);

        const float StripeStep = 28f;
        const float StripeWidth = 12f;
        float x0 = rect.Position.X;
        float y0 = rect.Position.Y;

        for (float d = -rect.Size.Y; d < rect.Size.X + rect.Size.Y; d += StripeStep)
        {
            float sx0 = x0 + d;
            float sy0 = y0;
            float sx1 = sx0 - rect.Size.X;
            float sy1 = y0 + rect.Size.X;

            if (ClipDiagonalStripe(sx0, sy0, sx1, sy1, rect, out Vector2 a, out Vector2 b))
                DrawLine(a, b, stripeColor, StripeWidth);
        }

        DrawRect(rect, borderColor, filled: false, width: 3f);
    }

    static bool ClipDiagonalStripe(float xA, float yA, float xB, float yB, Rect2 bounds, out Vector2 p0, out Vector2 p1)
    {
        p0 = Vector2.Zero;
        p1 = Vector2.Zero;

        float dx = xB - xA;
        float dy = yB - yA;
        float tMin = -100f;
        float tMax = 100f;

        if (!ClipAxis(xA, dx, bounds.Position.X, bounds.End.X, ref tMin, ref tMax)) return false;
        if (!ClipAxis(yA, dy, bounds.Position.Y, bounds.End.Y, ref tMin, ref tMax)) return false;
        if (tMax <= tMin) return false;

        p0 = new Vector2(xA + tMin * dx, yA + tMin * dy);
        p1 = new Vector2(xA + tMax * dx, yA + tMax * dy);
        return true;
    }

    static bool ClipAxis(float origin, float dir, float minVal, float maxVal, ref float tMin, ref float tMax)
    {
        if (Mathf.IsZeroApprox(dir)) return origin >= minVal && origin <= maxVal;
        float t1 = (minVal - origin) / dir;
        float t2 = (maxVal - origin) / dir;
        if (t1 > t2) (t1, t2) = (t2, t1);
        tMin = Mathf.Max(tMin, t1);
        tMax = Mathf.Min(tMax, t2);
        return tMin <= tMax;
    }

    void DrawSirenFixtures()
    {
        Color offColor = new Color(0.24f, 0.04f, 0.06f, 1f);
        Color onColor = new Color(1.0f, 0.16f, 0.20f, 1f);

        foreach (var s in Sirens)
        {
            float on = GetSirenOnAmount(s.Phase);
            Vector2 p = s.Position;
            Vector2 n = s.Normal;
            Vector2 tangent = new Vector2(-n.Y, n.X);

            // Base/suporte metálico fixado na parede
            Vector2 baseCenter = p - n * 6f;
            Vector2[] plate =
            {
                baseCenter - tangent * 20f - n * 8f,
                baseCenter + tangent * 20f - n * 8f,
                baseCenter + tangent * 18f + n * 8f,
                baseCenter - tangent * 18f + n * 8f,
            };
            fixturesLayer.DrawColoredPolygon(plate, new Color(0.16f, 0.12f, 0.18f, 1f));
            fixturesLayer.DrawPolyline(new[] { plate[0], plate[1], plate[2], plate[3], plate[0] }, new Color(0.40f, 0.32f, 0.42f, 1f), 2f);

            // Cúpula: apagada (escura, sem emissão) ↔ acesa (único tom de vermelho)
            Vector2 bulb = p + n * 10f;
            fixturesLayer.DrawCircle(bulb, 14f, new Color(0.08f, 0.03f, 0.05f, 0.96f));
            fixturesLayer.DrawCircle(bulb, 11f, offColor.Lerp(onColor, on));
        }
    }
}
