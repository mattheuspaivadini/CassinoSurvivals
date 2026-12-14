using System;
using Godot;

/// <summary>
/// Opção de Modo Desenvolvedor nas Configurações (salva em user://settings.cfg).
/// Desativado por padrão; quando ativo, libera o botão do Modo Sandbox no Menu Principal.
/// </summary>
public static class DeveloperSettings
{
    const string SettingsPath = "user://settings.cfg";
    const string Section = "developer";
    const string EnabledKey = "enabled";

    static bool loaded;
    static bool enabled;

    /// <summary>Impede gravação em user://settings.cfg durante --selfcheck.</summary>
    public static bool SuppressDefaultDiskSave { get; set; }

    /// <summary>Disparado quando o Modo Desenvolvedor muda de estado.</summary>
    public static event Action<bool> Changed;

    public static bool Enabled
    {
        get { Load(); return enabled; }
        set
        {
            Load();
            if (enabled == value) return;
            enabled = value;
            if (!SuppressDefaultDiskSave)
                SaveEnabled(SettingsPath, value);
            Changed?.Invoke(enabled);
        }
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        enabled = LoadEnabled(SettingsPath, false);
    }

    /// <summary>Zera o estado em memória e impede leitura do arquivo real (usado pelo SelfCheck).</summary>
    public static void ResetMemoryForTest()
    {
        enabled = false;
        loaded = true;
    }

    /// <summary>Carrega o estado de um arquivo específico (usado pelo SelfCheck); caminho inexistente permanece false.</summary>
    public static void LoadForTest(string path)
    {
        loaded = true;
        enabled = string.IsNullOrEmpty(path) ? false : LoadEnabled(path, false);
    }

    /// <summary>Relê a configuração do disco (usado pelos testes automatizados).</summary>
    public static void ReloadFromDisk()
    {
        bool previous = enabled;
        bool wasLoaded = loaded;
        loaded = false;
        enabled = false;
        Load();
        if (wasLoaded && enabled != previous)
            Changed?.Invoke(enabled);
    }

    /// <summary>Lê a opção de Modo Desenvolvedor de um arquivo de configuração, com fallback seguro.</summary>
    public static bool LoadEnabled(string path, bool fallback)
    {
        try
        {
            var cfg = new ConfigFile();
            if (cfg.Load(path) != Error.Ok) return fallback;
            Variant value = cfg.GetValue(Section, EnabledKey, fallback);
            return value.VariantType == Variant.Type.Bool ? value.AsBool() : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    /// <summary>Grava a opção de Modo Desenvolvedor preservando as demais chaves do arquivo.</summary>
    public static bool SaveEnabled(string path, bool value)
    {
        try
        {
            var cfg = new ConfigFile();
            cfg.Load(path);
            cfg.SetValue(Section, EnabledKey, value);
            return cfg.Save(path) == Error.Ok;
        }
        catch
        {
            return false;
        }
    }
}
