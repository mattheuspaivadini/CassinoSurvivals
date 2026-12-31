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
    /// <summary>Disparado ao desbloquear uma conquista nova (issue #130) para o toast visual e áudio dedicado.</summary>
    public static event Action<AchievementDef> AchievementUnlocked;
    /// <summary>Disparado ao concluir uma das 3 missões acumulativas de desbloqueio gratuito de personagem (#125/#130).</summary>
    public static event Action<CharacterUnlockMissionDef> CharacterUnlockMissionCompleted;

    static readonly Dictionary<string, CodexUnlockState> states = new Dictionary<string, CodexUnlockState>(StringComparer.Ordinal);
    static readonly HashSet<string> unread = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> unlockedUpgradeCombos = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> pendingEntryRewards = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> pendingComboRewards = new HashSet<string>(StringComparer.Ordinal);
    static bool loaded;

    // ---------- Conquistas, Progresso, Contadores (#130/#125) & Títulos de Perfil (#146) ----------
    static readonly HashSet<string> unlockedAchievements = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> pendingAchievementRewards = new HashSet<string>(StringComparer.Ordinal);
    static readonly Dictionary<string, int> achievementProgress = new Dictionary<string, int>(StringComparer.Ordinal);
    static readonly HashSet<string> herdeiraItems = new HashSet<string>(StringComparer.Ordinal);
    static readonly Dictionary<string, int> globalCounters = new Dictionary<string, int>(StringComparer.Ordinal);
    static readonly HashSet<string> completedUnlockMissions = new HashSet<string>(StringComparer.Ordinal);
    /// <summary>Títulos de perfil já concedidos (idempotente: nunca duplica o mesmo título).</summary>
    static readonly HashSet<string> grantedTitles = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Regra pura de isolamento para conquistas/contadores: Sandbox, Tutorial e GodMode nunca gravam.</summary>
    public static bool CanRecordAchievementFor(bool enemySandboxActive, bool tutorialActive, bool debugGodMode) =>
        !enemySandboxActive && !tutorialActive && !debugGodMode;

    /// <summary>Travas de gravação: Sandbox, Tutorial e GodMode nunca registram conquistas, contadores nem títulos.</summary>
    public static bool CanRecordAchievement =>
        CanRecordAchievementFor(
            GameManager.Instance?.EnemySandboxActive == true,
            GameManager.Instance?.TutorialActive == true,
            PlayerController.Instance?.DebugGodMode == true);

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

    // ---------- Conquistas, Progresso, Vouchers, Lore & Contadores (#130/#125/#146) ----------

    public readonly struct AchievementClaimResult
    {
        public readonly bool Claimed;
        public readonly int DollarsGranted;
        public readonly VoucherKind VoucherGranted;
        public readonly int ConvertedVoucherToDollars;
        public readonly string LoreChapterId;

        public AchievementClaimResult(bool claimed, int dollarsGranted, VoucherKind voucherGranted, int convertedVoucherToDollars, string loreChapterId)
        {
            Claimed = claimed;
            DollarsGranted = dollarsGranted;
            VoucherGranted = voucherGranted;
            ConvertedVoucherToDollars = convertedVoucherToDollars;
            LoreChapterId = loreChapterId;
        }
    }

    public static bool IsAchievementUnlocked(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        return unlockedAchievements.Contains(id);
    }

    public static int AchievementUnlockedCount(string checkpoint = null)
    {
        EnsureLoaded();
        int count = 0;
        var list = AchievementCatalog.All;
        for (int i = 0; i < list.Count; i++)
        {
            var a = list[i];
            if (checkpoint != null && a.Checkpoint != checkpoint) continue;
            if (unlockedAchievements.Contains(a.Id)) count++;
        }
        return count;
    }

    public static bool HasPendingAchievementReward(string id)
    {
        if (IsSandboxUnlockedView || string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        return pendingAchievementRewards.Contains(id);
    }

    public static int PendingAchievementRewardCount
    {
        get
        {
            if (IsSandboxUnlockedView) return 0;
            EnsureLoaded();
            return pendingAchievementRewards.Count;
        }
    }

    public static int PendingAchievementRewardDollars
    {
        get
        {
            if (IsSandboxUnlockedView) return 0;
            EnsureLoaded();
            int total = 0;
            foreach (string id in pendingAchievementRewards)
                total += AchievementCatalog.Get(id)?.RewardDollars ?? 0;
            return total;
        }
    }

    public static int PendingAchievementRewardVouchers
    {
        get
        {
            if (IsSandboxUnlockedView) return 0;
            EnsureLoaded();
            int total = 0;
            foreach (string id in pendingAchievementRewards)
                if ((AchievementCatalog.Get(id)?.RewardVoucher ?? VoucherKind.None) != VoucherKind.None) total++;
            return total;
        }
    }

    /// <summary>Registra o desbloqueio de uma conquista, marca recompensa pendente (se houver) e concede título (se houver). Idempotente.</summary>
    public static bool RecordAchievement(string id, string path = null)
    {
        if (string.IsNullOrEmpty(id) || !CanRecordAchievement) return false;
        var def = AchievementCatalog.Get(id);
        if (def == null) return false;
        EnsureLoaded();
        if (!unlockedAchievements.Add(id)) return false; // já desbloqueado: não recompensa duas vezes

        if (def.HasClaimableReward)
            pendingAchievementRewards.Add(id);
        if (def.ProgressTarget > 1 && id != "ach_herdeira")
            achievementProgress[id] = def.ProgressTarget;
        if (!string.IsNullOrEmpty(def.RewardTitle))
            grantedTitles.Add(def.RewardTitle); // Set: idempotente

        Save(path);
        Changed?.Invoke();
        AchievementUnlocked?.Invoke(def);
        return true;
    }

    /// <summary>
    /// Resgata manualmente a recompensa de uma conquista desbloqueada ($ e/ou Voucher, convertendo automaticamente
    /// Voucher em $300 caso todos os upgrades elegíveis já estejam no máximo). Idempotente e bloqueado no Sandbox.
    /// </summary>
    public static AchievementClaimResult ClaimAchievementReward(string id, string codexPath = null, string metaPath = null)
    {
        if (IsSandboxUnlockedView || string.IsNullOrEmpty(id))
            return default;
        var def = AchievementCatalog.Get(id);
        if (def == null) return default;
        EnsureLoaded();
        if (!pendingAchievementRewards.Remove(id))
            return default;

        int dollarsGranted = 0;
        VoucherKind voucherGranted = VoucherKind.None;
        int convertedVoucherDollars = 0;

        bool canTouchMeta = metaPath != null || (codexPath == null && !SuppressDefaultDiskSave);
        if (def.RewardDollars > 0)
        {
            dollarsGranted = def.RewardDollars;
            if (canTouchMeta) MetaProgress.BankTo(dollarsGranted, metaPath);
        }

        if (def.RewardVoucher != VoucherKind.None)
        {
            if (canTouchMeta)
            {
                if (MetaProgress.GrantVoucherOrConvert(def.RewardVoucher, out int converted, metaPath))
                    voucherGranted = def.RewardVoucher;
                else
                    convertedVoucherDollars = converted;
            }
            else
            {
                if (MetaProgress.HasEligibleUpgradeForVoucher(def.RewardVoucher))
                    voucherGranted = def.RewardVoucher;
                else
                    convertedVoucherDollars = MetaProgress.VoucherConversionDollars;
            }
        }

        Save(codexPath);
        Changed?.Invoke();
        return new AchievementClaimResult(true, dollarsGranted, voucherGranted, convertedVoucherDollars, def.UnlockLoreChapterId);
    }

    /// <summary>Progresso atual de uma conquista (ex.: X/22 em Herdeira, X/150 em Dose Letal, X/100 em Linha de Frente).</summary>
    public static int GetAchievementProgress(string id)
    {
        var def = AchievementCatalog.Get(id);
        if (def == null) return 0;
        EnsureLoaded();
        if (unlockedAchievements.Contains(id)) return def.ProgressTarget;
        if (id == "ach_herdeira") return Math.Min(herdeiraItems.Count, def.ProgressTarget);
        if (def.ProgressTarget <= 1) return 0;
        return achievementProgress.TryGetValue(id, out int v) ? Math.Clamp(v, 0, def.ProgressTarget) : 0;
    }

    /// <summary>Incrementa progresso cumulativo de uma conquista (ex.: Dose Letal, Linha de Frente) e desbloqueia ao atingir a meta.</summary>
    public static int AddAchievementProgress(string id, int delta, string path = null)
    {
        var def = AchievementCatalog.Get(id);
        if (def == null || delta <= 0 || !CanRecordAchievement) return GetAchievementProgress(id);
        EnsureLoaded();
        if (unlockedAchievements.Contains(id)) return def.ProgressTarget;

        int current = achievementProgress.TryGetValue(id, out int v) ? v : 0;
        int next = Math.Min(def.ProgressTarget, current + delta);
        if (next == current) return current;
        achievementProgress[id] = next;

        if (next >= def.ProgressTarget)
        {
            RecordAchievement(id, path);
        }
        else
        {
            Save(path);
            Changed?.Invoke();
        }
        return next;
    }

    /// <summary>Registra um item único (arma ou passiva) comprado com a Patricinha para a conquista Herdeira (X/22).</summary>
    public static int RecordHerdeiraItem(string itemId, string path = null)
    {
        if (string.IsNullOrEmpty(itemId) || !CanRecordAchievement) return GetAchievementProgress("ach_herdeira");
        EnsureLoaded();
        if (unlockedAchievements.Contains("ach_herdeira")) return AchievementCatalog.HerdeiraTarget;
        if (!herdeiraItems.Add(itemId)) return Math.Min(herdeiraItems.Count, AchievementCatalog.HerdeiraTarget);

        int count = Math.Min(herdeiraItems.Count, AchievementCatalog.HerdeiraTarget);
        if (count >= AchievementCatalog.HerdeiraTarget)
        {
            RecordAchievement("ach_herdeira", path);
        }
        else
        {
            Save(path);
            Changed?.Invoke();
        }
        return count;
    }

    public static IReadOnlyCollection<string> HerdeiraItems
    {
        get
        {
            EnsureLoaded();
            return herdeiraItems;
        }
    }

    // ---------- Contadores globais e 3 missões de desbloqueio gratuito (#125/#130) ----------

    public static int GetGlobalCounter(string metricKey)
    {
        if (string.IsNullOrEmpty(metricKey)) return 0;
        EnsureLoaded();
        return globalCounters.TryGetValue(metricKey, out int v) ? Math.Max(0, v) : 0;
    }

    public static int AddGlobalCounter(string metricKey, int delta, string path = null)
    {
        if (string.IsNullOrEmpty(metricKey) || delta <= 0 || !CanRecordAchievement)
            return GetGlobalCounter(metricKey);
        EnsureLoaded();
        int next = GetGlobalCounter(metricKey) + delta;
        globalCounters[metricKey] = next;

        CharacterUnlockMissionDef newlyCompleted = null;
        var missions = AchievementCatalog.UnlockMissions;
        for (int i = 0; i < missions.Count; i++)
        {
            var m = missions[i];
            if (m.MetricKey == metricKey && next >= m.Target && completedUnlockMissions.Add(m.Id))
            {
                newlyCompleted = m;
                break;
            }
        }

        Save(path);
        Changed?.Invoke();
        if (newlyCompleted != null) CharacterUnlockMissionCompleted?.Invoke(newlyCompleted);
        return next;
    }

    /// <summary>True quando a missão gratuita de desbloqueio foi concluída (aceita missionId ou characterId).</summary>
    public static bool IsCharacterUnlockMissionCompleted(string missionIdOrCharacterId)
    {
        if (string.IsNullOrEmpty(missionIdOrCharacterId)) return false;
        EnsureLoaded();
        if (completedUnlockMissions.Contains(missionIdOrCharacterId)) return true;
        var byChar = AchievementCatalog.GetUnlockMissionForCharacter(missionIdOrCharacterId);
        return byChar != null && completedUnlockMissions.Contains(byChar.Id);
    }

    public static (int Current, int Target, bool Completed) GetCharacterUnlockMissionProgress(string characterId)
    {
        var m = AchievementCatalog.GetUnlockMissionForCharacter(characterId);
        if (m == null) return (0, 0, true);
        EnsureLoaded();
        bool done = completedUnlockMissions.Contains(m.Id);
        int cur = done ? m.Target : Math.Min(GetGlobalCounter(m.MetricKey), m.Target);
        return (cur, m.Target, done);
    }

    /// <summary>
    /// Informa se um capítulo de Lore (dos 16 definidos em #125) está desbloqueado para leitura na aba Personagens &amp; Lore (#131).
    /// No Sandbox retorna true apenas para consulta, sem gravar progresso.
    /// </summary>
    public static bool IsLoreChapterUnlocked(string loreChapterId, bool characterUnlocked = false)
    {
        if (string.IsNullOrEmpty(loreChapterId)) return false;
        if (IsSandboxUnlockedView) return true;
        if (loreChapterId == "lore_dicehead_1") return true;
        if (loreChapterId == "lore_barman_1") return characterUnlocked || IsCharacterUnlockMissionCompleted("barman");
        if (loreChapterId == "lore_patricinha_1") return characterUnlocked || IsCharacterUnlockMissionCompleted("patricinha");
        if (loreChapterId == "lore_seguranca_1") return characterUnlocked || IsCharacterUnlockMissionCompleted("seguranca");

        var ach = AchievementCatalog.GetByLoreChapter(loreChapterId);
        return ach != null && IsAchievementUnlocked(ach.Id);
    }

    /// <summary>Títulos de perfil já concedidos (para o jogador equipar no Perfil).</summary>
    public static bool HasTitle(string title)
    {
        if (string.IsNullOrEmpty(title)) return false;
        EnsureLoaded();
        return grantedTitles.Contains(title);
    }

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
        pendingAchievementRewards.Clear();
        achievementProgress.Clear();
        herdeiraItems.Clear();
        globalCounters.Clear();
        completedUnlockMissions.Clear();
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
        pendingAchievementRewards.Clear();
        achievementProgress.Clear();
        herdeiraItems.Clear();
        globalCounters.Clear();
        completedUnlockMissions.Clear();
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
        GrantTitlesForUnlocked();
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
            if (cfg.HasSection("pending_achievement_rewards"))
            {
                foreach (string id in cfg.GetSectionKeys("pending_achievement_rewards"))
                {
                    var def = AchievementCatalog.Get(id);
                    if (def != null && def.HasClaimableReward && unlockedAchievements.Contains(id) &&
                        ReadBool(cfg, "pending_achievement_rewards", id, false))
                    {
                        pendingAchievementRewards.Add(id);
                    }
                }
            }
            if (cfg.HasSection("achievement_progress"))
            {
                foreach (string id in cfg.GetSectionKeys("achievement_progress"))
                {
                    var def = AchievementCatalog.Get(id);
                    if (def == null || def.ProgressTarget <= 1) continue;
                    int val = Math.Clamp(ReadInt(cfg, "achievement_progress", id, 0), 0, def.ProgressTarget);
                    if (val > 0) achievementProgress[id] = val;
                }
            }
            if (cfg.HasSection("herdeira_items"))
            {
                foreach (string itemId in cfg.GetSectionKeys("herdeira_items"))
                    if (ReadBool(cfg, "herdeira_items", itemId, false) && !string.IsNullOrEmpty(itemId))
                        herdeiraItems.Add(itemId);
            }
            if (cfg.HasSection("counters"))
            {
                foreach (string key in cfg.GetSectionKeys("counters"))
                {
                    int val = Math.Max(0, ReadInt(cfg, "counters", key, 0));
                    if (val > 0) globalCounters[key] = val;
                }
            }
            if (cfg.HasSection("unlock_missions"))
            {
                foreach (string id in cfg.GetSectionKeys("unlock_missions"))
                    if (ReadBool(cfg, "unlock_missions", id, false) && AchievementCatalog.GetUnlockMission(id) != null)
                        completedUnlockMissions.Add(id);
            }
            // Sincroniza missões já atingidas caso um save traga contadores >= alvo sem a flag.
            var missions = AchievementCatalog.UnlockMissions;
            for (int i = 0; i < missions.Count; i++)
                if (globalCounters.TryGetValue(missions[i].MetricKey, out int cv) && cv >= missions[i].Target)
                    completedUnlockMissions.Add(missions[i].Id);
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
            unlockedAchievements.Clear();
            pendingAchievementRewards.Clear();
            achievementProgress.Clear();
            herdeiraItems.Clear();
            globalCounters.Clear();
            completedUnlockMissions.Clear();
            grantedTitles.Clear();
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
        foreach (var id in pendingAchievementRewards)
            cfg.SetValue("pending_achievement_rewards", id, true);
        foreach (var kv in achievementProgress)
            cfg.SetValue("achievement_progress", kv.Key, kv.Value);
        foreach (var itemId in herdeiraItems)
            cfg.SetValue("herdeira_items", itemId, true);
        foreach (var kv in globalCounters)
            cfg.SetValue("counters", kv.Key, kv.Value);
        foreach (var id in completedUnlockMissions)
            cfg.SetValue("unlock_missions", id, true);
        foreach (var title in grantedTitles)
            cfg.SetValue("granted_titles", title, true);
        return cfg.Save(file) == Error.Ok;
    }
}
