using Godot;

/// <summary>Desenha por cima da sala os sólidos da Colisão Única e os raios de acerto usados pelo combate.
/// Existe só no Sandbox, enquanto a opção HITBOXES da aba DEV está ligada.</summary>
public partial class SandboxHitboxOverlay : Node2D
{
    const string NodeName = "SandboxHitboxOverlay";

    static readonly Color SolidColor = new Color(1f, 0.85f, 0.2f);
    static readonly Color PhysicsColor = new Color(1f, 1f, 1f);
    static readonly Color PlayerColor = new Color(0.3f, 0.95f, 1f);
    static readonly Color EnemyColor = new Color(1f, 0.35f, 0.35f);
    static readonly Color HostileColor = new Color(1f, 0.6f, 0.2f);
    static readonly Color AllyColor = new Color(0.45f, 1f, 0.55f);
    static readonly Color HazardColor = new Color(0.85f, 0.5f, 1f);

    public static readonly (string Label, Color Color)[] Legend =
    {
        ("Sólidos da Colisão Única", SolidColor),
        ("Forma física do sólido", PhysicsColor),
        ("Jogador", PlayerColor),
        ("Inimigos", EnemyColor),
        ("Projéteis e poças inimigas", HostileColor),
        ("Projéteis e poças do jogador", AllyColor),
        ("Hazards", HazardColor),
    };

    /// <summary>Cria ou remove o overlay da sala conforme a opção atual do Sandbox.</summary>
    public static void Sync(Node scene)
    {
        if (scene == null) return;
        var existing = scene.GetNodeOrNull<SandboxHitboxOverlay>(NodeName);
        bool wanted = GameManager.Instance?.IsSandboxHitboxOverlayOn == true;
        if (existing != null) existing.Visible = wanted;
        else if (wanted)
            scene.CallDeferred(Node.MethodName.AddChild, new SandboxHitboxOverlay { Name = NodeName, ZIndex = 200 });
    }

    public override void _Process(double delta)
    {
        if (Visible) QueueRedraw();
    }

    public override void _Draw()
    {
        DrawSolids();
        DrawActors();
        DrawSceneHitboxes();
        DrawHazards();
    }

    void DrawSolids()
    {
        var arena = Arena.Instance;
        if (arena == null) return;
        DrawRect(arena.Bounds, SolidColor, filled: false, width: 3f);
        foreach (var solid in arena.Solids)
        {
            DrawRect(solid, new Color(SolidColor, 0.22f));
            DrawRect(solid, SolidColor, filled: false, width: 2f);
        }
        foreach (Node body in GetTree().GetNodesInGroup("solid"))
            foreach (Node child in body.GetChildren())
                if (child is CollisionShape2D { Disabled: false, Shape: RectangleShape2D rect } shape)
                    DrawRect(new Rect2(shape.GlobalPosition - rect.Size / 2f, rect.Size).Grow(-3f), PhysicsColor, filled: false, width: 1f);
    }

    void DrawActors()
    {
        var player = PlayerController.Instance;
        if (player != null && IsInstanceValid(player)) DrawHitCircle(player.GlobalPosition, player.RadiusPx, PlayerColor);
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;
        foreach (var enemy in spawner.Active)
            if (IsInstanceValid(enemy)) DrawHitCircle(enemy.GlobalPosition, enemy.Radius, EnemyColor);
    }

    void DrawSceneHitboxes()
    {
        foreach (Node child in GetParent().GetChildren())
        {
            switch (child)
            {
                case EnemyProjectile shot: DrawHitCircle(shot.GlobalPosition, shot.RadiusPx, HostileColor); break;
                case ChampagnePuddle puddle: DrawHitCircle(puddle.GlobalPosition, puddle.RadiusPx, HostileColor); break;
                case Projectile shot: DrawHitCircle(shot.GlobalPosition, shot.RadiusPx, AllyColor); break;
                case LobProjectile lob: DrawHitCircle(lob.GlobalPosition, LobProjectile.ProjectileRadiusPx, AllyColor); break;
                case AllyPuddle puddle: DrawHitCircle(puddle.GlobalPosition, puddle.RadiusUnits * Units.Px, AllyColor); break;
                case Mine mine: DrawHitCircle(mine.GlobalPosition, mine.TriggerRadiusPx, AllyColor); break;
            }
        }
    }

    void DrawHazards()
    {
        foreach (var slot in UnstableSlot.ActiveSlots)
            if (IsInstanceValid(slot)) DrawHitCircle(slot.GlobalPosition, UnstableSlot.HitRadiusPx, HazardColor);
        foreach (var zone in RouletteZone.ActiveZones)
            if (IsInstanceValid(zone)) DrawHitCircle(zone.GlobalPosition, RouletteZone.RadiusUnits * Units.Px, HazardColor);
        foreach (var light in VipSpotlight.ActiveSpotlights)
            if (IsInstanceValid(light)) DrawHitCircle(light.GlobalPosition, VipSpotlight.RadiusUnits * Units.Px, HazardColor);
    }

    void DrawHitCircle(Vector2 center, float radiusPx, Color color)
    {
        if (radiusPx <= 0f) return;
        DrawCircle(center, radiusPx, new Color(color, 0.18f));
        DrawArc(center, radiusPx, 0f, Mathf.Tau, 32, color, 2f);
    }
}
