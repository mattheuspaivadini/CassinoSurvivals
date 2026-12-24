using Godot;

/// <summary>
/// Aplica transparência suave de 30% (alpha = 0.70) ao sprite da coluna quando
/// o jogador ou qualquer inimigo/boss vivo passa por trás dela, evitando surpresas.
/// </summary>
public partial class PillarBehindFade : Sprite2D
{
    [Export] public float FadedAlpha { get; set; } = 0.70f;
    [Export] public float FadeSpeed { get; set; } = 8f;
    [Export] public float HalfWidthPx { get; set; } = 105f;
    [Export] public float MinYOffset { get; set; } = -295f;
    [Export] public float MaxYOffset { get; set; } = 0f;

    float currentAlpha = 1f;

    public override void _Process(double delta)
    {
        bool behind = IsAnyActorBehind();
        float target = behind ? FadedAlpha : 1f;
        float t = Mathf.Clamp((float)delta * FadeSpeed, 0f, 1f);
        float next = Mathf.Lerp(currentAlpha, target, t);
        if (Mathf.Abs(next - currentAlpha) < 0.002f) next = target;
        if (Mathf.IsEqualApprox(next, currentAlpha)) return;

        currentAlpha = next;
        Modulate = new Color(1f, 1f, 1f, currentAlpha);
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
