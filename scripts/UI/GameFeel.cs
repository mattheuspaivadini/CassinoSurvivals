using Godot;

/// <summary>
/// "Game feel" neon (issue #31): tremida de tela opcional e explosões de partículas.
/// A tremida pode ser desligada nas Configurações/Pausa e a escolha fica salva em user://settings.cfg.
/// </summary>
public static class GameFeel
{
    const string SettingsPath = "user://settings.cfg";
    const string ShakeSection = "video";
    const string ShakeKey = "screen_shake";

    public static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
    public static readonly Color Neon = new Color(1f, 0.3f, 0.85f);
    public static readonly Color Cyan = new Color(0.35f, 0.95f, 1f);

    static bool loaded, shakeEnabled = true;
    static Tween shakeTween;
    static Texture2D particleTexture;

    public static bool ShakeEnabled
    {
        get { Load(); return shakeEnabled; }
        set
        {
            Load();
            shakeEnabled = value;
            SaveShakeSetting(SettingsPath, value);
            // Desligar no meio de uma tremida precisa parar o efeito na hora.
            if (!value) StopShake();
        }
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        shakeEnabled = LoadShakeSetting(SettingsPath, true);
    }

    /// <summary>Relê a configuração do disco (usado pelos testes automatizados).</summary>
    public static void ReloadFromDisk()
    {
        loaded = false;
        shakeEnabled = true;
        Load();
    }

    /// <summary>Lê a opção de screen shake de um arquivo de configuração, com fallback seguro.</summary>
    public static bool LoadShakeSetting(string path, bool fallback)
    {
        var cfg = new ConfigFile();
        if (cfg.Load(path) != Error.Ok) return fallback;
        Variant value = cfg.GetValue(ShakeSection, ShakeKey, fallback);
        return value.VariantType == Variant.Type.Bool ? value.AsBool() : fallback;
    }

    /// <summary>Grava a opção de screen shake preservando as demais chaves do arquivo.</summary>
    public static bool SaveShakeSetting(string path, bool value)
    {
        var cfg = new ConfigFile();
        cfg.Load(path);
        cfg.SetValue(ShakeSection, ShakeKey, value);
        return cfg.Save(path) == Error.Ok;
    }

    /// <summary>Treme a câmera do jogador por <paramref name="seconds"/>, com força em pixels.</summary>
    public static void Shake(float strengthPx, float seconds)
    {
        if (!ShakeEnabled) return;
        var player = PlayerController.Instance;
        if (player == null || !GodotObject.IsInstanceValid(player)) return;
        var cam = player.GetNodeOrNull<Camera2D>("Camera");
        if (cam == null) return;

        if (shakeTween != null && shakeTween.IsValid()) shakeTween.Kill();
        shakeTween = cam.CreateTween();
        int steps = Mathf.Max(2, Mathf.RoundToInt(seconds / 0.04f));
        for (int i = 0; i < steps; i++)
        {
            float falloff = 1f - (float)i / steps;
            var offset = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)) * strengthPx * falloff;
            shakeTween.TweenProperty(cam, "offset", offset, seconds / steps);
        }
        shakeTween.TweenProperty(cam, "offset", Vector2.Zero, 0.04f);
    }

    static void StopShake()
    {
        if (shakeTween != null && shakeTween.IsValid()) shakeTween.Kill();
        shakeTween = null;
        var player = PlayerController.Instance;
        if (player == null || !GodotObject.IsInstanceValid(player)) return;
        var cam = player.GetNodeOrNull<Camera2D>("Camera");
        if (cam != null) cam.Offset = Vector2.Zero;
    }

    /// <summary>Explosão de partículas que se apaga sozinha. Em UI, passe um nó de CanvasLayer como pai.</summary>
    public static void Burst(Node parent, Vector2 position, Color color, int amount = 24, float speed = 260f, float lifetime = 0.7f, float size = 10f)
    {
        if (parent == null || !GodotObject.IsInstanceValid(parent)) return;
        var p = new CpuParticles2D
        {
            Position = position,
            Emitting = false,
            OneShot = true,
            Explosiveness = 0.95f,
            Amount = Mathf.Clamp(amount, 1, 256),
            Lifetime = lifetime,
            Direction = Vector2.Up,
            Spread = 180f,
            Gravity = new Vector2(0f, 420f),
            InitialVelocityMin = speed * 0.45f,
            InitialVelocityMax = speed,
            ScaleAmountMin = size * 0.06f,
            ScaleAmountMax = size * 0.12f,
            Color = color,
            ColorRamp = Fade(color),
            Texture = ParticleTexture(),
            ProcessMode = Node.ProcessModeEnum.Always, // aparece também nos modais (jogo pausado)
            ZIndex = 10,
        };
        parent.AddChild(p);
        p.Emitting = true;
        p.Finished += p.QueueFree;
    }

    /// <summary>Explosão no mundo (morte de Dourado/boss, golpes de área).</summary>
    public static void WorldBurst(Node context, Vector2 globalPos, Color color, int amount = 24, float speed = 260f)
    {
        var root = context?.GetTree()?.CurrentScene;
        if (root is Node2D) Burst(root, globalPos, color, amount, speed);
    }

    /// <summary>Estouro neon do Crítico 777: faíscas douradas, magenta e ciano + anel curto.</summary>
    public static void CritBurst(Node context, Vector2 globalPos)
    {
        WorldBurst(context, globalPos, Gold, 18, 330f);
        WorldBurst(context, globalPos, Neon, 12, 260f);
        WorldBurst(context, globalPos, Cyan, 8, 210f);
        PulseRing(context, globalPos, 46f, Gold, 0.2f);
    }

    /// <summary>Faísca curta de coleta para fichas, cura, pontos e bebidas.</summary>
    public static void PickupBurst(Node context, Vector2 globalPos, Color color)
    {
        WorldBurst(context, globalPos, color, 8, 150f);
    }

    /// <summary>Texto flutuante curto no mundo para feedbacks de coleta (+1 FICHA, +35 HP, bebidas).</summary>
    public static void FloatingText(Node context, Vector2 globalPos, string text, Color color, int fontSize = 18)
    {
        if (string.IsNullOrEmpty(text)) return;
        var root = context?.GetTree()?.CurrentScene;
        if (root is not Node2D) return;

        float jitterX = (float)GD.RandRange(-16.0, 16.0);
        float jitterY = (float)GD.RandRange(-8.0, 6.0);
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = globalPos + new Vector2(-110f + jitterX, -32f + jitterY),
            Size = new Vector2(220f, 32f),
            ZIndex = 25,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 5);
        label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.75f));
        label.AddThemeConstantOverride("shadow_offset_x", 2);
        label.AddThemeConstantOverride("shadow_offset_y", 2);
        root.AddChild(label);

        var t = label.CreateTween();
        t.SetParallel(true);
        t.SetEase(Tween.EaseType.Out);
        t.SetTrans(Tween.TransitionType.Quad);
        t.TweenProperty(label, "position:y", label.Position.Y - 36f, 0.65f);
        t.TweenProperty(label, "modulate:a", 0f, 0.65f);
        t.Chain().TweenCallback(Callable.From(label.QueueFree));
    }

    /// <summary>Anel expansivo rápido no mundo (Efeito Dominó e Virar a Mesa).</summary>
    public static void PulseRing(Node context, Vector2 globalPos, float radiusPx, Color color, float duration = 0.26f)
    {
        var root = context?.GetTree()?.CurrentScene;
        if (root is not Node2D) return;
        var ring = new ShockwaveRing();
        root.AddChild(ring);
        ring.Setup(globalPos, radiusPx, color, duration);
    }

    static Gradient Fade(Color c)
    {
        var g = new Gradient();
        g.SetColor(0, new Color(1f, 1f, 1f, 1f));
        g.AddPoint(0.25f, c);
        g.SetColor(g.GetPointCount() - 1, new Color(c, 0f));
        return g;
    }

    /// <summary>Libera caches estáticos de recursos do GameFeel ao encerrar o jogo.</summary>
    public static void ClearTextureCache()
    {
        if (shakeTween != null && shakeTween.IsValid()) shakeTween.Kill();
        shakeTween = null;
        particleTexture = null;
    }

    /// <summary>Textura radial suave compartilhada pelas partículas neon (evita quadradinhos duros).</summary>
    static Texture2D ParticleTexture()
    {
        if (particleTexture != null) return particleTexture;
        var gradient = new Gradient
        {
            Offsets = new[] { 0f, 0.45f, 1f },
            Colors = new[]
            {
                new Color(1f, 1f, 1f, 1f),
                new Color(1f, 1f, 1f, 0.75f),
                new Color(1f, 1f, 1f, 0f),
            },
        };
        particleTexture = new GradientTexture2D
        {
            Gradient = gradient,
            Width = 16,
            Height = 16,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0f),
        };
        return particleTexture;
    }

    /// <summary>Clarão rápido na tela inteira (jackpots). <paramref name="layer"/> é o CanvasLayer do modal.</summary>
    public static void Flash(Node layer, Color color, float seconds = 0.35f)
    {
        if (layer == null || !GodotObject.IsInstanceValid(layer)) return;
        var rect = new ColorRect { Color = new Color(color, 0.45f), MouseFilter = Control.MouseFilterEnum.Ignore, ProcessMode = Node.ProcessModeEnum.Always };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
        var t = rect.CreateTween();
        t.TweenProperty(rect, "modulate:a", 0f, seconds);
        t.TweenCallback(Callable.From(rect.QueueFree));
    }
}

/// <summary>Onda circular expansiva de curta duração usada por Efeito Dominó e Virar a Mesa.</summary>
public partial class ShockwaveRing : Node2D
{
    float maxRadius, duration, elapsed;
    Color color;

    public void Setup(Vector2 pos, float radiusPx, Color c, float seconds)
    {
        GlobalPosition = pos;
        maxRadius = Mathf.Max(8f, radiusPx);
        color = c;
        duration = Mathf.Max(0.05f, seconds);
        ZIndex = 8;
    }

    public override void _Process(double delta)
    {
        elapsed += (float)delta;
        if (elapsed >= duration) { QueueFree(); return; }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float t = Mathf.Clamp(elapsed / duration, 0f, 1f);
        float r = Mathf.Lerp(maxRadius * 0.2f, maxRadius, 1f - (1f - t) * (1f - t));
        float a = 1f - t;
        DrawCircle(Vector2.Zero, r, new Color(color, 0.16f * a));
        DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 36, new Color(color, 0.9f * a), Mathf.Lerp(5f, 1.5f, t));
    }
}
