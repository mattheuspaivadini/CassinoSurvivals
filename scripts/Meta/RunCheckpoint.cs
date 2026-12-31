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
    /// <summary>ID do personagem selecionado na run; fallback "dicehead" para saves antigos sem o campo.</summary>
    public string CharacterId = "dicehead";
    public int Score;
    public int Chips;
    public int RunDollars;
    public float Elapsed;
    public int RouletteUsesInRun;
    /// <summary>Usos da Roleta na Sala de Descanso atual (preserva o limite de 1/sala após recarregar).</summary>
    public int RouletteUsesInRoom;

    /// <summary>HP no momento do checkpoint; negativo = sem HP salvo (entra com o HP cheio).</summary>
    public float SavedHp = -1f;
    public readonly List<(string Path, int Level)> Weapons = new List<(string, int)>(2);
    public readonly List<WeaponEvolutionId> WeaponEvolutions = new List<WeaponEvolutionId>(2);
    public int SelectedWeapon;

    public WeaponEvolutionId GetWeaponEvolution(int index) =>
        index >= 0 && index < WeaponEvolutions.Count ? WeaponEvolutions[index] : WeaponEvolutionId.None;

    public readonly float[] Bonuses = new float[Enum.GetValues(typeof(UpgradeStat)).Length];
    public readonly float[] SlotBonuses = new float[2 * UpgradeRoll.StatsPerTarget];
    public readonly List<Passive> Passives = new List<Passive>(PassiveCatalog.Count);
    public readonly float[] DrinkTimers = new float[DrinkRules.Count];
    public readonly bool[] StoredDrinks = new bool[DrinkRules.Count];
    public float PerfectBluffCooldownLeft;
    public int BloodChangeKillCount;
    public bool ReviveUsed;
    public int CommonKills;
    public int GoldenKills;
    public int BossKills;
    /// <summary>Contadores efêmeros da run para conquistas (#130: Clientes Satisfeitos e Reciclagem).</summary>
    public int RunDrinksUsed;
    public int RunRecycleCount;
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
        if (!FileAccess.FileExists(file)) return null;

        var cfg = new ConfigFile();
        if (cfg.Load(file) != Error.Ok)
        {
            GD.PushWarning($"[RunCheckpoint] Save corrompido descartado: {file}");
            Delete(file);
            return null;
        }

        try
        {
            if ((int)cfg.GetValue("checkpoint", "version", 0) != RunCheckpointData.CurrentVersion)
            {
                Delete(file);
                return null;
            }

            int stage = Mathf.Clamp((int)cfg.GetValue("checkpoint", "stage", 1), 1, CampaignRules.TotalStages);
            bool inLounge = stage < CampaignRules.TotalStages && (bool)cfg.GetValue("checkpoint", "in_lounge", false);

            var data = new RunCheckpointData
            {
                CurrentStage = stage,
                InLounge = inLounge,
                Hardcore = (bool)cfg.GetValue("checkpoint", "hardcore", false),
                Score = Math.Max(0, (int)cfg.GetValue("checkpoint", "score", 0)),
                Chips = Math.Max(0, (int)cfg.GetValue("checkpoint", "chips", 0)),
                RunDollars = Math.Max(0, (int)cfg.GetValue("checkpoint", "dollars", 0)),
                Elapsed = SanitizeFloat((float)cfg.GetValue("checkpoint", "elapsed", 0f)),
                RouletteUsesInRun = Math.Max(0, (int)cfg.GetValue("checkpoint", "roulette_uses", 0)),
                RouletteUsesInRoom = inLounge ? Math.Max(0, (int)cfg.GetValue("checkpoint", "roulette_uses_in_room", 0)) : 0,
                SavedHp = SanitizeFloat((float)cfg.GetValue("checkpoint", "hp", -1f), -1f, allowNegative: true),
                SelectedWeapon = Math.Max(0, (int)cfg.GetValue("checkpoint", "selected_weapon", 0)),
                PerfectBluffCooldownLeft = SanitizeFloat((float)cfg.GetValue("checkpoint", "perfect_bluff", 0f)),
                BloodChangeKillCount = Math.Max(0, (int)cfg.GetValue("checkpoint", "blood_kills", 0)),
                ReviveUsed = (bool)cfg.GetValue("checkpoint", "revive_used", false),
                CommonKills = Math.Max(0, (int)cfg.GetValue("checkpoint", "common_kills", 0)),
                GoldenKills = Math.Max(0, (int)cfg.GetValue("checkpoint", "golden_kills", 0)),
                BossKills = Math.Max(0, (int)cfg.GetValue("checkpoint", "boss_kills", 0)),
                RunDrinksUsed = Math.Max(0, (int)cfg.GetValue("checkpoint", "run_drinks_used", 0)),
                RunRecycleCount = Math.Max(0, (int)cfg.GetValue("checkpoint", "run_recycle_count", 0)),
                CharacterId = (string)cfg.GetValue("checkpoint", "character_id", "dicehead"),
            };

            string[] weaponPaths = Split((string)cfg.GetValue("weapons", "paths", string.Empty), ';');
            string[] weaponLevels = Split((string)cfg.GetValue("weapons", "levels", string.Empty), ';');
            string[] weaponEvolutions = Split((string)cfg.GetValue("weapons", "evolutions", string.Empty), ';');
            var seenWeapons = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < weaponPaths.Length && i < weaponLevels.Length && data.Weapons.Count < WeaponSystem.MaxSlots; i++)
            {
                string weaponPath = weaponPaths[i].Trim();
                if (!int.TryParse(weaponLevels[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int level)) continue;
                if (weaponPath.Length == 0 || !ResourceLoader.Exists(weaponPath) || !seenWeapons.Add(weaponPath)) continue;
                WeaponEvolutionId evo = WeaponEvolutionId.None;
                if (i < weaponEvolutions.Length && int.TryParse(weaponEvolutions[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rawEvo))
                    evo = WeaponEvolutionCatalog.Sanitize(rawEvo);
                data.Weapons.Add((weaponPath, Mathf.Clamp(level, 1, WeaponInstance.MaxLevel)));
                data.WeaponEvolutions.Add(evo);
            }
            data.SelectedWeapon = data.Weapons.Count > 0
                ? Mathf.Clamp(data.SelectedWeapon, 0, data.Weapons.Count - 1)
                : 0;

            ReadFloatArray((string)cfg.GetValue("run", "bonuses", string.Empty), data.Bonuses);
            ReadFloatArray((string)cfg.GetValue("run", "slot_bonuses", string.Empty), data.SlotBonuses);
            ReadFloatArray((string)cfg.GetValue("run", "drinks", string.Empty), data.DrinkTimers);
            string[] stored = Split((string)cfg.GetValue("run", "stored_drinks", string.Empty), ',');
            for (int i = 0; i < data.StoredDrinks.Length && i < stored.Length; i++)
                data.StoredDrinks[i] = stored[i] == "1";

            string[] passives = Split((string)cfg.GetValue("run", "passives", string.Empty), ',');
            var seenPassives = new HashSet<Passive>();
            foreach (string entry in passives)
            {
                if (!int.TryParse(entry, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) continue;
                if (Enum.IsDefined(typeof(Passive), value) && seenPassives.Add((Passive)value))
                    data.Passives.Add((Passive)value);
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
            int stage = Mathf.Clamp(data.CurrentStage, 1, CampaignRules.TotalStages);
            bool inLounge = stage < CampaignRules.TotalStages && data.InLounge;
            cfg.SetValue("checkpoint", "version", RunCheckpointData.CurrentVersion);
            cfg.SetValue("checkpoint", "stage", stage);
            cfg.SetValue("checkpoint", "in_lounge", inLounge);
            cfg.SetValue("checkpoint", "hardcore", data.Hardcore);
            cfg.SetValue("checkpoint", "score", Math.Max(0, data.Score));
            cfg.SetValue("checkpoint", "chips", Math.Max(0, data.Chips));
            cfg.SetValue("checkpoint", "dollars", Math.Max(0, data.RunDollars));
            cfg.SetValue("checkpoint", "elapsed", SanitizeFloat(data.Elapsed));
            cfg.SetValue("checkpoint", "roulette_uses", Math.Max(0, data.RouletteUsesInRun));
            cfg.SetValue("checkpoint", "roulette_uses_in_room", inLounge ? Math.Max(0, data.RouletteUsesInRoom) : 0);
            cfg.SetValue("checkpoint", "hp", SanitizeFloat(data.SavedHp, -1f, allowNegative: true));
            cfg.SetValue("checkpoint", "selected_weapon", Math.Max(0, data.SelectedWeapon));
            cfg.SetValue("checkpoint", "perfect_bluff", SanitizeFloat(data.PerfectBluffCooldownLeft));
            cfg.SetValue("checkpoint", "blood_kills", Math.Max(0, data.BloodChangeKillCount));
            cfg.SetValue("checkpoint", "revive_used", data.ReviveUsed);
            cfg.SetValue("checkpoint", "common_kills", Math.Max(0, data.CommonKills));
            cfg.SetValue("checkpoint", "golden_kills", Math.Max(0, data.GoldenKills));
            cfg.SetValue("checkpoint", "boss_kills", Math.Max(0, data.BossKills));
            cfg.SetValue("checkpoint", "run_drinks_used", Math.Max(0, data.RunDrinksUsed));
            cfg.SetValue("checkpoint", "run_recycle_count", Math.Max(0, data.RunRecycleCount));
            cfg.SetValue("checkpoint", "character_id", string.IsNullOrEmpty(data.CharacterId) ? "dicehead" : data.CharacterId);

            var paths = new List<string>(data.Weapons.Count);
            var levels = new List<string>(data.Weapons.Count);
            var evolutions = new List<string>(data.Weapons.Count);
            for (int i = 0; i < data.Weapons.Count; i++)
            {
                var (weaponPath, level) = data.Weapons[i];
                if (string.IsNullOrEmpty(weaponPath)) continue;
                paths.Add(weaponPath.Replace(";", string.Empty).Replace("|", string.Empty));
                levels.Add(Mathf.Clamp(level, 1, WeaponInstance.MaxLevel).ToString(CultureInfo.InvariantCulture));
                evolutions.Add(((int)data.GetWeaponEvolution(i)).ToString(CultureInfo.InvariantCulture));
            }
            cfg.SetValue("weapons", "paths", string.Join(";", paths));
            cfg.SetValue("weapons", "levels", string.Join(";", levels));
            cfg.SetValue("weapons", "evolutions", string.Join(";", evolutions));

            var bonuses = new string[data.Bonuses.Length];
            for (int i = 0; i < data.Bonuses.Length; i++)
                bonuses[i] = data.Bonuses[i].ToString("R", CultureInfo.InvariantCulture);
            cfg.SetValue("run", "bonuses", string.Join(",", bonuses));

            var slotBonuses = new string[data.SlotBonuses.Length];
            for (int i = 0; i < data.SlotBonuses.Length; i++)
                slotBonuses[i] = data.SlotBonuses[i].ToString("R", CultureInfo.InvariantCulture);
            cfg.SetValue("run", "slot_bonuses", string.Join(",", slotBonuses));

            var passives = new List<string>(data.Passives.Count);
            foreach (var passive in data.Passives) passives.Add(((int)passive).ToString(CultureInfo.InvariantCulture));
            cfg.SetValue("run", "passives", string.Join(",", passives));

            var drinks = new string[data.DrinkTimers.Length];
            for (int i = 0; i < data.DrinkTimers.Length; i++)
                drinks[i] = Math.Max(0f, data.DrinkTimers[i]).ToString("R", CultureInfo.InvariantCulture);
            cfg.SetValue("run", "drinks", string.Join(",", drinks));
            var stored = new string[data.StoredDrinks.Length];
            for (int i = 0; i < data.StoredDrinks.Length; i++) stored[i] = data.StoredDrinks[i] ? "1" : "0";
            cfg.SetValue("run", "stored_drinks", string.Join(",", stored));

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
                target[i] = SanitizeFloat(parsed);
        }
    }

    static float SanitizeFloat(float value, float fallback = 0f, bool allowNegative = false)
    {
        if (float.IsNaN(value) || float.IsInfinity(value)) return fallback;
        return allowNegative ? value : Math.Max(0f, value);
    }
}
