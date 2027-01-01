using System;
using System.Collections.Generic;

/// <summary>Origem lógica de dano aplicado a um inimigo para avaliação precisa das conquistas (#130).</summary>
public enum EnemyDamageSource
{
    Unknown = 0,
    /// <summary>Poça aliada do Coquetel Molotov ou Drink da Casa (incluindo 1,0s de dano residual).</summary>
    MolotovPuddle = 1,
    /// <summary>Cassetete Tático ou onda frontal do Bastão de Choque.</summary>
    MeleeArc = 2,
    /// <summary>Qualquer outra arma do jogador (balística, bomba, mina, molotov impacto, boomerang, laser, etc.).</summary>
    OtherWeapon = 3,
    /// <summary>Efeito passivo (Efeito Dominó, Mão Quente) ou hazard da arena.</summary>
    PassiveOrHazard = 4,
}

/// <summary>
/// Motor central de avaliação das 21 Conquistas do Checkpoint 8 e dos 3 contadores de desbloqueio gratuito (#130/#125).
/// Mantém o estado efêmero da run (bebidas usadas, reciclagens, luta de boss sem dano, dano por arma na Máquina)
/// e delega persistência/isolamento estrito para <see cref="CodexProgress"/>.
/// </summary>
public static class AchievementEngine
{
    public static int RunDrinksUsed { get; private set; }
    public static int RunRecycleCount { get; private set; }
    public static BossKind ActiveBossKind { get; private set; } = BossKind.None;
    public static bool TookDamageDuringBossFight { get; private set; }
    public static bool ActiveBossReiValidLevels { get; private set; }
    public static bool MaquinaDamagedByMelee { get; private set; }
    public static bool MaquinaDamagedByOtherWeapon { get; private set; }

    static string CurrentCharacterId =>
        GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.SelectedCharacterId)
            ? GameManager.Instance.SelectedCharacterId
            : "dicehead";

    static IReadOnlyList<WeaponInstance> CurrentWeapons =>
        PlayerController.Instance?.GetNodeOrNull<WeaponSystem>("WeaponSystem")?.Weapons;

    /// <summary>Zera todo estado efêmero ao iniciar nova run, tutorial, sandbox ou voltar ao menu.</summary>
    public static void ResetRunState()
    {
        RunDrinksUsed = 0;
        RunRecycleCount = 0;
        ResetBossFightTracking();
    }

    /// <summary>Restaura os contadores persistidos no checkpoint de run (CONTINUAR).</summary>
    public static void RestoreFromCheckpoint(int drinksUsed, int recycleCount)
    {
        RunDrinksUsed = Math.Max(0, drinksUsed);
        RunRecycleCount = Math.Max(0, recycleCount);
        ResetBossFightTracking();
    }

    /// <summary>Zera o rastreamento de luta contra Boss (ao iniciar fase, sair de arena ou resetar).</summary>
    public static void ResetBossFightTracking()
    {
        ActiveBossKind = BossKind.None;
        TookDamageDuringBossFight = false;
        ActiveBossReiValidLevels = false;
        MaquinaDamagedByMelee = false;
        MaquinaDamagedByOtherWeapon = false;
    }

    public static BossKind BossKindFromEnemy(EnemyData data)
    {
        if (data == null || !data.IsBoss) return BossKind.None;
        return data.Behavior switch
        {
            EnemyBehavior.Rainha => BossKind.Rainha,
            EnemyBehavior.Rei => BossKind.Rei,
            EnemyBehavior.MaquinaCacaNiquel => BossKind.MaquinaCacaNiquel,
            _ => BossKind.None,
        };
    }

    /// <summary>Regra pura de *Quebrando a Banca*: HP atual positivo e estritamente abaixo de 20% do máximo.</summary>
    public static bool IsBelowHpFraction(float currentHp, float maxHp, float maxFraction = AchievementCatalog.QuebrandoABancaMaxHpFraction) =>
        currentHp > 0f && maxHp > 0f && currentHp < maxHp * maxFraction;

    /// <summary>Regra pura de *Com a Cara e a Coragem*: ao menos 1 arma equipada e todas em Nv <= maxLevel.</summary>
    public static bool AreAllWeaponsAtMostLevel(IReadOnlyList<WeaponInstance> weapons, int maxLevel = AchievementCatalog.CaraECoragemMaxWeaponLevel)
    {
        if (weapons == null || weapons.Count == 0) return false;
        for (int i = 0; i < weapons.Count; i++)
            if (weapons[i] == null || weapons[i].Level > maxLevel) return false;
        return true;
    }

    /// <summary>Regra pura de *Full Metal Jackpot*: 2 armas Douradas (Nv 10) equipadas simultaneamente.</summary>
    public static bool HasTwoGoldenWeapons(
        IReadOnlyList<WeaponInstance> weapons,
        IReadOnlyList<(string Path, int Level)> savedFallback = null)
    {
        if (weapons != null && weapons.Count > 0)
        {
            int golden = 0;
            for (int i = 0; i < weapons.Count; i++)
                if (weapons[i] != null && weapons[i].IsGolden) golden++;
            return golden >= 2;
        }
        if (savedFallback != null && savedFallback.Count >= 2)
        {
            int golden = 0;
            for (int i = 0; i < savedFallback.Count; i++)
                if (savedFallback[i].Level >= WeaponInstance.MaxLevel) golden++;
            return golden >= 2;
        }
        return false;
    }

    // =========================================================================
    // Gatilhos de Combate, Bosses e Run
    // =========================================================================

    /// <summary>1. Alquimista do Cassino: 1ª Evolução de Arma em partida válida.</summary>
    public static void OnWeaponEvolved(WeaponEvolutionId id, string codexPath = null)
    {
        if (id == WeaponEvolutionId.None || !CodexProgress.CanRecordAchievement) return;
        CodexProgress.RecordAchievement("ach_alquimista_do_cassino", codexPath);
    }

    /// <summary>Inicia o rastreamento de luta contra um Chefe de Ato (Intocável, Manutenção Preventiva, Com a Cara e a Coragem).</summary>
    public static void OnBossSpawned(BossKind kind, IReadOnlyList<WeaponInstance> weapons = null)
    {
        ActiveBossKind = kind;
        TookDamageDuringBossFight = false;
        MaquinaDamagedByMelee = false;
        MaquinaDamagedByOtherWeapon = false;
        ActiveBossReiValidLevels = kind == BossKind.Rei && AreAllWeaponsAtMostLevel(weapons ?? CurrentWeapons);
    }

    /// <summary>Chamado em PlayerController.TakeDamage SOMENTE quando o golpe reduz HP real (após Blefe Perfeito e Escudo).</summary>
    public static void OnPlayerTookRealDamage()
    {
        if (ActiveBossKind != BossKind.None)
            TookDamageDuringBossFight = true;
    }

    /// <summary>Registra a origem de dano real (> 0) aplicado a um Boss para *Manutenção Preventiva*.</summary>
    public static void OnBossDamaged(EnemyData bossData, EnemyDamageSource source)
    {
        if (BossKindFromEnemy(bossData) != BossKind.MaquinaCacaNiquel) return;
        if (source == EnemyDamageSource.MeleeArc)
            MaquinaDamagedByMelee = true;
        else if (source == EnemyDamageSource.OtherWeapon || source == EnemyDamageSource.MolotovPuddle)
            MaquinaDamagedByOtherWeapon = true;
    }

    /// <summary>
    /// Avalia conquistas e contadores acionados ao abater um inimigo ou chefe.
    /// Deve ser chamado ANTES de qualquer cura pós-abate (para avaliar HP real de *Quebrando a Banca*).
    /// </summary>
    public static void OnEnemyKilled(
        EnemyData data,
        EnemyDamageSource lastDamageSource,
        float playerHpBeforeHeal,
        float playerMaxHp,
        string characterId = null,
        IReadOnlyList<WeaponInstance> weapons = null,
        string codexPath = null)
    {
        if (data == null || !CodexProgress.CanRecordAchievement) return;
        string charId = characterId ?? CurrentCharacterId;

        // Missão gratuita #125: Hora Extra (Segurança) — 3.000 inimigos abatidos.
        CodexProgress.AddGlobalCounter("enemies_killed_total", 1, codexPath);

        // 9. Dose Letal (Barman): 150 inimigos abatidos por poça do Coquetel Molotov / Drink da Casa (inclui residual).
        if (lastDamageSource == EnemyDamageSource.MolotovPuddle && charId == "barman")
            CodexProgress.AddAchievementProgress("ach_dose_letal", 1, codexPath);

        if (!data.IsBoss) return;

        BossKind boss = BossKindFromEnemy(data);
        var activeWeapons = weapons ?? CurrentWeapons;

        switch (boss)
        {
            case BossKind.Rainha:
                // 2. Cortem a Cabeça!
                CodexProgress.RecordAchievement("ach_cortem_a_cabeca", codexPath);
                break;

            case BossKind.Rei:
                // 3. Plataforma Nova
                CodexProgress.RecordAchievement("ach_plataforma_nova", codexPath);
                // 14. Quebrando a Banca (Segurança com < 20% HP)
                if (charId == "seguranca" && IsBelowHpFraction(playerHpBeforeHeal, playerMaxHp))
                    CodexProgress.RecordAchievement("ach_quebrando_a_banca", codexPath);
                // 19. Com a Cara e a Coragem (Rei Tigre carregando armas Nv <= 2)
                bool validStart = ActiveBossKind != BossKind.Rei || ActiveBossReiValidLevels;
                if (validStart && AreAllWeaponsAtMostLevel(activeWeapons))
                    CodexProgress.RecordAchievement("ach_cara_e_a_coragem", codexPath);
                break;

            case BossKind.MaquinaCacaNiquel:
                // 4. Fora de Serviço
                CodexProgress.RecordAchievement("ach_fora_de_servico", codexPath);
                // 15. A Casa Sempre Vence (Secreta — Dicehead)
                if (charId == "dicehead")
                    CodexProgress.RecordAchievement("ach_casa_sempre_vence", codexPath);
                // 18. Manutenção Preventiva (Secreta — dano apenas com Cassetete Tático / Bastão de Choque)
                if (MaquinaDamagedByMelee && !MaquinaDamagedByOtherWeapon)
                    CodexProgress.RecordAchievement("ach_manutencao_preventiva", codexPath);
                break;
        }

        // 5. Intocável: derrotar qualquer Chefe de Ato sem sofrer dano real ao HP.
        if (boss != BossKind.None && !TookDamageDuringBossFight)
            CodexProgress.RecordAchievement("ach_intocavel", codexPath);

        ResetBossFightTracking();
    }

    /// <summary>7. Primeira Aposta (Ato 1 / F5) e 8. Rodada Dupla (Ato 2 / F10) com Dicehead.</summary>
    public static void OnStageCleared(int stage, string characterId = null, string codexPath = null)
    {
        if (!CodexProgress.CanRecordAchievement) return;
        string charId = characterId ?? CurrentCharacterId;
        if (charId != "dicehead") return;

        if (stage == 5)
            CodexProgress.RecordAchievement("ach_primeira_aposta", codexPath);
        else if (stage == 10)
            CodexProgress.RecordAchievement("ach_rodada_dupla", codexPath);
    }

    /// <summary>
    /// 6. Sem Rede de Segurança (Hardcore F15), 10. Clientes Satisfeitos (Barman F15 + 10+ bebidas)
    /// e 21. Full Metal Jackpot (Vitória com 2 Armas Douradas Nv 10).
    /// </summary>
    public static void OnRunVictory(
        int stage,
        bool isHardcore,
        string characterId = null,
        IReadOnlyList<WeaponInstance> weapons = null,
        IReadOnlyList<(string Path, int Level)> savedFallback = null,
        string codexPath = null)
    {
        if (!CodexProgress.CanRecordAchievement) return;
        string charId = characterId ?? CurrentCharacterId;

        if (stage >= CampaignRules.TotalStages && isHardcore)
            CodexProgress.RecordAchievement("ach_sem_rede_seguranca", codexPath);

        if (stage >= CampaignRules.TotalStages && charId == "barman" && RunDrinksUsed >= AchievementCatalog.ClientesSatisfeitosMinDrinks)
            CodexProgress.RecordAchievement("ach_clientes_satisfeitos", codexPath);

        if (HasTwoGoldenWeapons(weapons ?? CurrentWeapons, savedFallback ?? RunState.SavedWeapons))
            CodexProgress.RecordAchievement("ach_full_metal_jackpot", codexPath);
    }

    /// <summary>11. Troco em Dobro (Patricinha): juntar 600 $ em uma única run (durante a run ou no Cash Out).</summary>
    public static void OnRunDollarsChanged(int runDollars, string characterId = null, string codexPath = null)
    {
        if (!CodexProgress.CanRecordAchievement) return;
        string charId = characterId ?? CurrentCharacterId;
        if (charId == "patricinha" && runDollars >= AchievementCatalog.TrocoEmDobroTargetDollars)
            CodexProgress.RecordAchievement("ach_troco_em_dobro", codexPath);
    }

    // =========================================================================
    // Gatilhos de Bebidas, Estações, Combate Especial e Loja
    // =========================================================================

    /// <summary>Missão gratuita #125: Cliente Recorrente (Barman) — comprar 50 bebidas no Balcão do Bar.</summary>
    public static void OnDrinkBought(string codexPath = null)
    {
        if (!CodexProgress.CanRecordAchievement) return;
        CodexProgress.AddGlobalCounter("drinks_bought_total", 1, codexPath);
    }

    /// <summary>
    /// Rastreia bebidas usadas na run (Clientes Satisfeitos) e avalia 16. Alcoolizado (Secreta):
    /// Barman + Open Bar consumindo Cura enquanto Dano e Velocidade estiverem ativos simultaneamente.
    /// </summary>
    public static void OnDrinkConsumed(
        DrinkType drink,
        bool damageActiveBefore,
        bool speedActiveBefore,
        string characterId = null,
        bool? hasOpenBar = null,
        string codexPath = null)
    {
        RunDrinksUsed++;
        if (!CodexProgress.CanRecordAchievement) return;

        string charId = characterId ?? CurrentCharacterId;
        bool openBar = hasOpenBar ?? RunState.Has(Passive.OpenBar);
        if (drink == DrinkType.Heal && charId == "barman" && openBar && damageActiveBefore && speedActiveBefore)
            CodexProgress.RecordAchievement("ach_alcoolizado", codexPath);
    }

    /// <summary>12. Herdeira (Patricinha): registra arma única confirmada no Caça-Níquel de Armas (X/22).</summary>
    public static void OnWeaponPurchased(WeaponData weapon, string characterId = null, string codexPath = null)
    {
        if (weapon == null || !CodexProgress.CanRecordAchievement) return;
        string charId = characterId ?? CurrentCharacterId;
        if (charId != "patricinha") return;
        string weaponId = CodexCatalog.WeaponIdFor(weapon);
        if (!string.IsNullOrEmpty(weaponId))
            CodexProgress.RecordHerdeiraItem(weaponId, codexPath);
    }

    /// <summary>12. Herdeira (Patricinha): registra passiva única escolhida na Mesa de Roleta (X/22).</summary>
    public static void OnPassivePurchased(Passive passive, string characterId = null, string codexPath = null)
    {
        if (!CodexProgress.CanRecordAchievement) return;
        string charId = characterId ?? CurrentCharacterId;
        if (charId != "patricinha") return;
        string passiveId = CodexCatalog.PassiveIdFor(passive);
        if (!string.IsNullOrEmpty(passiveId))
            CodexProgress.RecordHerdeiraItem(passiveId, codexPath);
    }

    /// <summary>20. Reciclagem (Secreta): usar o botão Reciclar Giro 3× na mesma run.</summary>
    public static void OnWeaponSlotRecycled(string codexPath = null)
    {
        RunRecycleCount++;
        if (!CodexProgress.CanRecordAchievement) return;
        if (RunRecycleCount >= AchievementCatalog.ReciclagemTargetCount)
            CodexProgress.RecordAchievement("ach_reciclagem", codexPath);
    }

    /// <summary>13. Linha de Frente (Segurança): cortar 100 projéteis inimigos com o Cassetete Tático (acumulado).</summary>
    public static void OnProjectilesCut(int count, string characterId = null, string codexPath = null)
    {
        if (count <= 0 || !CodexProgress.CanRecordAchievement) return;
        string charId = characterId ?? CurrentCharacterId;
        if (charId == "seguranca")
            CodexProgress.AddAchievementProgress("ach_linha_de_frente", count, codexPath);
    }

    /// <summary>Missão gratuita #125: Cartão Sem Limite (Patricinha) — gastar 3.000 $ na Loja (acumulado).</summary>
    public static void OnShopDollarsSpent(int spentDollars, string codexPath = null)
    {
        if (spentDollars <= 0 || !CodexProgress.CanRecordAchievement) return;
        CodexProgress.AddGlobalCounter("shop_dollars_spent_total", spentDollars, codexPath);
    }

    /// <summary>
    /// 17. Cartão Black (Secreta): todas as Passivas Globais da Loja (Camada 1) e a Passiva Exclusiva
    /// de ao menos um personagem no nível máximo (Nv 5). Contrato pronto para integração direta com #128.
    /// </summary>
    public static bool EvaluateShopMaxLevels(bool allGlobalPassivesMaxed, bool anyCharacterPassiveMaxed, string codexPath = null)
    {
        if (!allGlobalPassivesMaxed || !anyCharacterPassiveMaxed || !CodexProgress.CanRecordAchievement)
            return false;
        return CodexProgress.RecordAchievement("ach_cartao_black", codexPath);
    }
}
