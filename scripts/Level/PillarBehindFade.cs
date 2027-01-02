using Godot;

/// <summary>
/// Aplica transparência suave de 50% (alpha = 0.50) apenas à parte superior do pilar
/// (topo + fuste) quando o jogador ou qualquer inimigo/boss vivo passa por trás dele,
/// mantendo a base (UV.y >= BaseStartUv) 100% opaca para preservar a leitura do obstáculo.
/// </summary>
public partial class PillarBehindFade : Sprite2D
{
    const string FadeShaderCode = @"
shader_type canvas_item;
uniform float fade_alpha : hint_range(0.0, 1.0) = 1.0;
uniform float base_start_uv : hint_range(0.0, 1.0) = 0.765;
varying vec4 modulate_color;
void vertex() {
    modulate_color = COLOR;
}
void fragment() {
    vec4 tex = texture(TEXTURE, UV) * modulate_color;
    float a = mix(fade_alpha, 1.0, step(base_start_uv, UV.y));
    COLOR = vec4(tex.rgb, tex.a * a);
}
";

    [Export] public float FadedAlpha { get; set; } = 0.50f;
    [Export] public float FadeSpeed { get; set; } = 8f;
    [Export] public float BaseStartUv { get; set; } = 0.765f;
    [Export] public float HalfWidthPx { get; set; } = 105f;
    [Export] public float MinYOffset { get; set; } = -295f;
    [Export] public float MaxYOffset { get; set; } = 0f;

    ShaderMaterial fadeMaterial;
    float currentAlpha = 1f;

    public override void _Ready()
    {
        var shader = new Shader { Code = FadeShaderCode };
        fadeMaterial = new ShaderMaterial { Shader = shader };
        fadeMaterial.SetShaderParameter("fade_alpha", 1f);
        fadeMaterial.SetShaderParameter("base_start_uv", BaseStartUv);
        Material = fadeMaterial;
    }

    public override void _Process(double delta)
    {
        bool behind = IsAnyActorBehind();
        float target = behind ? FadedAlpha : 1f;
        float t = Mathf.Clamp((float)delta * FadeSpeed, 0f, 1f);
        float next = Mathf.Lerp(currentAlpha, target, t);
        if (Mathf.Abs(next - currentAlpha) < 0.002f) next = target;
        if (Mathf.IsEqualApprox(next, currentAlpha)) return;

        currentAlpha = next;
        fadeMaterial?.SetShaderParameter("fade_alpha", currentAlpha);
    }

    bool IsAnyActorBehind()
    {
        Vector2 basePos = GlobalPosition;

        var player = PlayerController.Instance;
        if (player != null && GodotObject.IsInstanceValid(player) && IsBehind(player.GlobalPosition, basePos))
            return true;

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return false;

        var active = spawner.Active;
        for (int i = 0; i < active.Count; i++)
        {
            var e = active[i];
            if (e != null && GodotObject.IsInstanceValid(e) && !e.IsDead && IsBehind(e.GlobalPosition, basePos))
                return true;
        }

        return false;
    }

    bool IsBehind(Vector2 pos, Vector2 basePos) =>
        Mathf.Abs(pos.X - basePos.X) <= HalfWidthPx
        && pos.Y < basePos.Y + MaxYOffset
        && pos.Y > basePos.Y + MinYOffset;
}
