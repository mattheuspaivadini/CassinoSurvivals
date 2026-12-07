using Godot;

/// <summary>Passos do minitutorial inicial guiado (issue #60): dicas leves e não-bloqueantes na 1ª run.</summary>
public enum OnboardingStep
{
    None,
    CombatBasics,
    FirstChip,
    RoomCleared,
    LoungeStations,
}

/// <summary>
/// Estado e persistência do minitutorial inicial (user://settings.cfg, seção [onboarding]).
/// Desativado automaticamente no Sandbox, no Modo Hardcore e após o jogador concluir a 1ª Sala de Descanso.
/// </summary>
public static class OnboardingGuide
{
    const string SettingsPath = "user://settings.cfg";
    const string Section = "onboarding";
    const string CompletedKey = "completed";

    static bool loaded, completed;

    public static bool Completed
    {
        get { Load(); return completed; }
        set
        {
            Load();
            completed = value;
            SaveCompleted(SettingsPath, value);
        }
    }

    /// <summary>True quando o minitutorial deve guiar o jogador nesta run.</summary>
    public static bool ShouldRun(bool isCompleted, bool campaignActive, bool enemySandboxActive, bool hardcore) =>
        !isCompleted && campaignActive && !enemySandboxActive && !hardcore;

    /// <summary>True quando a Fase 0 (Tutorial jogável) deve iniciar antes da Fase 1 na 1ª partida normal.</summary>
    public static bool ShouldStartTutorialPhase(bool isCompleted, bool hardcore) =>
        !isCompleted && !hardcore;

    public static bool IsActiveFor(GameManager gm) =>
        gm != null && ShouldRun(Completed, gm.CampaignActive, gm.EnemySandboxActive, gm.IsHardcoreMode);

    public static void MarkCompleted()
    {
        if (!Completed) Completed = true;
    }

    public static void ResetForNextRun() => Completed = false;

    /// <summary>Relê a configuração do disco (usado pelos testes automatizados).</summary>
    public static void ReloadFromDisk()
    {
        loaded = false;
        completed = false;
        Load();
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        completed = LoadCompleted(SettingsPath, false);
    }

    public static bool LoadCompleted(string path, bool fallback)
    {
        var cfg = new ConfigFile();
        if (cfg.Load(path) != Error.Ok) return fallback;
        Variant value = cfg.GetValue(Section, CompletedKey, fallback);
        return value.VariantType == Variant.Type.Bool ? value.AsBool() : fallback;
    }

    public static bool SaveCompleted(string path, bool value)
    {
        var cfg = new ConfigFile();
        cfg.Load(path); // preserva áudio, screen shake e tela cheia
        cfg.SetValue(Section, CompletedKey, value);
        return cfg.Save(path) == Error.Ok;
    }

    public static (string Title, string Body) HintFor(OnboardingStep step, int chips) => step switch
    {
        OnboardingStep.CombatBasics => (
            "DICA 1/4 · CONTROLES DE COMBATE",
            "Mova com [WASD] · [Espaço] dá Dash · [T] troca Mira Auto/Manual · [R] recarrega · [Tab] vê sua Build."
        ),
        OnboardingStep.FirstChip => (
            "DICA 2/4 · FICHAS DE CASSINO",
            "Você coletou uma Ficha! Elites Dourados e Bosses soltam Fichas para gastar na Sala de Descanso."
        ),
        OnboardingStep.RoomCleared => (
            "DICA 3/4 · SAÍDA LIBERADA",
            "Fase limpa! Atravesse a porta superior para entrar na Sala de Descanso e evoluir sua build."
        ),
        OnboardingStep.LoungeStations => (
            "DICA 4/4 · SALA DE DESCANSO",
            chips >= 2
                ? $"Você tem {chips} Fichas! Chegue perto de uma estação e aperte [E] (Bar/Melhorias: 1 · Armas: 2 · Roleta: 4–5)."
                : "Chegue perto do Bar ou Caça-níquel de Melhorias (1 Ficha) e aperte [E] — ou guarde a Ficha para a próxima sala!"
        ),
        _ => (string.Empty, string.Empty),
    };
}
