using Godot;

/// <summary>Item no chão. Coleta por distância ao jogador, sem trigger de física.</summary>
public partial class Drop : Node2D
{
    /// <summary>Unidades.</summary>
    [Export] public float PickupRadius { get; set; } = 0.7f;
    /// <summary>Cura, pontos e bebidas somem depois disso; fichas nunca somem.</summary>
    [Export] public float Lifetime { get; set; } = 40f;

    Sprite2D sprite;
    AnimatedSprite2D animSprite;
    DropType type;
    float value, life;

    public override void _Ready() => sprite = GetNode<Sprite2D>("Sprite");

    /// <summary>Chamar depois de AddChild.</summary>
    public void Setup(DropType t, float v, Vector2 pos, Texture2D texture, Color color, float scale)
    {
        type = t;
        value = v;
        life = Lifetime;
        Position = pos;
        sprite.Visible = true;
        if (animSprite != null) animSprite.Visible = false;
        sprite.TextureFilter = TextureFilterEnum.Nearest;
        sprite.Texture = texture;
        Units.Fit(sprite, scale);
        sprite.Modulate = color;
    }

    /// <summary>Configura o drop usando um SpriteFrames animado (ex.: spritesheets de bebidas).</summary>
    public void SetupAnimated(DropType t, float v, Vector2 pos, SpriteFrames frames, Color color, float scale)
    {
        type = t;
        value = v;
        life = Lifetime;
        Position = pos;
        sprite.Visible = false;

        if (animSprite == null)
        {
            animSprite = GetNodeOrNull<AnimatedSprite2D>("AnimSprite");
            if (animSprite == null)
            {
                animSprite = new AnimatedSprite2D { Name = "AnimSprite" };
                AddChild(animSprite);
            }
        }

        animSprite.Visible = true;
        animSprite.TextureFilter = TextureFilterEnum.Nearest;
        animSprite.SpriteFrames = frames;
        animSprite.Modulate = color;
        var tex = frames.GetFrameTexture("idle", 0);
        if (tex != null) animSprite.Scale = Vector2.One * (Units.Px * scale / tex.GetWidth());
        animSprite.Play("idle");
    }

    public override void _Process(double delta)
    {
        if (type != DropType.Chip)
        {
            life -= (float)delta;
            if (life <= 0f) { QueueFree(); return; }
        }

        var player = PlayerController.Instance;
        if (player == null) return;
        float r = (PickupRadius + player.Radius) * Units.Px;
        if ((player.GlobalPosition - GlobalPosition).LengthSquared() > r * r) return;

        switch (type)
        {
            case DropType.Chip: GameManager.Instance.AddChips((int)value); break;
            case DropType.Heal: player.Heal(value); break;
            case DropType.Points: GameManager.Instance.AddScore((int)value); break;
            case DropType.Drink: RunState.Consume((DrinkType)(int)value); break;
        }
        Color pickupColor = type switch
        {
            DropType.Chip => GameFeel.Gold,
            DropType.Heal => new Color(0.4f, 1f, 0.55f),
            DropType.Points => GameFeel.Cyan,
            _ => GameFeel.Neon,
        };
        GameFeel.PickupBurst(this, GlobalPosition, pickupColor);
        if (type != DropType.Heal && type != DropType.Drink) AudioManager.Instance?.PlayPickup(); // cura e bebida têm som próprio
        QueueFree();
    }
}
