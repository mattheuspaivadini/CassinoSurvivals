using Godot;

public static class SandboxSpawnPoints
{
    /// <summary>Ponto livre de sólidos perto do jogador, fora do alcance do ímã de coleta.</summary>
    public static Vector2 NearPlayer()
    {
        Vector2 origin = PlayerController.Instance != null && GodotObject.IsInstanceValid(PlayerController.Instance)
            ? PlayerController.Instance.GlobalPosition
            : Vector2.Zero;
        var arena = Arena.Instance;
        float dist = 4.5f * Units.Px;

        for (int attempt = 0; attempt < 16; attempt++)
        {
            float angle = GD.Randf() * Mathf.Tau;
            Vector2 candidate = origin + Vector2.FromAngle(angle) * dist;
            if (arena != null)
            {
                Rect2 inner = arena.Bounds.Grow(-1.4f * Units.Px);
                candidate = candidate.Clamp(inner.Position, inner.End);
                if (arena.IsSolid(candidate)) continue;
            }
            if ((candidate - origin).LengthSquared() >= (2.2f * Units.Px) * (2.2f * Units.Px))
                return candidate;
        }
        return arena != null ? arena.Bounds.GetCenter() : origin + new Vector2(dist, 0f);
    }
}
