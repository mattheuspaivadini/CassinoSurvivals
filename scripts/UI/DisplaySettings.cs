using Godot;

/// <summary>Alterna entre tela cheia e janela e salva a escolha em user://settings.cfg.
/// Em janela, o tamanho cabe na área útil do monitor (sem cobrir a barra de tarefas).</summary>
public static class DisplaySettings
{
    const string SettingsPath = "user://settings.cfg";
    const float WindowFill = 0.85f;
    const int FallbackWidth = 1280;
    const int FallbackHeight = 720;
    const int MinWindowWidth = 640;
    const int MinWindowHeight = 360;

    static bool loaded, fullscreen = true;

    public static bool Fullscreen
    {
        get { Load(); return fullscreen; }
        set
        {
            Load();
            fullscreen = value;
            var cfg = new ConfigFile();
            cfg.Load(SettingsPath);
            cfg.SetValue("video", "fullscreen", value);
            cfg.Save(SettingsPath);
            Apply();
        }
    }

    public static void Apply()
    {
        if (DisplayServer.GetName() == "headless") return;
        if (Fullscreen)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
            return;
        }

        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        // Adia medição e ajuste para depois que o WM aplicar as decorações da janela.
        Callable.From(ApplyWindowedBounds).CallDeferred();
    }

    static void ApplyWindowedBounds()
    {
        if (DisplayServer.GetName() == "headless" || Fullscreen) return;

        int screen = DisplayServer.WindowGetCurrentScreen();
        Rect2I usable = DisplayServer.ScreenGetUsableRect(screen);
        bool hasValidUsable = usable.Size.X > 0 && usable.Size.Y > 0;
        Vector2I usableSize = hasValidUsable ? usable.Size : new Vector2I(FallbackWidth, FallbackHeight);

        Vector2I rawDecorations = DisplayServer.WindowGetSizeWithDecorations() - DisplayServer.WindowGetSize();
        Vector2I decorations = new Vector2I(Mathf.Max(0, rawDecorations.X), Mathf.Max(0, rawDecorations.Y));

        float maxWidth = Mathf.Max(MinWindowWidth, (usableSize.X - decorations.X) * WindowFill);
        float maxHeight = Mathf.Max(MinWindowHeight, (usableSize.Y - decorations.Y) * WindowFill);
        float width = Mathf.Min(maxWidth, maxHeight * 16f / 9f);
        var size = new Vector2I(
            Mathf.Max(MinWindowWidth, Mathf.RoundToInt(width)),
            Mathf.Max(MinWindowHeight, Mathf.RoundToInt(width * 9f / 16f)));

        DisplayServer.WindowSetSize(size);
        if (hasValidUsable)
        {
            Vector2I offset = (usableSize - size - decorations) / 2;
            Vector2I pos = usable.Position + new Vector2I(Mathf.Max(0, offset.X), Mathf.Max(0, offset.Y) + decorations.Y);
            DisplayServer.WindowSetPosition(pos);
        }
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        try
        {
            var cfg = new ConfigFile();
            if (cfg.Load(SettingsPath) != Error.Ok) return;
            Variant value = cfg.GetValue("video", "fullscreen", true);
            fullscreen = value.VariantType == Variant.Type.Bool ? value.AsBool() : true;
        }
        catch
        {
            fullscreen = true;
        }
    }
}
