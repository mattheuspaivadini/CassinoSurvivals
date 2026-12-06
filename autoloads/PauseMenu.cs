using Godot;

/// <summary>
/// Menu de pausa no ESC (autoload, vale em qualquer cena): volumes Geral/Música/Efeitos, continuar
/// e reiniciar. Não abre por cima do caça-níquel nem da tela final.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    Control root;
    bool open;
    Label hardcoreTag;
    Label mainMenuHint;
    CheckButton shakeToggle;

    public override void _Ready()
    {
        Layer = 30;
        ProcessMode = ProcessModeEnum.Always;
        DisplaySettings.Apply();
        Build();
        root.Visible = false;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        var gm = GameManager.Instance;
        if (open) Close();
        else if (gm.State == GameState.Playing) Open();
        else return; // pausado por outra tela (caça-níquel) ou fim de jogo
        GetViewport().SetInputAsHandled();
    }

    void Open()
    {
        open = true;
        var gm = GameManager.Instance;
        hardcoreTag.Visible = gm?.IsHardcoreMode == true;
        shakeToggle?.SetPressedNoSignal(GameFeel.ShakeEnabled); // reflete o que está salvo em disco
        if (mainMenuHint != null)
        {
            string hint = MainMenuCheckpointHint(gm?.CampaignActive == true, gm?.InLounge == true, gm?.EnemySandboxActive == true);
            mainMenuHint.Text = hint;
            mainMenuHint.Visible = !string.IsNullOrEmpty(hint);
        }
        root.Visible = true;
        gm.SetPaused(true);
    }

    /// <summary>Texto de apoio sob MENU PRINCIPAL coerente com a regra de checkpoint (#55).</summary>
    public static string MainMenuCheckpointHint(bool campaignActive, bool inLounge, bool sandboxActive)
    {
        if (sandboxActive || !campaignActive) return string.Empty;
        return inLounge
            ? "Progresso da Sala de Descanso salvo; use CONTINUAR ao voltar."
            : "Descarta a fase atual; CONTINUAR retoma do início da fase.";
    }

    void Close()
    {
        open = false;
        root.Visible = false;
        GameManager.Instance.SetPaused(false);
    }

    void Build()
    {
        root = new ColorRect { Color = new Color(0.03f, 0.01f, 0.06f, 0.88f), MouseFilter = Control.MouseFilterEnum.Stop };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        var box = new VBoxContainer();
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.OffsetLeft = -350f;
        box.OffsetRight = 350f;
        box.OffsetTop = -325f;
        box.OffsetBottom = 325f;
        box.AddThemeConstantOverride("separation", 16);
        root.AddChild(box);

        var title = new Label { Text = "PAUSADO", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 64);
        title.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.15f));
        box.AddChild(title);

        hardcoreTag = new Label { Text = "MODO HARDCORE", HorizontalAlignment = HorizontalAlignment.Center };
        hardcoreTag.AddThemeFontSizeOverride("font_size", 22);
        hardcoreTag.AddThemeColorOverride("font_color", new Color(1f, 0.35f, 0.4f));
        hardcoreTag.Visible = false;
        box.AddChild(hardcoreTag);

        AddVolumeRow(box, "Geral", "Master");
        AddVolumeRow(box, "Música", AudioManager.MusicBus);
        AddVolumeRow(box, "Efeitos", AudioManager.SfxBus);
        shakeToggle = AddShakeToggle(box);
        AddFullscreenToggle(box);

        box.AddChild(MakeButton("CONTINUAR  (ESC)", Close));
        box.AddChild(MakeButton("REINICIAR", () =>
        {
            open = false;
            root.Visible = false;
            GameManager.Instance.Restart();
        }));
        box.AddChild(MakeButton("MENU PRINCIPAL", () =>
        {
            open = false;
            root.Visible = false;
            GameManager.Instance.GoToMainMenu();
        }));
        mainMenuHint = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Visible = false,
        };
        mainMenuHint.AddThemeFontSizeOverride("font_size", 18);
        mainMenuHint.AddThemeColorOverride("font_color", new Color(0.82f, 0.76f, 0.92f));
        box.AddChild(mainMenuHint);
    }

    /// <summary>Liga/desliga a tremida de tela (salvo em user://settings.cfg). Também usado no Menu Principal.</summary>
    public static CheckButton AddShakeToggle(Container parent)
    {
        var toggle = new CheckButton { Text = "Tremer a tela", ButtonPressed = GameFeel.ShakeEnabled, FocusMode = Control.FocusModeEnum.None };
        toggle.AddThemeFontSizeOverride("font_size", 30);
        toggle.Toggled += on => GameFeel.ShakeEnabled = on;
        parent.AddChild(toggle);

        var hint = new Label { Text = "Impactos, explosões, 777 e jackpots.", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        hint.AddThemeFontSizeOverride("font_size", 16);
        hint.AddThemeColorOverride("font_color", new Color(0.72f, 0.66f, 0.82f));
        parent.AddChild(hint);
        return toggle;
    }

    public static void AddFullscreenToggle(Container parent)
    {
        var toggle = new CheckButton { Text = "Tela cheia", ButtonPressed = DisplaySettings.Fullscreen, FocusMode = Control.FocusModeEnum.None };
        toggle.AddThemeFontSizeOverride("font_size", 30);
        toggle.Toggled += on => DisplaySettings.Fullscreen = on;
        parent.AddChild(toggle);
    }

    /// <summary>Linha de volume (rótulo, slider 0–100% e valor). Também usada nas Configurações do Menu Principal.</summary>
    public static void AddVolumeRow(Container parent, string label, string bus)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        parent.AddChild(row);

        var name = new Label { Text = label, CustomMinimumSize = new Vector2(150f, 0f) };
        name.AddThemeFontSizeOverride("font_size", 30);
        row.AddChild(name);

        var slider = new HSlider
        {
            MinValue = 0, MaxValue = 100, Step = 5,
            Value = Mathf.Round(AudioManager.GetVolume(bus) * 100f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(0f, 32f),
            FocusMode = Control.FocusModeEnum.None,
        };
        row.AddChild(slider);

        var value = new Label { Text = $"{slider.Value}%", CustomMinimumSize = new Vector2(90f, 0f), HorizontalAlignment = HorizontalAlignment.Right };
        value.AddThemeFontSizeOverride("font_size", 30);
        row.AddChild(value);

        slider.ValueChanged += v =>
        {
            AudioManager.SetVolume(bus, (float)v / 100f);
            value.Text = $"{v}%";
        };
    }

    static Button MakeButton(string text, System.Action onPressed)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0f, 60f), FocusMode = Control.FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", 30);
        b.Pressed += onPressed;
        return b;
    }
}
