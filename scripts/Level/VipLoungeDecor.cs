using Godot;

/// <summary>
/// Ambientação luxuosa da Sala VIP Clandestina (Issue #137):
/// moldura dourada ornamental no piso, tapete vermelho imperial central, tapete real
/// sob a Mesa Clandestina, tapetes de lounge sob sofás e roleta, além de iluminação
/// quente suave (lustre central + 4 arandelas douradas de parede em gradiente contínuo).
/// Sem colisão e sem competir com a leitura de interface/entidades.
/// </summary>
public partial class VipLoungeDecor : Node2D
{
    static readonly Vector2[] SconcePositions =
    {
        new Vector2(-260f, -518f), // Parede Norte esquerda
        new Vector2(260f, -518f),  // Parede Norte direita
        new Vector2(-902f, -115f), // Parede Oeste
        new Vector2(902f, -115f),  // Parede Leste
    };

    static readonly Vector2[] SconceNormals =
    {
        Vector2.Down,
        Vector2.Down,
        Vector2.Right,
        Vector2.Left,
    };

    [Export] public Vector2 ArenaHalfSizePx { get; set; } = new Vector2(900f, 492f);
    [Export] public Vector2 TableCenterPx { get; set; } = new Vector2(0f, 5f);

    Node2D sconceFixtures;
    Sprite2D chandelierGlow;
    Sprite2D[] sconceGlows;
    float time;

    public override void _Ready()
    {
        ZIndex = -7;

        sconceFixtures = new Node2D { Name = "GoldSconceFixtures", ZIndex = 4 };
        sconceFixtures.Draw += DrawSconceFixtures;
        AddChild(sconceFixtures);

        // Gradiente radial contínuo dourado-champanhe (sem anéis concêntricos)
        var gradient = new Gradient { Offsets = new[] { 0.0f, 0.45f, 1.0f } };
        gradient.Colors = new[]
        {
            new Color(1.0f, 0.84f, 0.48f, 0.46f),
            new Color(1.0f, 0.72f, 0.34f, 0.16f),
            new Color(1.0f, 0.65f, 0.25f, 0.0f),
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

        // Brilho quente suave do lustre central iluminando a Mesa Clandestina
        chandelierGlow = new Sprite2D
        {
            Name = "ChandelierGlow",
            Texture = glowTex,
            Material = addMat,
            Position = TableCenterPx,
            Scale = new Vector2(2.85f, 2.35f),
            ZIndex = 4,
            Modulate = new Color(1f, 1f, 1f, 0.55f),
        };
        AddChild(chandelierGlow);

        // 4 arandelas douradas quentes nas paredes
        sconceGlows = new Sprite2D[SconcePositions.Length];
        for (int i = 0; i < SconcePositions.Length; i++)
        {
            var sp = new Sprite2D
            {
                Name = $"SconceGlow_{i}",
                Texture = glowTex,
                Material = addMat,
                Position = SconcePositions[i] + SconceNormals[i] * 26f,
                Scale = new Vector2(1.45f, 1.45f),
                ZIndex = 4,
                Modulate = new Color(1f, 1f, 1f, 0.62f),
            };
            sconceGlows[i] = sp;
            AddChild(sp);
        }
    }

    public override void _Process(double delta)
    {
        time += (float)delta;
        float breath = 0.5f + 0.5f * Mathf.Sin(time * 1.8f);
        if (chandelierGlow != null)
            chandelierGlow.Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(0.46f, 0.60f, breath));

        if (sconceGlows != null)
        {
            for (int i = 0; i < sconceGlows.Length; i++)
            {
                float sBreath = 0.5f + 0.5f * Mathf.Sin(time * 2.1f + i * 0.9f);
                sconceGlows[i].Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(0.50f, 0.72f, sBreath));
            }
        }
    }

    public override void _Draw()
    {
        Color goldBright = new Color(0.95f, 0.76f, 0.30f, 0.85f);
        Color goldSoft = new Color(0.78f, 0.58f, 0.20f, 0.65f);
        Color goldDim = new Color(0.66f, 0.48f, 0.18f, 0.45f);
        Color carpetImperial = new Color(0.58f, 0.10f, 0.18f, 0.94f);
        Color carpetDark = new Color(0.32f, 0.05f, 0.10f, 0.86f);
        Color carpetLounge = new Color(0.36f, 0.07f, 0.13f, 0.72f);

        // 1. Tapetes de lounge discretos sob os 4 Sofás VIP (NW/NE/SW/SE) e sob a Mesa de Roleta
        DrawGoldTrimmedRug(new Rect2(-880f, -455f, 240f, 200f), carpetLounge, goldDim, goldSoft, inset: 6f);
        DrawGoldTrimmedRug(new Rect2(640f, -455f, 240f, 200f), carpetLounge, goldDim, goldSoft, inset: 6f);
        DrawGoldTrimmedRug(new Rect2(-880f, 255f, 240f, 200f), carpetLounge, goldDim, goldSoft, inset: 6f);
        DrawGoldTrimmedRug(new Rect2(640f, 255f, 240f, 200f), carpetLounge, goldDim, goldSoft, inset: 6f);
        DrawGoldTrimmedRug(new Rect2(-795f, -55f, 370f, 185f), carpetLounge, goldDim, goldSoft, inset: 7f);

        // 2. Tapete Vermelho Imperial central (de sul a norte) com filetes duplos dourados e franjas
        float runnerW = 270f;
        float runnerTop = -ArenaHalfSizePx.Y + 6f;
        float runnerH = ArenaHalfSizePx.Y * 2f - 12f;
        Rect2 runner = new Rect2(-runnerW * 0.5f, runnerTop, runnerW, runnerH);
        DrawRect(runner, carpetImperial, filled: true);
        DrawRect(runner.Grow(-6f), carpetDark, filled: false, width: 4f);
        DrawLine(new Vector2(-runnerW * 0.5f + 10f, runnerTop), new Vector2(-runnerW * 0.5f + 10f, runner.End.Y), goldBright, 3f);
        DrawLine(new Vector2(runnerW * 0.5f - 10f, runnerTop), new Vector2(runnerW * 0.5f - 10f, runner.End.Y), goldBright, 3f);
        DrawLine(new Vector2(-runnerW * 0.5f + 18f, runnerTop), new Vector2(-runnerW * 0.5f + 18f, runner.End.Y), goldSoft, 1.5f);
        DrawLine(new Vector2(runnerW * 0.5f - 18f, runnerTop), new Vector2(runnerW * 0.5f - 18f, runner.End.Y), goldSoft, 1.5f);

        // Pequenos detalhes geométricos dourados no corredor (norte e sul da mesa central)
        DrawFloorDiamond(new Vector2(0f, -265f), 46f, 28f, goldSoft);
        DrawFloorDiamond(new Vector2(0f, 235f), 46f, 28f, goldSoft);

        // Franjas douradas sutis na ponta sul (Entrada VIP)
        for (float fx = -runnerW * 0.5f + 16f; fx <= runnerW * 0.5f - 16f; fx += 12f)
            DrawLine(new Vector2(fx, runner.End.Y - 2f), new Vector2(fx, runner.End.Y + 5f), goldSoft, 2.5f);

        // 3. Tapete Real octogonal/chanfrado sob a Mesa Clandestina
        DrawRoyalCenterRug(TableCenterPx, 210f, 138f, carpetDark, carpetImperial, goldBright, goldSoft);

        // 4. Moldura dourada ornamental dupla contornando todo o salão
        Rect2 roomFrame = new Rect2(-ArenaHalfSizePx + new Vector2(28f, 28f), (ArenaHalfSizePx - new Vector2(28f, 28f)) * 2f);
        DrawRect(roomFrame, goldBright, filled: false, width: 3f);
        DrawRect(roomFrame.Grow(-10f), goldDim, filled: false, width: 1.8f);

        // Cantoneiras clássicas nos 4 cantos do salão
        const float CornerSize = 42f;
        Vector2[] corners =
        {
            roomFrame.Position,
            new Vector2(roomFrame.End.X, roomFrame.Position.Y),
            new Vector2(roomFrame.Position.X, roomFrame.End.Y),
            roomFrame.End,
        };
        Vector2[] signs =
        {
            new Vector2(1f, 1f),
            new Vector2(-1f, 1f),
            new Vector2(1f, -1f),
            new Vector2(-1f, -1f),
        };
        for (int i = 0; i < 4; i++)
        {
            Vector2 c = corners[i];
            Vector2 s = signs[i];
            DrawLine(c, c + new Vector2(s.X * CornerSize, 0f), goldBright, 6f);
            DrawLine(c, c + new Vector2(0f, s.Y * CornerSize), goldBright, 6f);
            DrawCircle(c + new Vector2(s.X * 16f, s.Y * 16f), 4f, goldBright);
        }
    }

    void DrawGoldTrimmedRug(Rect2 rect, Color fill, Color outerGold, Color innerGold, float inset)
    {
        DrawRect(rect, fill, filled: true);
        DrawRect(rect, outerGold, filled: false, width: 2.5f);
        DrawRect(rect.Grow(-inset), innerGold, filled: false, width: 1.5f);
    }

    void DrawRoyalCenterRug(Vector2 center, float hw, float hh, Color darkFill, Color midFill, Color goldMain, Color goldInner)
    {
        float cut = 26f;
        Vector2[] outer =
        {
            center + new Vector2(-hw + cut, -hh),
            center + new Vector2(hw - cut, -hh),
            center + new Vector2(hw, -hh + cut),
            center + new Vector2(hw, hh - cut),
            center + new Vector2(hw - cut, hh),
            center + new Vector2(-hw + cut, hh),
            center + new Vector2(-hw, hh - cut),
            center + new Vector2(-hw, -hh + cut),
            center + new Vector2(-hw + cut, -hh),
        };
        DrawColoredPolygon(outer[..8], midFill);
        DrawPolyline(outer, goldMain, 4f);

        float ihw = hw - 14f, ihh = hh - 12f, icut = cut - 6f;
        Vector2[] inner =
        {
            center + new Vector2(-ihw + icut, -ihh),
            center + new Vector2(ihw - icut, -ihh),
            center + new Vector2(ihw, -ihh + icut),
            center + new Vector2(ihw, ihh - icut),
            center + new Vector2(ihw - icut, ihh),
            center + new Vector2(-ihw + icut, ihh),
            center + new Vector2(-ihw, ihh - icut),
            center + new Vector2(-ihw, -ihh + icut),
            center + new Vector2(-ihw + icut, -ihh),
        };
        DrawColoredPolygon(inner[..8], darkFill);
        DrawPolyline(inner, goldInner, 2f);
    }

    void DrawFloorDiamond(Vector2 center, float rx, float ry, Color color)
    {
        Vector2[] pts =
        {
            center + new Vector2(0f, -ry),
            center + new Vector2(rx, 0f),
            center + new Vector2(0f, ry),
            center + new Vector2(-rx, 0f),
            center + new Vector2(0f, -ry),
        };
        DrawPolyline(pts, color, 2.5f);
        DrawCircle(center, 4f, color);
    }

    void DrawSconceFixtures()
    {
        Color brassDark = new Color(0.54f, 0.36f, 0.12f, 1f);
        Color brassMain = new Color(0.92f, 0.72f, 0.24f, 1f);
        Color flameWarm = new Color(1.0f, 0.88f, 0.56f, 1f);

        for (int i = 0; i < SconcePositions.Length; i++)
        {
            Vector2 p = SconcePositions[i];
            Vector2 n = SconceNormals[i];
            Vector2 t = new Vector2(-n.Y, n.X);

            Vector2[] plate =
            {
                p - t * 14f - n * 6f,
                p + t * 14f - n * 6f,
                p + t * 10f + n * 6f,
                p - t * 10f + n * 6f,
            };
            sconceFixtures.DrawColoredPolygon(plate, brassDark);
            sconceFixtures.DrawPolyline(new[] { plate[0], plate[1], plate[2], plate[3], plate[0] }, brassMain, 1.5f);
            Vector2 lamp = p + n * 9f;
            sconceFixtures.DrawCircle(lamp, 7.5f, brassMain);
            sconceFixtures.DrawCircle(lamp + n * 1f, 4.5f, flameWarm);
        }
    }
}
