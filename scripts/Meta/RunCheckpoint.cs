using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

/// <summary>
/// Estado consolidado de uma run em um checkpoint de entrada de fase / Sala de Descanso (issue #54).
/// Nada do combate em andamento é salvo: o arquivo guarda apenas o último ponto seguro.
/// </summary>
public sealed class RunCheckpointData
{
    public const int CurrentVersion = 1;

    public int Version = CurrentVersion;
    public int CurrentStage = 1;
    public bool InLounge;
    public bool Hardcore;
    public int Score;
    public int Chips;
    public int RunDollars;
    public float Elapsed;
    public int RouletteUsesInRun;

    /// <summary>HP no momento do checkpoint; negativo = sem HP salvo (entra com o HP cheio).</summary>
    public float SavedHp = -1f;
    public readonly List<(string Path, int Level)> Weapons = new List<(string, int)>(2);
    public int SelectedWeapon;

    public readonly float[] Bonuses = new float[Enum.GetValues(typeof(UpgradeStat)).Length];
    public readonly List<Passive> Passives = new List<Passive>(PassiveCatalog.Count);
    public readonly float[] DrinkTimers = new float[DrinkRules.Count];
    public float PerfectBluffCooldownLeft;
    public int BloodChangeKillCount;
}

/// <summary>
/// Persistência do checkpoint da run em <c>user://run_save.cfg</c> (mesmo padrão ConfigFile da Loja Externa).
/// Save ausente, de versão antiga ou corrompido é descartado com fallback seguro (nunca derruba o jogo).
/// </summary>
public static class RunCheckpoint
{
    public const string SavePath = "user://run_save.cfg";

    public static bool Exists(string path = null) => Load(path) != null;

    public static RunCheckpointData Load(string path = null)
    {
        string file = path ?? SavePath;
        var cfg = new ConfigFile();
        if (!FileAccess.FileExists(file) || cfg.Load(file) != Error.Ok) return null;

        try
        {
            if ((int)cfg.GetValue("checkpoint", "version", 0) != RunCheckpointData.CurrentVersion)
            {
                Delete(file);
                return null;
            }

            var data = new RunCheckpointData
            {
                CurrentStage = Mathf.Clamp((int)cfg.GetValue("checkpoint", "stage", 1), 1, CampaignRules.TotalStages),
                InLounge = (bool)cfg.GetValue("checkpoint", "in_lounge", false),
                Hardcore = (bool)cfg.GetValue("checkpoint", "hardcore", false),
                Score = Math.Max(0, (int)cfg.GetValue("checkpoint", "score", 0)),
                Chips = Math.Max(0, (int)cfg.GetValue("checkpoint", "chips", 0)),
                RunDollars = Math.Max(0, (int)cfg.GetValue("checkpoint", "dollars", 0)),
                Elapsed = Math.Max(0f, (float)cfg.GetValue("checkpoint", "elapsed", 0f)),
                RouletteUsesInRun = Math.Max(0, (int)cfg.GetValue("checkpoint", "roulette_uses", 0)),
                SavedHp = (float)cfg.GetValue("checkpoint", "hp", -1f),
                SelectedWeapon = Math.Max(0, (int)cfg.GetValue("checkpoint", "selected_weapon", 0)),
                PerfectBluffCooldownLeft = Math.Max(0f, (float)cfg.GetValue("checkpoint", "perfect_bluff", 0f)),
                BloodChangeKillCount = Math.Max(0, (int)cfg.GetValue("checkpoint", "blood_kills", 0)),
            };

            string[] weaponPaths = Split((string)cfg.GetValue("weapons", "paths", string.Empty), ';');
            string[] weaponLevels = Split((string)cfg.GetValue("weapons", "levels", string.Empty), ';');
            for (int i = 0; i < weaponPaths.Length && i < weaponLevels.Length; i++)
            {
                string weaponPath = weaponPaths[i].Trim();
                if (!int.TryParse(weaponLevels[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int level)) continue;
                if (weaponPath.Length == 0) continue;
                data.Weapons.Add((weaponPath, Mathf.Clamp(level, 1, WeaponInstance.MaxLevel)));
            }

            ReadFloatArray((string)cfg.GetValue("run", "bonuses", string.Empty), data.Bonuses);
            ReadFloatArray((string)cfg.GetValue("run", "drinks", string.Empty), data.DrinkTimers);

            string[] passives = Split((string)cfg.GetValue("run", "passives", string.Empty), ',');
            foreach (string entry in passives)
            {
                if (!int.TryParse(entry, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) continue;
                if (Enum.IsDefined(typeof(Passive), value)) data.Passives.Add((Passive)value);
            }

            return data;
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RunCheckpoint] Save inválido descartado: {e.Message}");
            Delete(file);
            return null;
        }
    }

    public static bool Save(RunCheckpointData data, string path = null)
    {
        if (data == null) return false;
        string file = path ?? SavePath;

        try
        {
            var cfg = new ConfigFile();
            cfg.SetValue("checkpoint", "version", RunCheckpointData.CurrentVersion);
            cfg.SetValue("checkpoint", "stage", Mathf.Clamp(data.CurrentStage, 1, CampaignRules.TotalStages));
            cfg.SetValue("checkpoint", "in_lounge", data.InLounge);
            cfg.SetValue("checkpoint", "hardcore", data.Hardcore);
            cfg.SetValue("checkpoint", "score", Math.Max(0, data.Score));
            cfg.SetValue("checkpoint", "chips", Math.Max(0, data.Chips));
            cfg.SetValue("checkpoint", "dollars", Math.Max(0, data.RunDollars));
            cfg.SetValue("checkpoint", "elapsed", Math.Max(0f, data.Elapsed));
            cfg.SetValue("checkpoint", "roulette_uses", Math.Max(0, data.RouletteUsesInRun));
            cfg.SetValue("checkpoint", "hp", data.SavedHp);
            cfg.SetValue("checkpoint", "selected_weapon", Math.Max(0, data.SelectedWeapon));
            cfg.SetValue("checkpoint", "perfect_bluff", Math.Max(0f, data.PerfectBluffCooldownLeft));
            cfg.SetValue("checkpoint", "blood_kills", Math.Max(0, data.BloodChangeKillCount));

            var paths = new List<string>(data.Weapons.Count);
            var levels = new List<string>(data.Weapons.Count);
            foreach (var (weaponPath, level) in data.Weapons)
            {
                if (string.IsNullOrEmpty(weaponPath)) continue;
                paths.Add(weaponPath.Replace(";", string.Empty).Replace("|", string.Empty));
                levels.Add(Mathf.Clamp(level, 1, WeaponInstance.MaxLevel).ToString(CultureInfo.InvariantCulture));
            }
            cfg.SetValue("weapons", "paths", string.Join(";", paths));
            cfg.SetValue("weapons", "levels", string.Join(";", levels));

            var bonuses = new string[data.Bonuses.Length];
            for (int i = 0; i < data.Bonuses.Length; i++)
                bonuses[i] = data.Bonuses[i].ToString("R", CultureInfo.InvariantCulture);
            cfg.SetValue("run", "bonuses", string.Join(",", bonuses));

            var passives = new List<string>(data.Passives.Count);
            foreach (var passive in data.Passives) passives.Add(((int)passive).ToString(CultureInfo.InvariantCulture));
            cfg.SetValue("run", "passives", string.Join(",", passives));

            var drinks = new string[data.DrinkTimers.Length];
            for (int i = 0; i < data.DrinkTimers.Length; i++)
                drinks[i] = Math.Max(0f, data.DrinkTimers[i]).ToString("R", CultureInfo.InvariantCulture);
            cfg.SetValue("run", "drinks", string.Join(",", drinks));

            return cfg.Save(file) == Error.Ok;
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RunCheckpoint] Falha ao salvar checkpoint: {e.Message}");
            return false;
        }
    }

    public static void Delete(string path = null)
    {
        string file = path ?? SavePath;
        if (FileAccess.FileExists(file)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(file));
    }

    static string[] Split(string value, char separator) =>
        string.IsNullOrEmpty(value) ? Array.Empty<string>() : value.Split(separator);

    static void ReadFloatArray(string value, float[] target)
    {
        string[] parts = Split(value, ',');
        for (int i = 0; i < parts.Length && i < target.Length; i++)
        {
            if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                target[i] = parsed;
        }
    }
}
