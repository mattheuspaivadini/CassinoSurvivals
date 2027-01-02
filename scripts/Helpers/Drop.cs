using System.Collections.Generic;
using Godot;

/// <summary>Item no chão. Coleta por distância ao jogador com magnetismo suave, sem trigger de física.</summary>
public partial class Drop : Node2D
{
    public static readonly List<Drop> All = new List<Drop>(32);

    /// <summary>Raio de coleta imediata (unidades).</summary>
    [Export] public float PickupRadius { get; set; } = 0.7f;
    /// <summary>Raio de atração magnética suave (unidades).</summary>
    [Export] public float MagnetRadius { get; set; } = 2.8f;
    /// <summary>Velocidade inicial da atração magnética (unidades/s).</summary>
    [Export] public float MagnetMinSpeed { get; set; } = 5.5f;
    /// <summary>Velocidade máxima da atração magnética ao chegar perto (unidades/s).</summary>
    [Export] public float MagnetMaxSpeed { get; set; } = 14f;
    /// <summary>Velocidade de puxão automático de Fichas ao limpar a sala (unidades/s).</summary>
    [Export] public float ClearCollectSpeed { get; set; } = 24f;
    /// <summary>Cura, pontos e bebidas somem depois disso; fichas nunca somem.</summary>
    [Export] public float Lifetime { get; set; } = 40f;

    public DropType Type => type;
    public float Value => value;
    public bool IsForceMagnetActive => forceMagnet;

    Sprite2D sprite;
    AnimatedSprite2D animSprite;
    DropType type;
    float value, life;
    bool forceMagnet, collected;

    public override void _EnterTree() => All.Add(this);

    public override void _ExitTree() => All.Remove(this);

    public override void _Ready() => sprite = GetNode<Sprite2D>("Sprite");

    /// <summary>
    /// Regra pura de elegibilidade de coleta (#59): bloqueia drops de cura (direta ou Bebida de Cura)
    /// quando o jogador já está com HP cheio, evitando desperdício no chão.
    /// </summary>
    public static bool CanCollect(DropType dropType, float dropValue, float currentHp, float maxHp)
    {
        bool isHeal = dropType == DropType.Heal ||
            (dropType == DropType.Drink && (DrinkType)(int)dropValue == DrinkType.Heal);
        if (isHeal && maxHp > 0f && currentHp >= maxHp - 0.01f) return false;
        return true;
    }

    /// <summary>Puxa suavemente todas as Fichas restantes no chão ao limpar a fase (Horde.Cleared).</summary>
    public static int StartCollectAllChips()
    {
        int count = 0;
        for (int i = 0; i < All.Count; i++)
        {
            var d = All[i];
            if (d == null || !IsInstanceValid(d) || d.collected || d.type != DropType.Chip) continue;
            d.forceMagnet = true;
            count++;
        }
        return count;
    }

    /// <summary>
    /// Finaliza imediatamente quaisquer Fichas ainda no chão/voando antes da troca de sala,
    /// garantindo que nenhuma Ficha se perca antes do checkpoint ou Cash Out.
    /// </summary>
    public static int CollectRemainingChipsImmediate()
    {
        var pending = new List<Drop>();
        for (int i = 0; i < All.Count; i++)
        {
            var d = All[i];
            if (d != null && IsInstanceValid(d) && !d.collected && d.type == DropType.Chip)
                pending.Add(d);
        }

        int totalChips = 0;
        for (int i = 0; i < pending.Count; i++)
        {
            var d = pending[i];
            if (!IsInstanceValid(d) || d.collected) continue;
            totalChips += Mathf.Max(1, (int)d.value);
            d.Collect(PlayerController.Instance, silent: true);
        }
        return totalChips;
    }

    /// <summary>Chamar depois de AddChild.</summary>
    public void Setup(DropType t, float v, Vector2 pos, Texture2D texture, Color color, float scale)
    {
        type = t;
        value = v;
        life = Lifetime;
        forceMagnet = false;
        collected = false;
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
        forceMagnet = false;
        collected = false;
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
        if (collected) return;

        if (type != DropType.Chip)
        {
            life -= (float)delta;
            if (life <= 0f) { QueueFree(); return; }
        }

        var player = PlayerController.Instance;
        if (player == null || !IsInstanceValid(player)) return;
        if (!CanCollect(type, value, player.CurrentHp, player.MaxHp))
        {
            forceMagnet = false;
            return;
        }

        Vector2 toPlayer = player.GlobalPosition - GlobalPosition;
        float distSq = toPlayer.LengthSquared();
        float pickupR = (PickupRadius + player.Radius) * Units.Px;
        if (distSq <= pickupR * pickupR)
        {
            Collect(player);
            return;
        }

        float magnetR = (MagnetRadius + player.Radius) * Units.Px;
        if (!forceMagnet && distSq > magnetR * magnetR) return;

        float dist = Mathf.Sqrt(distSq);
        Vector2 dir = dist > 0.001f ? toPlayer / dist : Vector2.Zero;
        float speedUnits = forceMagnet
            ? ClearCollectSpeed
            : Mathf.Lerp(MagnetMaxSpeed, MagnetMinSpeed, Mathf.Clamp(dist / Mathf.Max(1f, magnetR), 0f, 1f));
        float step = speedUnits * Units.Px * (float)delta;
        if (step >= dist)
        {
            GlobalPosition = player.GlobalPosition;
            Collect(player);
            return;
        }
        GlobalPosition += dir * step;
    }

    void Collect(PlayerController player, bool silent = false)
    {
        if (collected) return;
        collected = true;

        float hpBefore = player != null && IsInstanceValid(player) ? player.CurrentHp : 0f;
        switch (type)
        {
            case DropType.Chip: GameManager.Instance?.AddChips(Mathf.Max(1, (int)value)); break;
            case DropType.Heal:
                if (player != null) player.Heal(DropManager.ComputeCommonHealAmount(player.MaxHp));
                break;
            case DropType.Points: GameManager.Instance?.AddScore((int)value); break;
            case DropType.Drink: RunState.Consume((DrinkType)(int)value); break;
            case DropType.Dollars: GameManager.Instance?.AddDollars((int)value); break;
        }
        float healed = player != null && IsInstanceValid(player) ? Mathf.Max(0f, player.CurrentHp - hpBefore) : 0f;

        if (!silent)
        {
            Color pickupColor = PickupColorFor(type, value);
            string popup = FormatPickupText(type, value, healed);
            GameFeel.PickupBurst(this, GlobalPosition, pickupColor);
            GameFeel.FloatingText(this, GlobalPosition, popup, pickupColor);
            if (type != DropType.Heal && type != DropType.Drink) AudioManager.Instance?.PlayPickup(); // cura e bebida têm som próprio
        }
        QueueFree();
    }

    static Color PickupColorFor(DropType dropType, float dropValue) => dropType switch
    {
        DropType.Chip => GameFeel.Gold,
        DropType.Heal => new Color(0.4f, 1f, 0.55f),
        DropType.Points => GameFeel.Cyan,
        DropType.Dollars => new Color(0.5f, 1f, 0.58f),
        DropType.Drink => (DrinkType)(int)dropValue switch
        {
            DrinkType.Heal => new Color(1f, 0.55f, 0.8f),
            DrinkType.Damage => new Color(1f, 0.42f, 0.25f),
            _ => new Color(0.76f, 0.52f, 1f),
        },
        _ => GameFeel.Neon,
    };

    public static string FormatPickupText(DropType dropType, float dropValue, float actualHealed) => dropType switch
    {
        DropType.Chip => Mathf.Max(1, (int)dropValue) == 1 ? "+1 FICHA" : $"+{(int)dropValue} FICHAS",
        DropType.Heal => $"+{Mathf.Max(1, Mathf.RoundToInt(actualHealed > 0f ? actualHealed : dropValue))} HP",
        DropType.Points => $"+{(int)dropValue} PTS",
        DropType.Dollars => $"+${(int)dropValue}",
        DropType.Drink => (DrinkType)(int)dropValue switch
        {
            DrinkType.Heal => actualHealed > 0f ? $"+{Mathf.RoundToInt(actualHealed)} HP" : "BEBIDA CURA!",
            DrinkType.Damage => $"BEBIDA DANO {(int)DrinkRules.Duration}s!",
            _ => $"BEBIDA VEL. {(int)DrinkRules.Duration}s!",
        },
        _ => string.Empty,
    };
}
