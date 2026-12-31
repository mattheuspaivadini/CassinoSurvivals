using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Persistência, recompensas em $ da Loja Externa e estado de descoberta do Almanaque em <c>user://codex.cfg</c> (issue #61).
/// - Inimigos/Bosses: 1º encontro = Seen (silhueta + nome); 1º abate = Unlocked (ficha completa + bônus $ pendente).
/// - Armas/Passivas/Combos de Melhoria: 1ª obtenção = Unlocked + bônus $ pendente.
/// - Resgate manual: a recompensa em $ só é creditada na Loja Externa quando o jogador clica no elemento desbloqueado
///   no Almanaque (que permanece destacado até ser resgatado).
/// - Modo Sandbox: exibe o Almanaque 100% liberado para consulta, sem alterar progresso nem pagar $.
/// - Fase 0 (Tutorial): isolada (nunca registra nem paga $).
/// </summary>
public static class CodexProgress
{
    public const string SavePath = "user://codex.cfg";
    public const string ComboUnreadId = "upgrade_combos_tab";

    public static event Action Changed;
    /// <summary>Disparado ao descobrir/desbloquear algo (título, desbloqueio completo, bônus $ pendente para resgate).</summary>
    public static event Action<string, bool, int> DiscoveryNotified;

    static readonly Dictionary<string, CodexUnlockState> states = new Dictionary<string, CodexUnlockState>(StringComparer.Ordinal);
    static readonly HashSet<string> unread = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> unlockedUpgradeCombos = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> pendingEntryRewards = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> pendingComboRewards = new HashSet<string>(StringComparer.Ordinal);
    static bool loaded;

    // ---------- Conquistas & Títulos de Perfil (issue #146, Checkpoint 9) ----------
    static readonly HashSet<string> unlockedAchievements = new HashSet<string>(StringComparer.Ordinal);
    /// <summary>Títulos de perfil já concedidos (idempotente: nunca duplica o mesmo título).</summary>
    static readonly HashSet<string> grantedTitles = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Travas de gravação: Sandbox, Tutorial e GodMode nunca registram conquistas nem títulos.</summary>
    public static bool CanRecordAchievement =>
        !(GameManager.Instance?.EnemySandboxActive == true)
        && !(GameManager.Instance?.TutorialActive == true)
        && !(PlayerController.Instance?.DebugGodMode == true);

    public static readonly int[] UpgradeComboPercents = { 5, 10, 15, 20, 25, 30 };
    public const int TotalUpgradeCombos = 36;
    public static int TotalAllItems => CodexCatalog.TotalCount + TotalUpgradeCombos;

    /// <summary>Impede gravação no codex/meta real durante --selfcheck (testes usam caminho temporário explícito).</summary>
    public static bool SuppressDefaultDiskSave { get; set; }

    /// <summary>Regra pura de isolamento (#61): nunca grava descobertas no Sandbox nem na Fase 0 (Tutorial).</summary>
    public static bool CanRecord(bool enemySandboxActive, bool tutorialActive = false) =>
        !enemySandboxActive && !tutorialActive;

    public static bool IsSandboxUnlockedView => GameManager.Instance?.EnemySandboxActive == true;

    static bool RecordBlocked =>
        GameManager.Instance?.EnemySandboxActive == true || GameManager.Instance?.TutorialActive == true;

    /// <summary>Recompensa equilibrada em $ da Loja Externa ao concluir 100% uma entrada do Almanaque.</summary>
    public static int RewardDollarsForEntry(CodexEntry entry)
    {
        if (entry == null || entry.StartsUnlocked) return 0;
        return entry.Category switch
        {
            CodexCategory.EnemiesAndBosses => entry.PreviewBossKind.HasValue ? 25 : 8,
            CodexCategory.Weapons => 10,
            CodexCategory.Passives => 12,
            CodexCategory.Evolutions => 20,
            _ => 0,
        };
    }

    /// <summary>Recompensa em $ da Loja Externa ao desbloquear um novo combo de melhoria (bônus maior nos tiers 25%/30%).</summary>
    public static int RewardDollarsForCombo(int percent) => percent switch
    {
        >= 30 => 15,
        >= 25 => 10,
        _ => 5,
    };

    public static string UpgradeComboKey(UpgradeStat stat, int percent) => $"{(int)stat}_{percent}";

    public static bool HasUpgradeCombo(UpgradeStat stat, int percent)
    {
        if (IsSandboxUnlockedView) return true;
        EnsureLoaded();
        return unlockedUpgradeCombos.Contains(UpgradeComboKey(stat, percent));
    }

    public static int UnlockedUpgradeComboCount
    {
        get
        {
            if (IsSandboxUnlockedView) return TotalUpgradeCombos;
            EnsureLoaded();
            return unlockedUpgradeCombos.Count;
        }
    }

    /// <summary>Registra um combo (Quem / O quê / Quanto) sorteado no Caça-níquel de Melhorias (#61) com bônus $ pendente para resgate ao clicar.</summary>
    public static bool RecordUpgradeCombo(UpgradeResult roll, string path = null)
    {
        if (!CanRecord(RecordBlocked)) return false;
        EnsureLoaded();
        string key = UpgradeComboKey(roll.Stat, roll.Percent);
        if (!unlockedUpgradeCombos.Add(key)) return false;
        unread.Add(ComboUnreadId);

        int reward = RewardDollarsForCombo(roll.Percent);
        if (reward > 0) pendingComboRewards.Add(key);

        Save(path);
        Changed?.Invoke();
        string label = $"Combo {UpgradeRoll.TargetName(roll.Target)} · {UpgradeRoll.StatName(roll.Stat)} {roll.Percent}%";
        DiscoveryNotified?.Invoke(label, true, reward);
        return true;
    }

    public static bool HasPendingReward(string id)
    {
        if (IsSandboxUnlockedView || string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        return pendingEntryRewards.Contains(id);
    }

    public static int GetPendingReward(string id) =>
        HasPendingReward(id) ? RewardDollarsForEntry(CodexCatalog.Get(id)) : 0;

    public static bool HasPendingComboReward(UpgradeStat stat, int percent)
    {
        if (IsSandboxUnlockedView) return false;
        EnsureLoaded();
        return pendingComboRewards.Contains(UpgradeComboKey(stat, percent));
    }

    public static int GetPendingComboReward(UpgradeStat stat, int percent) =>
        HasPendingComboReward(stat, percent) ? RewardDollarsForCombo(percent) : 0;

    public static int PendingRewardCount
    {
        get
        {
            if (IsSandboxUnlockedView) return 0;
            EnsureLoaded();
            return pendingEntryRewards.Count + pendingComboRewards.Count;
        }
    }

    public static int PendingRewardTotalDollars
    {
        get
        {
            if (IsSandboxUnlockedView) return 0;
            EnsureLoaded();
            int total = 0;
            foreach (string id in pendingEntryRewards)
                total += RewardDollarsForEntry(CodexCatalog.Get(id));
            foreach (string key in pendingComboRewards)
            {
                int sep = key.IndexOf('_');
                if (sep > 0 && int.TryParse(key.Substring(sep + 1), out int pct))
                    total += RewardDollarsForCombo(pct);
            }
            return total;
        }
    }

    /// <summary>Resgata a recompensa em $ ao clicar em uma entrada desbloqueada do Almanaque.</summary>
    public static int ClaimEntryReward(string id, string path = null)
    {
        if (IsSandboxUnlockedView || string.IsNullOrEmpty(id)) return 0;
        EnsureLoaded();
        if (!pendingEntryRewards.Remove(id)) return 0;
        unread.Remove(id);

        int reward = RewardDollarsForEntry(CodexCatalog.Get(id));
        if (reward > 0 && path == null && !SuppressDefaultDiskSave)
            MetaProgress.Bank(reward);

        Save(path);
        Changed?.Invoke();
        return reward;
    }

    /// <summary>Resgata a recompensa em $ ao clicar em um combo de melhoria desbloqueado na aba COMBOS.</summary>
    public static int ClaimComboReward(UpgradeStat stat, int percent, string path = null)
    {
        if (IsSandboxUnlockedView) return 0;
        EnsureLoaded();
        string key = UpgradeComboKey(stat, percent);
        if (!pendingComboRewards.Remove(key)) return 0;
        if (pendingComboRewards.Count == 0) unread.Remove(ComboUnreadId);

        int reward = RewardDollarsForCombo(percent);
        if (reward > 0 && path == null && !SuppressDefaultDiskSave)
            MetaProgress.Bank(reward);

        Save(path);
        Changed?.Invoke();
        return reward;
    }

    public static CodexUnlockState GetState(string id)
    {
        var entry = CodexCatalog.Get(id);
        if (entry == null) return CodexUnlockState.Locked;
        if (IsSandboxUnlockedView || entry.StartsUnlocked) return CodexUnlockState.Unlocked;
        EnsureLoaded();
        return states.TryGetValue(id, out var st) ? st : CodexUnlockState.Locked;
    }

    public static bool IsUnread(string id)
    {
        if (IsSandboxUnlockedView) return false;
        EnsureLoaded();
        return !string.IsNullOrEmpty(id) && unread.Contains(id);
    }

    /// <summary>True quando existem itens não-lidos sem recompensa pendente (ex.: silhuetas vistas) que podem ser marcados como lidos.</summary>
    public static bool HasNonRewardUnread
    {
        get
        {
            if (IsSandboxUnlockedView) return false;
            EnsureLoaded();
            foreach (string id in unread)
            {
                if (id == ComboUnreadId)
                {
                    if (pendingComboRewards.Count == 0) return true;
                    continue;
                }
                if (!pendingEntryRewards.Contains(id)) return true;
            }
            return false;
        }
    }

    public static int UnreadCount
    {
        get
        {
            if (IsSandboxUnlockedView) return 0;
            EnsureLoaded();
            int total = 0;
            foreach (CodexCategory cat in Enum.GetValues(typeof(CodexCategory)))
                total += UnreadCountIn(cat);
            return total;
        }
    }

    public static int UnreadCountIn(CodexCategory category)
    {
        if (IsSandboxUnlockedView) return 0;
        EnsureLoaded();
        if (category == CodexCategory.UpgradeCombos)
            return pendingComboRewards.Count > 0 ? pendingComboRewards.Count : (unread.Contains(ComboUnreadId) ? 1 : 0);
        int count = 0;
        foreach (var e in CodexCatalog.All)
            if (e.Category == category && (unread.Contains(e.Id) || pendingEntryRewards.Contains(e.Id))) count++;
        return count;
    }

    public static int CompletedCount
    {
        get
        {
            if (IsSandboxUnlockedView) return CodexCatalog.TotalCount;
            EnsureLoaded();
            int count = 0;
            foreach (var e in CodexCatalog.All)
                if (GetState(e.Id) == CodexUnlockState.Unlocked) count++;
            return count;
        }
    }

    /// <summary>Total unificado de itens completos no Almanaque (entradas do catálogo + 36 combos de melhoria).</summary>
    public static int TotalCompletedAll => CompletedCount + UnlockedUpgradeComboCount;

    public static bool RecordEnemyEncounter(EnemyData data, string path = null)
    {
        if (data == null || !CanRecord(RecordBlocked)) return false;
        bool any = false;
        string id = CodexCatalog.EnemyIdFor(data);
        if (id != null && RecordState(id, CodexUnlockState.Seen, path)) any = true;
        if (data.IsGolden && !data.IsBoss && RecordState(CodexCatalog.GoldenVariantId, CodexUnlockState.Seen, path)) any = true;
        return any;
    }

    public static bool RecordEnemyKill(EnemyData data, string path = null)
    {
        if (data == null || !CanRecord(RecordBlocked)) return false;
        bool any = false;
        string id = CodexCatalog.EnemyIdFor(data);
        if (id != null && RecordState(id, CodexUnlockState.Unlocked, path)) any = true;
        if (data.IsGolden && !data.IsBoss && RecordState(CodexCatalog.GoldenVariantId, CodexUnlockState.Unlocked, path)) any = true;
        return any;
    }

    public static bool RecordWeapon(WeaponData data, string path = null)
    {
        if (data == null || !CanRecord(RecordBlocked)) return false;
        string id = CodexCatalog.WeaponIdFor(data);
        return id != null && RecordState(id, CodexUnlockState.Unlocked, path);
    }

    public static bool RecordPassive(Passive passive, string path = null)
    {
        if (!CanRecord(RecordBlocked)) return false;
        return RecordState(CodexCatalog.PassiveIdFor(passive), CodexUnlockState.Unlocked, path);
    }

    /// <summary>Registra o desbloqueio de uma Forma Evoluída de arma em partida válida (bloqueado no Sandbox e Tutorial, #116).</summary>
    public static bool RecordEvolution(WeaponEvolutionId id, string path = null)
    {
        if (id == WeaponEvolutionId.None || !CanRecord(RecordBlocked)) return false;
        string codexId = CodexCatalog.EvolutionIdFor(id);
        return codexId != null && RecordState(codexId, CodexUnlockState.Unlocked, path);
    }

    /// <summary>Promove uma entrada (nunca regride), marca bônus $ pendente (resgatado ao clicar no Almanaque) e dispara alerta.</summary>
    public static bool RecordState(string id, CodexUnlockState targetState, string path = null)
    {
        EnsureLoaded();
        var entry = CodexCatalog.Get(id);
        if (entry == null || entry.StartsUnlocked) return false;

        CodexUnlockState current = states.TryGetValue(id, out var st) ? st : CodexUnlockState.Locked;
        if (targetState <= current) return false;

        states[id] = targetState;
        unread.Add(id);

        int reward = targetState == CodexUnlockState.Unlocked ? RewardDollarsForEntry(entry) : 0;
        if (reward > 0) pendingEntryRewards.Add(id);

        Save(path);
        Changed?.Invoke();
        DiscoveryNotified?.Invoke(entry.Name, targetState == CodexUnlockState.Unlocked, reward);
        return true;
    }

    // ---------- Conquistas ----------

    public static bool IsAchievementUnlocked(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        return unlockedAchievements.Contains(id);
    }

    /// <summary>Registra o desbloqueio de uma conquista e concede seu título (se houver). Idempotente.</summary>
    public static bool RecordAchievement(string id, string path = null)
    {
        if (string.IsNullOrEmpty(id) || !CanRecordAchievement) return false;
        EnsureLoaded();
        if (!unlockedAchievements.Add(id)) return false; // já desbloqueado: não recompensa duas vezes

        var def = AchievementCatalog.Get(id);
        if (def != null && !string.IsNullOrEmpty(def.RewardTitle))
            grantedTitles.Add(def.RewardTitle); // Set: idempotente
        // A recompensa em $ da conquista é resgatada pelo Almanaque (CodexUI), não auto-bancada aqui.

        Save(path);
        Changed?.Invoke();
        string label = def?.Name ?? id;
        DiscoveryNotified?.Invoke(label, true, def?.RewardDollars ?? 0);
        return true;
    }

    /// <summary>Títulos de perfil já concedidos (para o jogador equipar no Perfil).</summary>
    public static bool HasTitle(string title) =>
        !string.IsNullOrEmpty(title) && grantedTitles.Contains(title);

    public static IReadOnlyCollection<string> GrantedTitles
    {
        get
        {
            EnsureLoaded();
            return grantedTitles;
        }
    }

    /// <summary>Concede retroativamente os títulos das conquistas já desbloqueadas (CP8 concluídas em saves antigos). Idempotente.</summary>
    public static void GrantTitlesForUnlocked()
    {
        EnsureLoaded();
        foreach (string id in unlockedAchievements)
        {
            var def = AchievementCatalog.Get(id);
            if (def != null && !string.IsNullOrEmpty(def.RewardTitle))
                grantedTitles.Add(def.RewardTitle);
        }
    }

    public static void MarkRead(string id, string path = null)
    {
        if (IsSandboxUnlockedView) return;
        EnsureLoaded();
        if (string.IsNullOrEmpty(id) || !unread.Remove(id)) return;
        Save(path);
        Changed?.Invoke();
    }

    /// <summary>Limpa avisos de itens sem recompensa pendente (nunca descarta nem auto-resgata recompensas em $).</summary>
    public static void MarkAllRead(string path = null)
    {
        if (IsSandboxUnlockedView) return;
        EnsureLoaded();
        if (unread.Count == 0) return;
        bool changed = false;
        var toRemove = new List<string>();
        foreach (string id in unread)
        {
            if (id == ComboUnreadId && pendingComboRewards.Count > 0) continue;
            if (pendingEntryRewards.Contains(id)) continue;
            toRemove.Add(id);
        }
        for (int i = 0; i < toRemove.Count; i++)
            changed |= unread.Remove(toRemove[i]);
        if (!changed) return;
        Save(path);
        Changed?.Invoke();
    }

    /// <summary>Limpa o estado em memória (usado pelos testes do SelfCheck com arquivo isolado).</summary>
    public static void ResetMemoryForTest()
    {
        states.Clear();
        unread.Clear();
        unlockedUpgradeCombos.Clear();
        pendingEntryRewards.Clear();
        pendingComboRewards.Clear();
        unlockedAchievements.Clear();
        grantedTitles.Clear();
        loaded = true;
    }

    public static void ReloadFromDisk(string path = null)
    {
        states.Clear();
        unread.Clear();
        unlockedUpgradeCombos.Clear();
        pendingEntryRewards.Clear();
        pendingComboRewards.Clear();
        unlockedAchievements.Clear();
        grantedTitles.Clear();
        loaded = true;
        LoadFrom(path ?? SavePath);
        // Concessão retroativa: conquistas do CP8 já desbloqueadas em saves antigos geram seus títulos.
        GrantTitlesForUnlocked();
    }

    static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        LoadFrom(SavePath);
    }

    static int ReadInt(ConfigFile cfg, string section, string key, int fallback = 0)
    {
        try
        {
            Variant val = cfg.GetValue(section, key, fallback);
            return val.VariantType == Variant.Type.Int ? (int)val : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    static bool ReadBool(ConfigFile cfg, string section, string key, bool fallback = false)
    {
        try
        {
            Variant val = cfg.GetValue(section, key, fallback);
            return val.VariantType == Variant.Type.Bool ? (bool)val : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    static void LoadFrom(string file)
    {
        if (!FileAccess.FileExists(file)) return;
        try
        {
            var cfg = new ConfigFile();
            if (cfg.Load(file) != Error.Ok) return;

            foreach (var e in CodexCatalog.All)
            {
                if (e.StartsUnlocked) continue;
                int raw = ReadInt(cfg, "states", e.Id, 0);
                if (raw == (int)CodexUnlockState.Seen && !e.SupportsSilhouette) continue;
                if (raw >= (int)CodexUnlockState.Seen && raw <= (int)CodexUnlockState.Unlocked)
                    states[e.Id] = (CodexUnlockState)raw;
                if (ReadBool(cfg, "unread", e.Id, false) && states.ContainsKey(e.Id))
                    unread.Add(e.Id);
                if (ReadBool(cfg, "pending_entry_rewards", e.Id, false) &&
                    states.TryGetValue(e.Id, out var st) && st == CodexUnlockState.Unlocked &&
                    RewardDollarsForEntry(e) > 0)
                {
                    pendingEntryRewards.Add(e.Id);
                }
            }
            if (ReadBool(cfg, "unread", ComboUnreadId, false))
                unread.Add(ComboUnreadId);
            if (cfg.HasSection("upgrade_combos"))
            {
                foreach (string key in cfg.GetSectionKeys("upgrade_combos"))
                    if (ReadBool(cfg, "upgrade_combos", key, false))
                        unlockedUpgradeCombos.Add(key);
            }
            if (cfg.HasSection("pending_combo_rewards"))
            {
                foreach (string key in cfg.GetSectionKeys("pending_combo_rewards"))
                    if (ReadBool(cfg, "pending_combo_rewards", key, false) && unlockedUpgradeCombos.Contains(key))
                        pendingComboRewards.Add(key);
            }
            if (cfg.HasSection("achievements"))
            {
                foreach (string id in cfg.GetSectionKeys("achievements"))
                    if (ReadBool(cfg, "achievements", id, false) && AchievementCatalog.Get(id) != null)
                        unlockedAchievements.Add(id);
            }
            if (cfg.HasSection("granted_titles"))
            {
                foreach (string title in cfg.GetSectionKeys("granted_titles"))
                    if (ReadBool(cfg, "granted_titles", title, false))
                        grantedTitles.Add(title);
            }
        }
        catch (Exception e)
        {
            GD.PushWarning($"[CodexProgress] Falha ao carregar '{file}', usando estado limpo: {e.Message}");
            states.Clear();
            unread.Clear();
            unlockedUpgradeCombos.Clear();
            pendingEntryRewards.Clear();
            pendingComboRewards.Clear();
        }
    }

    public static bool Save(string path = null)
    {
        if (path == null && SuppressDefaultDiskSave) return true;
        string file = path ?? SavePath;
        var cfg = new ConfigFile();
        foreach (var kv in states)
            cfg.SetValue("states", kv.Key, (int)kv.Value);
        foreach (var id in unread)
            cfg.SetValue("unread", id, true);
        foreach (var combo in unlockedUpgradeCombos)
            cfg.SetValue("upgrade_combos", combo, true);
        foreach (var id in pendingEntryRewards)
            cfg.SetValue("pending_entry_rewards", id, true);
        foreach (var combo in pendingComboRewards)
            cfg.SetValue("pending_combo_rewards", combo, true);
        foreach (var id in unlockedAchievements)
            cfg.SetValue("achievements", id, true);
        foreach (var title in grantedTitles)
            cfg.SetValue("granted_titles", title, true);
        return cfg.Save(file) == Error.Ok;
    }
}
