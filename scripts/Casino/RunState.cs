using System;
using System.Collections.Generic;

/// <summary>
/// Tudo o que a run comprou na Sala de Descanso: bebidas ativas, melhorias permanentes da run e
/// passivas da Roleta. Estático para sobreviver à troca Arena ↔ Sala; zerado em GameManager.Restart.
/// O combate só lê os derivados (DamageBonus, FireRateMultiplier...).
/// </summary>
public static class RunState
{
    /// <summary>Teto de velocidade de movimento acumulada (permanente/Sangue Frio: +55%; Bebidas extrapolam até +70%).</summary>
    public const float MaxMoveSpeedMultiplier = 1.55f;
    public const float MaxDrinkMoveSpeedMultiplier = 1.70f;
    public const float MinDashCooldownMultiplier = 0.40f;
    const float MinTimeMultiplier = 0.2f;

    public static readonly Random Rng = new Random();

    /// <summary>Disparado quando uma melhoria/passiva muda algo que nós de cena cacheiam (ex.: HP máximo).</summary>
    public static event Action Changed;

    static readonly float[] drinkTimers = new float[DrinkRules.Count];
    static readonly bool[] storedDrinks = new bool[DrinkRules.Count];
    static readonly float[] bonuses = new float[Enum.GetValues(typeof(UpgradeStat)).Length];
    static readonly float[,] slotBonuses = new float[2, UpgradeRoll.StatsPerTarget];
    static readonly HashSet<Passive> passives = new HashSet<Passive>();

    public static IReadOnlyCollection<Passive> Passives => passives;
    public static float? SavedHp { get; set; }
    public static readonly List<(string Path, int Level)> SavedWeapons = new List<(string, int)>();
    public static readonly List<WeaponEvolutionId> SavedWeaponEvolutions = new List<WeaponEvolutionId>();
    public static int SavedSelectedWeapon { get; set; }

    public static WeaponEvolutionId SavedWeaponEvolutionAt(int index) =>
        index >= 0 && index < SavedWeaponEvolutions.Count ? SavedWeaponEvolutions[index] : WeaponEvolutionId.None;
    /// <summary>Recarga restante do Blefe Perfeito (0 = próximo dash imune a contato).</summary>
    public static float PerfectBluffCooldownLeft { get; private set; }
    public static bool IsPerfectBluffReady => Has(Passive.BlefePerfeito) && PerfectBluffCooldownLeft <= 0f;
    /// <summary>Contador de inimigos comuns abatidos para Troco em Sangue (cura 4% a cada 20).</summary>
    public static int BloodChangeKillCount { get; private set; }
    /// <summary>Recarga restante (teto de 8s) do drop extra de bebida do Drink da Casa (#115).</summary>
    public static float HouseDrinkDropCooldownLeft { get; private set; }
    /// <summary>Imortalidade (Loja Externa): verdadeiro após reviver 1x na partida atual.</summary>
    public static bool ReviveUsed { get; set; }
    /// <summary>Escudo de Bloqueio (Segurança): absorve golpes sem perder HP, preservando o Streak.</summary>
    static int diceheadLastAct = -1;
    static int diceheadActRerollsUsed;
    static int diceheadRoomRerollsUsed;
    static bool patricinhaFreeBarUsedInRoom;
    static float shieldRegenElapsed;

    public static float ShieldRegenElapsed => shieldRegenElapsed;
    public static void ResetShieldRegenTimer() => shieldRegenElapsed = 0f;

    public static int ShieldCharges { get; private set; }
    public static void GrantShield(int charges = 1)
    {
        ShieldCharges = charges;
        if (charges > 0) shieldRegenElapsed = 0f;
    }
    public static bool ConsumeShield()
    {
        if (ShieldCharges <= 0) return false;
        ShieldCharges--;
        if (ShieldCharges == 0) shieldRegenElapsed = 0f;
        return true;
    }

    static string ActiveCharacterId => GameManager.Instance?.SelectedCharacterId ?? ExclusivePassiveRules.DiceheadId;
    static int ActivePassiveLevel(string characterId) =>
        ExclusivePassiveRules.EffectiveLevel(characterId, MetaProgress.HardcoreRun);

    static bool IsCampaignPassiveActive(bool? campaignOverride = null)
    {
        if (campaignOverride.HasValue) return campaignOverride.Value;
        var gm = GameManager.Instance;
        return gm != null && gm.CampaignActive && !gm.TutorialActive && !gm.EnemySandboxActive;
    }

    static int CurrentAct(int? actOverride = null)
    {
        if (actOverride.HasValue) return Math.Max(1, actOverride.Value);
        var gm = GameManager.Instance;
        int stage = gm != null ? Math.Max(1, gm.CurrentStage) : 1;
        return CampaignRules.ForStage(stage).Act;
    }

    static void ResetExclusiveCounters()
    {
        diceheadLastAct = -1;
        diceheadActRerollsUsed = 0;
        diceheadRoomRerollsUsed = 0;
        patricinhaFreeBarUsedInRoom = false;
        shieldRegenElapsed = 0f;
    }

    /// <summary>Zera os benefícios por Sala de Descanso das passivas exclusivas (#127).</summary>
    public static void ResetExclusiveRoomCounters()
    {
        diceheadRoomRerollsUsed = 0;
        patricinhaFreeBarUsedInRoom = false;
    }

    static void SyncDiceheadAct(int act)
    {
        if (diceheadLastAct == act) return;
        diceheadLastAct = act;
        diceheadActRerollsUsed = 0;
    }

    public static int DiceheadFreeRerollsRemaining(int? actOverride = null, bool? campaignOverride = null)
    {
        if (!IsCampaignPassiveActive(campaignOverride) || !ExclusivePassiveRules.IsDicehead(ActiveCharacterId))
            return 0;
        int lvl = ActivePassiveLevel(ExclusivePassiveRules.DiceheadId);
        int perAct = ExclusivePassiveRules.DiceheadActRerollsFor(lvl);
        if (perAct > 0)
        {
            int act = CurrentAct(actOverride);
            int used = diceheadLastAct == act ? diceheadActRerollsUsed : 0;
            return Math.Max(0, perAct - used);
        }
        int perRoom = ExclusivePassiveRules.DiceheadRoomRerollsFor(lvl);
        return Math.Max(0, perRoom - diceheadRoomRerollsUsed);
    }

    public static bool HasDiceheadFreeReroll(int? actOverride = null, bool? campaignOverride = null) =>
        DiceheadFreeRerollsRemaining(actOverride, campaignOverride) > 0;

    public static bool TryConsumeDiceheadFreeReroll(int? actOverride = null, bool? campaignOverride = null)
    {
        if (!IsCampaignPassiveActive(campaignOverride) || !ExclusivePassiveRules.IsDicehead(ActiveCharacterId))
            return false;
        int lvl = ActivePassiveLevel(ExclusivePassiveRules.DiceheadId);
        int perAct = ExclusivePassiveRules.DiceheadActRerollsFor(lvl);
        if (perAct > 0)
        {
            int act = CurrentAct(actOverride);
            SyncDiceheadAct(act);
            if (diceheadActRerollsUsed >= perAct) return false;
            diceheadActRerollsUsed++;
            return true;
        }
        int perRoom = ExclusivePassiveRules.DiceheadRoomRerollsFor(lvl);
        if (diceheadRoomRerollsUsed >= perRoom) return false;
        diceheadRoomRerollsUsed++;
        return true;
    }

    public static bool TryRollDiceheadFreeUpgrade(Random rng = null, float? fixedRoll = null, bool? campaignOverride = null)
    {
        if (!IsCampaignPassiveActive(campaignOverride)) return false;
        return ExclusivePassiveRules.RollDiceheadFreeUpgrade(ActiveCharacterId, MetaProgress.HardcoreRun, rng, fixedRoll);
    }

    public static bool HasPatricinhaFreeBar(bool? campaignOverride = null) =>
        IsCampaignPassiveActive(campaignOverride)
        && !patricinhaFreeBarUsedInRoom
        && ExclusivePassiveRules.PatricinhaHasFreeBar(ActiveCharacterId, MetaProgress.HardcoreRun);

    public static bool TryConsumePatricinhaFreeBar(bool? campaignOverride = null)
    {
        if (!HasPatricinhaFreeBar(campaignOverride)) return false;
        patricinhaFreeBarUsedInRoom = true;
        return true;
    }

    public static bool CanAdvanceShieldRegen()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.CampaignActive || gm.TutorialActive || gm.EnemySandboxActive) return false;
        if (gm.InLounge || gm.State != GameState.Playing || gm.IsSandboxEnemiesPaused) return false;
        return gm.GetTree()?.Paused != true && ShieldCharges == 0;
    }

    public static bool StepShieldRegen(float dt)
    {
        if (ShieldCharges > 0 || !ExclusivePassiveRules.IsSeguranca(ActiveCharacterId))
        {
            shieldRegenElapsed = 0f;
            return false;
        }
        int lvl = ActivePassiveLevel(ExclusivePassiveRules.SegurancaId);
        ExclusivePassiveRules.AdvanceShieldRegen(ref shieldRegenElapsed, ShieldCharges, lvl, dt, out bool regenerated);
        if (!regenerated) return false;
        ShieldCharges = 1;
        return true;
    }

    public static void Reset()
    {
        Array.Clear(drinkTimers, 0, drinkTimers.Length);
        Array.Clear(storedDrinks, 0, storedDrinks.Length);
        Array.Clear(bonuses, 0, bonuses.Length);
        Array.Clear(slotBonuses, 0, slotBonuses.Length);
        passives.Clear();
        SavedHp = null;
        SavedWeapons.Clear();
        SavedWeaponEvolutions.Clear();
        SavedSelectedWeapon = 0;
        PerfectBluffCooldownLeft = 0f;
        BloodChangeKillCount = 0;
        HouseDrinkDropCooldownLeft = 0f;
        ReviveUsed = false;
        ShieldCharges = 0;
        ResetExclusiveCounters();
        Changed?.Invoke();
    }

    /// <summary>
    /// Restaura um checkpoint de fase (issue #54): melhorias, passivas, bebidas, contadores e build do
    /// jogador. Não mexe em $, fichas ou fase — isso fica no GameManager. Chamar antes de carregar a cena.
    /// </summary>
    public static void Restore(RunCheckpointData data)
    {
        Array.Clear(drinkTimers, 0, drinkTimers.Length);
        Array.Clear(storedDrinks, 0, storedDrinks.Length);
        Array.Clear(bonuses, 0, bonuses.Length);
        Array.Clear(slotBonuses, 0, slotBonuses.Length);
        passives.Clear();
        SavedWeapons.Clear();
        SavedWeaponEvolutions.Clear();
        ShieldCharges = 0;
        ResetExclusiveCounters();

        if (data == null)
        {
            SavedHp = null;
            SavedSelectedWeapon = 0;
            PerfectBluffCooldownLeft = 0f;
            BloodChangeKillCount = 0;
            HouseDrinkDropCooldownLeft = 0f;
            ReviveUsed = false;
            Changed?.Invoke();
            return;
        }

        for (int i = 0; i < bonuses.Length && i < data.Bonuses.Length; i++) bonuses[i] = data.Bonuses[i];
        for (int slot = 0; slot < 2; slot++)
        {
            for (int idx = 0; idx < UpgradeRoll.StatsPerTarget; idx++)
            {
                int flat = slot * UpgradeRoll.StatsPerTarget + idx;
                if (flat < data.SlotBonuses.Length)
                    slotBonuses[slot, idx] = data.SlotBonuses[flat];
            }
        }
        for (int i = 0; i < drinkTimers.Length && i < data.DrinkTimers.Length; i++) drinkTimers[i] = data.DrinkTimers[i];
        for (int i = 0; i < storedDrinks.Length && i < data.StoredDrinks.Length; i++) storedDrinks[i] = data.StoredDrinks[i];
        foreach (var passive in data.Passives)
            if (Enum.IsDefined(typeof(Passive), passive)) passives.Add(passive);

        SavedHp = data.SavedHp >= 0f ? data.SavedHp : null;
        for (int i = 0; i < data.Weapons.Count; i++)
        {
            var (path, level) = data.Weapons[i];
            SavedWeapons.Add((path, level));
            SavedWeaponEvolutions.Add(data.GetWeaponEvolution(i));
        }
        SavedSelectedWeapon = data.SelectedWeapon;
        PerfectBluffCooldownLeft = Math.Max(0f, data.PerfectBluffCooldownLeft);
        BloodChangeKillCount = Math.Max(0, data.BloodChangeKillCount);
        HouseDrinkDropCooldownLeft = 0f;
        ReviveUsed = data.ReviveUsed;
        Changed?.Invoke();
    }

    /// <summary>Guarda HP atual e armas equipadas antes de trocar entre Arena e Sala de Descanso.</summary>
    public static void SavePlayerBuild()
    {
        var p = PlayerController.Instance;
        if (p == null || !Godot.GodotObject.IsInstanceValid(p)) return;
        SavedHp = p.CurrentHp;

        var ws = p.GetNodeOrNull<WeaponSystem>("WeaponSystem");
        if (ws == null || ws.Weapons.Count == 0) return;
        SavedWeapons.Clear();
        SavedWeaponEvolutions.Clear();
        for (int i = 0; i < ws.Weapons.Count; i++)
        {
            var w = ws.Weapons[i];
            if (w.Data != null && !string.IsNullOrEmpty(w.Data.ResourcePath))
            {
                SavedWeapons.Add((w.Data.ResourcePath, w.Level));
                SavedWeaponEvolutions.Add(w.Evolution);
            }
        }
        SavedSelectedWeapon = ws.Selected;
    }

    // ---------- Bebidas ----------

    public static float Efficiency =>
        ExclusivePassiveRules.IsBarman(ActiveCharacterId)
            ? ExclusivePassiveRules.BarmanEfficiency(ActivePassiveLevel(ExclusivePassiveRules.BarmanId), passives.Contains(Passive.OpenBar))
            : DrinkRules.Efficiency(MetaProgress.BarmanLevel, passives.Contains(Passive.OpenBar));

    public static float ActiveDrinkDuration =>
        ExclusivePassiveRules.IsBarman(ActiveCharacterId)
            ? ExclusivePassiveRules.BarmanDrinkDuration(ActivePassiveLevel(ExclusivePassiveRules.BarmanId))
            : DrinkRules.Duration;

    public static float TimeLeft(DrinkType t) => drinkTimers[(int)t];
    public static bool IsActive(DrinkType t) => drinkTimers[(int)t] > 0f;
    public static bool HasStoredDrink(DrinkType t) => storedDrinks[(int)t];
    public static bool AllDrinksStored => storedDrinks[0] && storedDrinks[1] && storedDrinks[2];

    /// <summary>Guarda até 1 bebida de cada tipo no inventário para uso tático em combate (Z/X/C).</summary>
    public static bool StoreDrink(DrinkType t)
    {
        if (storedDrinks[(int)t]) return false;
        storedDrinks[(int)t] = true;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Sorteia e guarda 1 bebida aleatória que ainda não esteja no inventário [Z/X/C].</summary>
    public static DrinkType? GrantRandomMissingDrink()
    {
        Span<DrinkType> missing = stackalloc DrinkType[DrinkRules.Count];
        int count = 0;
        for (int i = 0; i < DrinkRules.Count; i++)
        {
            var t = (DrinkType)i;
            if (!storedDrinks[i]) missing[count++] = t;
        }
        if (count == 0) return null;
        var chosen = missing[Rng.Next(count)];
        StoreDrink(chosen);
        return chosen;
    }

    /// <summary>Open Bar: sorteia 1 bebida aleatória que ainda não esteja guardada ao entrar em nova fase.</summary>
    public static DrinkType? GrantRandomOpenBarDrink() =>
        Has(Passive.OpenBar) ? GrantRandomMissingDrink() : null;

    /// <summary>Consome uma bebida guardada no inventário; retorna false se vazia ou se Cura com HP cheio.</summary>
    public static bool UseStoredDrink(DrinkType t)
    {
        if (!storedDrinks[(int)t]) return false;
        if (t == DrinkType.Heal && !(GameManager.Instance?.TutorialActive ?? false))
        {
            var p = PlayerController.Instance;
            if (p != null && Godot.GodotObject.IsInstanceValid(p) && p.CurrentHp >= p.MaxHp - 0.01f)
                return false;
        }
        storedDrinks[(int)t] = false;
        Consume(t);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Bebidas com duração: tipos diferentes acumulam; a mesma só reinicia a duração (30s ou 35s no Barman Nv 4+).</summary>
    public static void StartDrink(DrinkType t)
    {
        if (DrinkRules.IsTimed(t)) drinkTimers[(int)t] = ActiveDrinkDuration;
    }

    /// <summary>Efeito completo de beber (Bar ou drop): cura imediata ou inicia o buff.</summary>
    public static void Consume(DrinkType t)
    {
        bool damageActiveBefore = IsActive(DrinkType.Damage);
        bool speedActiveBefore = IsActive(DrinkType.Speed);
        AchievementEngine.OnDrinkConsumed(t, damageActiveBefore, speedActiveBefore);
        AudioManager.Instance?.PlayDrink();
        if (t == DrinkType.Heal)
        {
            var p = PlayerController.Instance;
            if (p != null && Godot.GodotObject.IsInstanceValid(p)) p.Heal(p.MaxHp * DrinkRules.EffectiveHealFraction(Efficiency));
            return;
        }
        StartDrink(t);
    }

    /// <summary>Chamado pelo GameManager durante a partida; na Sala de Descanso, tickDrinks = false preserva a duração das bebidas sem congelar o cooldown de Blefe Perfeito.</summary>
    public static void Tick(float dt, bool tickDrinks = true)
    {
        if (tickDrinks)
        {
            for (int i = 0; i < drinkTimers.Length; i++)
                if (drinkTimers[i] > 0f) drinkTimers[i] = Math.Max(0f, drinkTimers[i] - dt);
        }
        if (PerfectBluffCooldownLeft > 0f)
            PerfectBluffCooldownLeft = Math.Max(0f, PerfectBluffCooldownLeft - dt);
        if (HouseDrinkDropCooldownLeft > 0f)
            HouseDrinkDropCooldownLeft = Math.Max(0f, HouseDrinkDropCooldownLeft - dt);
        if (tickDrinks && CanAdvanceShieldRegen())
            StepShieldRegen(dt);
    }

    /// <summary>
    /// Drink da Casa (#115): +5% de chance de dropar bebida extra em abates dentro da poça,
    /// respeitando teto rígido de 1 drop extra a cada 8,0s (nunca em Bosses).
    /// </summary>
    public static bool TryRollHouseDrinkBonusDrop(bool isBoss, Random rng = null, float? fixedRoll = null)
    {
        if (isBoss || HouseDrinkDropCooldownLeft > 0f) return false;
        float roll = fixedRoll ?? (float)(rng ?? Rng).NextDouble();
        if (roll >= WeaponEvolutionCatalog.HouseDrinkBonusDropChance) return false;
        HouseDrinkDropCooldownLeft = WeaponEvolutionCatalog.HouseDrinkBonusDropCooldownSeconds;
        return true;
    }

    /// <summary>
    /// Mixologia Nv 5 (#127): +5% de chance de dropar bebida em abates de inimigos comuns dentro
    /// de qualquer poça do Coquetel Molotov (nunca em Bosses, Tutorial ou Sandbox).
    /// </summary>
    public static bool TryRollBarmanPuddleBonusDrop(bool isBoss, Random rng = null, float? fixedRoll = null, bool? campaignOverride = null)
    {
        if (isBoss || !IsCampaignPassiveActive(campaignOverride)) return false;
        float chance = ExclusivePassiveRules.BarmanPuddleDrinkDropChance(ActiveCharacterId, MetaProgress.HardcoreRun);
        if (chance <= 0f) return false;
        float roll = fixedRoll ?? (float)(rng ?? Rng).NextDouble();
        return roll < chance;
    }

    /// <summary>
    /// Avalia Drink da Casa (#115) e Mixologia Nv 5 (#127) garantindo no máximo 1 bebida extra por abate.
    /// </summary>
    public static bool TryRollPuddleBonusDrink(
        bool isBoss,
        bool inHouseDrinkPuddle,
        bool inAnyPuddle,
        Random rng = null,
        float? houseRoll = null,
        float? barmanRoll = null,
        bool? campaignOverride = null)
    {
        if (isBoss) return false;
        bool houseHit = inHouseDrinkPuddle && TryRollHouseDrinkBonusDrop(isBoss, rng, houseRoll);
        if (houseHit) return true;
        return inAnyPuddle && TryRollBarmanPuddleBonusDrop(isBoss, rng, barmanRoll, campaignOverride);
    }

    // ---------- Melhorias (Caça-níquel de Melhorias) ----------

    public static float Bonus(UpgradeStat s) => bonuses[(int)s];

    /// <summary>Bônus exclusivo do slot (sem somar o bônus global de <c>bonuses[]</c>); usado na serialização de checkpoint.</summary>
    public static float RawSlotBonus(int slotIndex, UpgradeStat s)
    {
        int weaponStatIdx = (int)s - UpgradeRoll.StatsPerTarget;
        if (weaponStatIdx < 0 || weaponStatIdx >= UpgradeRoll.StatsPerTarget) return 0f;
        int clampedSlot = Math.Clamp(slotIndex, 0, 1);
        return slotBonuses[clampedSlot, weaponStatIdx];
    }

    public static float SlotBonus(int slotIndex, UpgradeStat s)
    {
        int weaponStatIdx = (int)s - UpgradeRoll.StatsPerTarget;
        if (weaponStatIdx < 0 || weaponStatIdx >= UpgradeRoll.StatsPerTarget) return 0f;
        int clampedSlot = Math.Clamp(slotIndex, 0, 1);
        return bonuses[(int)s] + slotBonuses[clampedSlot, weaponStatIdx];
    }

    /// <summary>Ajuste direto sem escala 0,75x para o painel de atributos do Modo Sandbox.</summary>
    public static void AddRawBonus(UpgradeStat stat, float delta)
    {
        bonuses[(int)stat] = Math.Max(0f, bonuses[(int)stat] + delta);
        Changed?.Invoke();
    }

    public static void ApplyUpgrade(UpgradeResult r)
    {
        float delta = UpgradeRoll.EffectiveFraction(r.Stat, r.Percent);
        int weaponStatIdx = (int)r.Stat - UpgradeRoll.StatsPerTarget;
        if (weaponStatIdx >= 0 && weaponStatIdx < UpgradeRoll.StatsPerTarget &&
            (r.Target == UpgradeTarget.WeaponSlot1 || r.Target == UpgradeTarget.WeaponSlot2))
        {
            slotBonuses[UpgradeRoll.SlotIndexOf(r.Target), weaponStatIdx] += delta;
        }
        else
        {
            bonuses[(int)r.Stat] += delta;
        }
        Changed?.Invoke();
    }

    // ---------- Passivas (Mesa de Roleta) ----------

    public static bool Has(Passive p) => passives.Contains(p);

    public static void AddPassive(Passive p)
    {
        if (!passives.Add(p)) return;
        if (p == Passive.BlefePerfeito) PerfectBluffCooldownLeft = 0f;
        CodexProgress.RecordPassive(p);
        Changed?.Invoke();
    }

    public static void RemovePassive(Passive p)
    {
        if (passives.Remove(p)) Changed?.Invoke();
    }

    /// <summary>Blefe Perfeito: consome a carga pronta ao iniciar o dash e inicia recarga de 15s.</summary>
    public static bool TryConsumePerfectBluff()
    {
        if (!IsPerfectBluffReady) return false;
        PerfectBluffCooldownLeft = PassiveRules.PerfectBluffCooldown;
        return true;
    }

    /// <summary>Troco em Sangue: 4% por Dourado e 4% a cada 20 inimigos comuns abatidos (killWeight=2 no Bastão de Choque).</summary>
    public static float RegisterKillForBloodChange(bool isGolden, int killWeight = 1)
    {
        if (!Has(Passive.TrocoEmSangue)) return 0f;
        int weight = Math.Max(1, killWeight);
        if (isGolden) return PassiveRules.BloodChangeGoldenHeal * weight;
        BloodChangeKillCount += weight;
        float totalHeal = 0f;
        while (BloodChangeKillCount >= PassiveRules.BloodChangeCommonKills)
        {
            BloodChangeKillCount -= PassiveRules.BloodChangeCommonKills;
            totalHeal += PassiveRules.BloodChangeCommonHeal;
        }
        return totalHeal;
    }

    /// <summary>Sangue Frio: até +30% de cadência e +25% de movimento conforme o HP do jogador cai.</summary>
    public static float ColdBloodFireRateBonus
    {
        get
        {
            if (!Has(Passive.SangueFrio)) return 0f;
            var p = PlayerController.Instance;
            if (p == null || !Godot.GodotObject.IsInstanceValid(p)) return 0f;
            return PassiveRules.ColdBloodFireRateBonus(p.CurrentHp, p.MaxHp);
        }
    }

    public static float ColdBloodMoveBonus
    {
        get
        {
            if (!Has(Passive.SangueFrio)) return 0f;
            var p = PlayerController.Instance;
            if (p == null || !Godot.GodotObject.IsInstanceValid(p)) return 0f;
            return PassiveRules.ColdBloodMoveBonus(p.CurrentHp, p.MaxHp);
        }
    }

    // ---------- Derivados lidos pelo combate ----------

    /// <summary>Soma dos bônus de dano da run (melhorias do slot + Bebida de Dano).</summary>
    public static float WeaponDamageBonus(int slotIndex) =>
        SlotBonus(slotIndex, UpgradeStat.Damage) + (IsActive(DrinkType.Damage) ? DrinkRules.EffectiveDamageBonus(Efficiency) : 0f);

    public static float DamageBonus => WeaponDamageBonus(0);

    public static float DrinkCritChance => IsActive(DrinkType.Damage) ? DrinkRules.DamageCritChanceBase : 0f;

    public static float DrinkReloadMultiplier =>
        IsActive(DrinkType.Speed) ? Math.Max(0.50f, 1f - DrinkRules.EffectiveReloadReduction(Efficiency)) : 1f;

    public static float FireRateMultiplierFor(float coldBloodFireRateBonus) =>
        1f + (IsActive(DrinkType.Speed) ? DrinkRules.EffectiveFireRateBonus(Efficiency) : 0f) + Math.Max(0f, coldBloodFireRateBonus);

    public static float MoveSpeedMultiplierFor(float coldBloodMoveBonus)
    {
        float permanent = Math.Min(MaxMoveSpeedMultiplier, 1f + Bonus(UpgradeStat.MoveSpeed));
        float drinkSpeed = IsActive(DrinkType.Speed) ? DrinkRules.EffectiveMoveBonus(Efficiency) : 0f;
        return Math.Min(MaxDrinkMoveSpeedMultiplier, permanent + Math.Max(0f, coldBloodMoveBonus) + drinkSpeed);
    }

    public static float FireRateMultiplier => FireRateMultiplierFor(ColdBloodFireRateBonus);
    public static float MoveSpeedMultiplier => MoveSpeedMultiplierFor(ColdBloodMoveBonus);

    public static float DashCooldownMultiplier => Math.Max(MinDashCooldownMultiplier, 1f / (1f + Math.Max(0f, Bonus(UpgradeStat.DashCooldown))));
    public static float WeaponMagazineMultiplier(int slotIndex) => 1f + SlotBonus(slotIndex, UpgradeStat.Magazine);
    public static float MagazineMultiplier => WeaponMagazineMultiplier(0);
    public static float PermanentWeaponReloadMultiplier(int slotIndex) =>
        Math.Max(MinTimeMultiplier, 1f / (1f + Math.Max(0f, SlotBonus(slotIndex, UpgradeStat.Reload))));
    public static float WeaponReloadMultiplier(int slotIndex) =>
        Math.Max(MinTimeMultiplier, PermanentWeaponReloadMultiplier(slotIndex) * DrinkReloadMultiplier);
    public static float ReloadMultiplier => WeaponReloadMultiplier(0);
    public static float MaxHpBonus => Bonus(UpgradeStat.MaxHp);

    /// <summary>Verdadeiro quando o stat já atingiu o teto/piso permanente e não deve ser sorteado (5.1).</summary>
    public static bool IsStatAtCap(UpgradeTarget target, UpgradeStat stat) => stat switch
    {
        UpgradeStat.MoveSpeed => Bonus(UpgradeStat.MoveSpeed) >= MaxMoveSpeedMultiplier - 1f - 0.0001f,
        UpgradeStat.DashCooldown => DashCooldownMultiplier <= MinDashCooldownMultiplier + 0.0001f,
        UpgradeStat.Reload => PermanentWeaponReloadMultiplier(UpgradeRoll.SlotIndexOf(target)) <= MinTimeMultiplier + 0.0001f,
        _ => false,
    };
}
