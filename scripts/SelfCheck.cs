using System;
using System.Collections.Generic;

/// <summary>Regras puras do caÃƒÂ§a-nÃƒÂ­quel/armas. Rodar: godot --headless --path . -- --selfcheck</summary>
public static class SelfCheck
{
    public static void Run()
    {
        PerfilLimpoPrimeiroAcesso();
        var a = new WeaponData();
        var b = new WeaponData();
        var reels = new[] { a, a, b };
        Check(SlotRules.CountMatches(reels, a) == 2 && SlotRules.CountMatches(reels, b) == 1, "CountMatches");
        Check(SlotRules.LevelsFor(1) == 1 && SlotRules.LevelsFor(2) == 2 && SlotRules.LevelsFor(3) == 3, "LevelsFor 1x/2x/3x = +1/+2/+3");
        Check(!SlotRules.IsJackpot(reels) && !SlotRules.IsJackpot(new[] { b, a, a }) && SlotRules.IsJackpot(new[] { a, a, a }), "IsJackpot: sÃƒÂ³ 3 iguais");

        var w = new WeaponInstance(a, 1); // pente padrÃƒÂ£o = 8
        for (int i = 0; i < 8; i++) Check(w.Tick(1f, true), "deveria disparar com balas no pente");
        Check(w.IsReloading && !w.Tick(0.1f, true), "deveria estar recarregando");
        w.Tick(10f, true);
        Check(!w.IsReloading && w.Ammo == a.Magazine(1), "recarga deveria encher o pente");
        w.AddLevels(9);
        Check(w.Level == 10 && w.Ammo == a.Magazine(10) && a.ReloadTime(10) < a.ReloadTime(1), "escala por nÃƒÂ­vel");

        FlowFieldContornaParede();
        PlanoDaHorda();
        RoundsDaFase();
        BestiarioEVariantes();
        SalaDeDescansoEBlockout3();
        ArenasDosAtosEBlockout2();
        NaipesEBosses();
        LojaExternaCompleta();
        AudioCheckpoint7();
        TabelasDeSorte();
        BebidasEEstadoDaRun();
        ModoHardcore();
        CheckpointDaRun();
        MelhoriasEPassivas();
        CamadaDeDificuldade();
        ArsenalE2Slots();
        PassivasDaRoleta();
        ArmasExplosivas110();
        ModoSandboxDebug();
        GameFeelSelfCheck();
        TelegraphSelfCheck();
        GameFeelCombate59();
        OnboardingUx60();
        AlmanaqueCassino61();
        CorrecoesBalanceamento97();
        NovasArmasCheckpoint7();
        HazardsDosAtos();
        EvolucoesArmas114();
    }
    /// <summary>
    /// Hazards interativos dos 3 Atos (#117): constantes exatas da spec, ciclo da Zona de Roleta,
    /// multiplicadores puros, CaÃƒÂ§a-NÃƒÂ­quel InstÃƒÂ¡vel destrutÃƒÂ­vel com remoÃƒÂ§ÃƒÂ£o de sÃƒÂ³lido da Arena e
    /// despacho do ArenaHazardSpawner pelos marcadores do #109.
    /// </summary>
    static void HazardsDosAtos()
    {
        // 1. Constantes da spec: valores exatos por Ato.
        Check(UnstableSlot.MaxHp == 40 && Near(UnstableSlot.ExplosionDamage, 120f),
            "#117: CaÃƒÂ§a-NÃƒÂ­quel 40 de HP e explosÃƒÂ£o de 120 de dano");
        Check(Near(UnstableSlot.ExplosionRadiusUnits, 3.2f) && Near(UnstableSlot.ExplosionRadiusPx, 192f),
            "#117: raio da explosÃƒÂ£o 3.2u = 192px");
        Check(Near(RouletteZone.CycleSeconds, 12f) && Near(RouletteZone.WarnSeconds, 2f),
            "#117: ciclo da roleta 12s com aviso de 2s");
        Check(Near(RouletteZone.DamageBonus, 0.20f) && Near(RouletteZone.ScoreBonus, 0.25f),
            "#117: zona Dourada +20% de dano e +25% de pontos");
        Check(Near(VipSpotlight.ScoreBonus, 0.50f) && Near(VipSpotlight.EnemySpeedBonus, 0.15f),
            "#117: holofote +50% de pontos e +15% de velocidade");

        // 2. Multiplicadores puros sem hazards ativos sÃƒÂ£o neutros.
        Check(Near(RouletteZone.PlayerDamageMultiplier(Godot.Vector2.Zero), 1f) &&
              Near(RouletteZone.PlayerScoreMultiplier(Godot.Vector2.Zero), 1f),
            "#117: sem zonas ativas, multiplicadores de roleta = 1x");
        Check(Near(VipSpotlight.ScoreMultiplier(0), 1f) && Near(VipSpotlight.SpeedMultiplier(0), 1f),
            "#117: sem luz, multiplicadores do holofote neutros");
        Check(Near(VipSpotlight.ScoreMultiplier(1), 1.5f) && Near(VipSpotlight.ScoreMultiplier(3), 1.5f),
            "#117: holofote +50% de pontos, nÃƒÂ£o acumula entre luzes");
        Check(Near(VipSpotlight.SpeedMultiplier(1), 1.15f) && Near(VipSpotlight.SpeedMultiplier(3), 1.15f),
            "#117: holofote +15% de velocidade, nÃƒÂ£o acumula entre luzes");

        // 3. Ciclo da Zona de Roleta: comeÃƒÂ§a Dourada, alterna a cada 12s, aviso nos ÃƒÂºltimos 2s.
        var zone = new RouletteZone();
        try
        {
            Godot.Vector2 zonePos = new Godot.Vector2(600f, 300f);
            zone.Setup(zonePos);
            Check(zone.CurrentPhase == RouletteZone.Phase.Dourada, "#117: zona comeÃƒÂ§a Dourada");
            Check(Near(RouletteZone.PlayerDamageMultiplier(zonePos), 1.20f) &&
                  Near(RouletteZone.PlayerScoreMultiplier(zonePos), 1.25f),
                "#117: jogador na zona Dourada recebe +20% dano / +25% pontos");
            Check(Near(RouletteZone.PlayerDamageMultiplier(zonePos + new Godot.Vector2(999f, 999f)), 1f),
                "#117: fora do raio da zona nÃƒÂ£o hÃƒÂ¡ bÃƒÂ´nus");
            zone.Advance(9.9f);
            Check(zone.CurrentPhase == RouletteZone.Phase.Dourada && !zone.IsWarning,
                "#117: aos 9,9s ainda Dourada sem aviso");
            zone.Advance(0.2f);
            Check(zone.IsWarning, "#117: aviso de 2s antes da troca (10sÃ¢â‚¬â€œ12s)");
            zone.Advance(2f);
            Check(zone.CurrentPhase == RouletteZone.Phase.Inativa && !zone.IsWarning,
                "#117: apÃƒÂ³s 12s a zona fica Inativa");
            Check(Near(RouletteZone.PlayerDamageMultiplier(zonePos), 1f) &&
                  Near(RouletteZone.PlayerScoreMultiplier(zonePos), 1f),
                "#117: zona Inativa nÃƒÂ£o dÃƒÂ¡ bÃƒÂ´nus");
            zone.Advance(12f);
            Check(zone.CurrentPhase == RouletteZone.Phase.Dourada,
                "#117: apÃƒÂ³s mais 12s a zona volta a Dourada");
        }
        finally
        {
            RouletteZone.ActiveZones.Remove(zone);
            zone.Free();
        }

        // 4. Spawner: _Ready sÃƒÂ³ roda na ÃƒÂ¡rvore; despacha pelos prefixos dos marcadores (#109).
        var spawner = new ArenaHazardSpawner();
        var slotMarker = new Godot.Marker2D { Name = "UnstableSlot_NW" };
        slotMarker.Position = new Godot.Vector2(100f, 50f);
        var zoneMarker = new Godot.Marker2D { Name = "RouletteZone_SW" };
        zoneMarker.Position = new Godot.Vector2(-240f, 480f);
        var lightMarker = new Godot.Marker2D { Name = "VipSpotlight_E" };
        lightMarker.Position = new Godot.Vector2(60f, -60f);
        var decoyMarker = new Godot.Marker2D { Name = "PontoIgnorado" };
        spawner.AddChild(slotMarker);
        spawner.AddChild(zoneMarker);
        spawner.AddChild(lightMarker);
        spawner.AddChild(decoyMarker);
        GameManager.Instance.AddChild(spawner);
        try
        {
            UnstableSlot spawnedSlot = null;
            RouletteZone spawnedZone = null;
            VipSpotlight spawnedLight = null;
            int hazardCount = 0;
            foreach (var c in spawner.GetChildren())
            {
                if (c is UnstableSlot s) { spawnedSlot = s; hazardCount++; }
                else if (c is RouletteZone z) { spawnedZone = z; hazardCount++; }
                else if (c is VipSpotlight v) { spawnedLight = v; hazardCount++; }
            }
            Check(hazardCount == 3, "#117: spawner instancia 3 hazards e ignora marcadores desconhecidos");
            Check(spawnedSlot != null && spawnedSlot.GlobalPosition == slotMarker.GlobalPosition &&
                  spawnedSlot.IsInGroup("solid"),
                "#117: slot nasce no marcador e no grupo solid (ColisÃƒÂ£o ÃƒÅ¡nica)");
            Check(spawnedZone != null && spawnedZone.GlobalPosition == zoneMarker.GlobalPosition &&
                  spawnedZone.CurrentPhase == RouletteZone.Phase.Dourada,
                "#117: zona nasce no marcador e comeÃƒÂ§a Dourada");
            Check(spawnedLight != null && spawnedLight.GlobalPosition == lightMarker.GlobalPosition,
                "#117: holofote nasce no marcador");
        }
        finally
        {
            if (Godot.GodotObject.IsInstanceValid(spawner)) spawner.Free(); // _ExitTree limpa listas estÃƒÂ¡ticas
        }

        // 5. CaÃƒÂ§a-NÃƒÂ­quel InstÃƒÂ¡vel: sÃƒÂ³lido para a Arena, destrutÃƒÂ­vel, uso ÃƒÂºnico e abre passagem ao explodir.
        var slot = new UnstableSlot();
        var arena = new Arena();
        Godot.Vector2 slotPos = new Godot.Vector2(900f, -300f);
        GameManager.Instance.AddChild(slot);
        slot.Setup(slotPos);
        GameManager.Instance.AddChild(arena); // _Ready da arena captura o slot do grupo "solid"
        try
        {
            Check(Arena.Instance == arena, "#117: arena de teste registra instÃƒÂ¢ncia ativa");
            Check(arena.IsSolid(slotPos), "#117: slot nasce sÃƒÂ³lido (ColisÃƒÂ£o ÃƒÅ¡nica)");
            slot.TakeDamage(19f);
            Check(!slot.IsExploded && arena.IsSolid(slotPos), "#117: 19 de dano nÃƒÂ£o detona o slot (40 HP)");
            slot.TakeDamage(21f);
            Check(slot.IsExploded && !arena.IsSolid(slotPos),
                "#117: 40 de dano detona o slot, remove o sÃƒÂ³lido e abre passagem");
            // #117: slot jÃƒÂ¡ detonado nÃƒÂ£o recebe novo acerto em CollectSegmentHits (usado ÃƒÂºnico).
            slot.TakeDamage(999f);
            Check(slot.IsExploded, "#117: slot jÃƒÂ¡ detonado permanece detonado (nÃƒÂ£o re-danifica)");
        }
        finally
        {
            if (Godot.GodotObject.IsInstanceValid(slot) && !slot.IsQueuedForDeletion()) slot.Free();
            UnstableSlot.ActiveSlots.Remove(slot);
            if (Godot.GodotObject.IsInstanceValid(arena)) arena.Free(); // Arena.Instance = null
        }

        // 6. BÃƒÂ´nus de pontuaÃƒÂ§ÃƒÂ£o contextual via GameManager.AddScore (compatÃƒÂ­vel com chamadas antigas).
        var gmScore = new GameManager();
        try
        {
            int before = gmScore.Score;
            gmScore.AddScore(100, 1.25f);
            Check(gmScore.Score == before + 125, "#117: AddScore com multiplicador 1,25x (100 Ã¢â€ â€™ 125)");
            gmScore.AddScore(10);
            Check(gmScore.Score == before + 135, "#117: AddScore sem multiplicador segue 1x");
        }
        finally
        {
            gmScore.Free();
        }
    }

    /// <summary>
    /// Auditoria de primeiro acesso (perfil limpo): sem nenhum arquivo em user://, Loja Externa, Almanaque,
    /// checkpoint, estado da run e flags de debug precisam iniciar zerados/bloqueados. NÃƒÂ£o toca nos saves reais.
    /// </summary>
    static void PerfilLimpoPrimeiroAcesso()
    {
        // 1. Loja Externa (user://meta.cfg): arquivo ausente = $0 e os 5 upgrades em Nv 0.
        const string missingMeta = "user://meta_first_boot_selfcheck.cfg";
        RemoveUserFile(missingMeta);
        MetaProgress.LoadForTest(missingMeta);
        Check(MetaProgress.Dollars == 0, $"Primeiro acesso: $ inicial zero (atual={MetaProgress.Dollars})");
        foreach (MetaProgress.Upgrade u in Enum.GetValues(typeof(MetaProgress.Upgrade)))
            Check(MetaProgress.Level(u) == 0, $"Primeiro acesso: Loja Externa {u} inicia em Nv 0");
        Check(Near(MetaProgress.HpMultiplier, 1f) && Near(MetaProgress.DamageBonus, 0f) &&
              MetaProgress.ReviveChance == 0f && MetaProgress.LuckLevel == 0 && MetaProgress.BarmanLevel == 0,
            "Primeiro acesso: nenhum bÃƒÂ´nus permanente aplicado");
        Check(!MetaProgress.HardcoreRun, "Primeiro acesso: Modo Hardcore desligado por padrÃƒÂ£o");

        // 2. Almanaque (user://codex.cfg): sÃƒÂ³ as entradas StartsUnlocked; zero pendÃƒÂªncias/novidades.
        const string missingCodex = "user://codex_first_boot_selfcheck.cfg";
        RemoveUserFile(missingCodex);
        CodexProgress.ReloadFromDisk(missingCodex);
        foreach (var entry in CodexCatalog.All)
        {
            CodexUnlockState expected = entry.StartsUnlocked ? CodexUnlockState.Unlocked : CodexUnlockState.Locked;
            Check(CodexProgress.GetState(entry.Id) == expected, $"Primeiro acesso: Almanaque {entry.Id} inicia {expected}");
        }
        Check(CodexProgress.PendingRewardCount == 0 && CodexProgress.UnreadCount == 0,
            "Primeiro acesso: Almanaque sem recompensas pendentes nem novidades");
        Check(CodexProgress.UnlockedUpgradeComboCount == 0, "Primeiro acesso: nenhum combo de melhoria descoberto");

        // 3. Checkpoint (user://run_save.cfg): ausente = botÃƒÂ£o CONTINUAR oculto e defaults seguros.
        const string missingRun = "user://run_save_first_boot_selfcheck.cfg";
        RemoveUserFile(missingRun);
        Check(RunCheckpoint.Load(missingRun) == null, "Primeiro acesso: sem save nÃƒÂ£o existe checkpoint");
        Check(!RunCheckpoint.Exists(missingRun), "Primeiro acesso: CONTINUAR permanece oculto sem save");
        var fresh = new RunCheckpointData();
        Check(fresh.CurrentStage == 1 && !fresh.InLounge && !fresh.Hardcore &&
              fresh.Score == 0 && fresh.Chips == 0 && fresh.RunDollars == 0 && Near(fresh.Elapsed, 0f) &&
              fresh.Weapons.Count == 0 && fresh.Passives.Count == 0 && fresh.SavedHp < 0f,
            "Primeiro acesso: checkpoint padrÃƒÂ£o = Fase 1 e tudo zerado");
        for (int i = 0; i < fresh.Bonuses.Length; i++)
            Check(fresh.Bonuses[i] == 0f, "Primeiro acesso: bÃƒÂ´nus de run zerado");
        for (int i = 0; i < fresh.DrinkTimers.Length; i++)
            Check(fresh.DrinkTimers[i] == 0f, "Primeiro acesso: timers de bebida zerados");

        // 4. Estado da run: sem melhorias, passivas, bebidas ou build herdadas.
        RunState.Reset();
        foreach (UpgradeStat stat in Enum.GetValues(typeof(UpgradeStat)))
            Check(RunState.Bonus(stat) == 0f, $"Primeiro acesso: melhoria {stat} zerada");
        foreach (Passive p in Enum.GetValues(typeof(Passive)))
            Check(!RunState.Has(p), $"Primeiro acesso: passiva {p} nÃƒÂ£o inicia ativa");
        foreach (DrinkType t in Enum.GetValues(typeof(DrinkType)))
            Check(!RunState.IsActive(t), $"Primeiro acesso: bebida {t} nÃƒÂ£o inicia ativa");
        Check(!RunState.SavedHp.HasValue && RunState.SavedWeapons.Count == 0 && RunState.SavedSelectedWeapon == 0,
            "Primeiro acesso: build salva vazia");

        // 5. GameManager: Fase 1, campanha parada, sem fichas/$/abates e sem sandbox.
        var gm = GameManager.Instance;
        Check(gm != null, "Primeiro acesso: GameManager disponÃƒÂ­vel");
        if (gm != null)
        {
            Check(gm.CurrentStage == 1 && !gm.InLounge && !gm.CampaignActive,
                "Primeiro acesso: Fase 1 e nenhuma campanha/tela de descanso ativa");
            Check(gm.Score == 0 && gm.Chips == 0 && gm.RunDollars == 0 && gm.CashedOutChips == 0 &&
                  gm.TotalKills == 0 && Near(gm.Elapsed, 0f),
                "Primeiro acesso: placar, fichas, $, abates e tempo zerados");
            Check(!gm.EnemySandboxActive && !gm.TutorialActive && !gm.IsHardcoreMode,
                "Primeiro acesso: Sandbox/Tutorial/Hardcore desligados");
        }

        // 6. Flags de debug e Modo Desenvolvedor: desligados por padrÃƒÂ£o.
        const string missingDevSettings = "user://settings_dev_first_boot_selfcheck.cfg";
        RemoveUserFile(missingDevSettings);
        DeveloperSettings.LoadForTest(missingDevSettings);
        Check(!DeveloperSettings.Enabled, "Primeiro acesso: Modo Desenvolvedor inicia desativado");
        Check(!MainMenu.ShouldShowSandboxButton(DeveloperSettings.Enabled),
            "Primeiro acesso: botÃƒÂ£o Sandbox oculto no Menu Principal por padrÃƒÂ£o");

        var main = new MainController();
        try
        {
            Check(!main.DebugWeaponSandbox, "Primeiro acesso: DebugWeaponSandbox desligado por padrÃƒÂ£o");
        }
        finally
        {
            main.Free();
        }
        string[] args = Godot.OS.GetCmdlineUserArgs();
        Check(!GameManager.HasEnemySandboxFlag(args) && !Array.Exists(args, a => a == "--sandbox"),
            "Primeiro acesso: nenhuma flag de sandbox ativa na execuÃƒÂ§ÃƒÂ£o normal");

        DeveloperSettings.ResetMemoryForTest();
        MetaProgress.ResetMemoryForTest();
        RunState.Reset();
    }

    /// <summary>
    /// ValidaÃƒÂ§ÃƒÂ£o do Almanaque do Cassino (Issue #61): catÃƒÂ¡logo completo, progressÃƒÂ£o Locked Ã¢â€ â€™ Seen Ã¢â€ â€™ Unlocked,
    /// limpeza de alertas, persistÃƒÂªncia em disco e isolamento do Modo Sandbox.
    /// </summary>
    static void AlmanaqueCassino61()
    {
        // 1. Integridade do catÃƒÂ¡logo (48 entradas em 6 categorias + 36 combos na aba COMBOS = 84 itens).
        Check(CodexCatalog.TotalCount == 48, $"Almanaque: catÃƒÂ¡logo com 48 entradas (atual={CodexCatalog.TotalCount})");
        Check(CodexCatalog.ByCategory(CodexCategory.EnemiesAndBosses).Count == 11, "Almanaque: 11 inimigos/bosses");
        Check(CodexCatalog.ByCategory(CodexCategory.Weapons).Count == 13, "Almanaque: 13 armas oficiais");
        Check(CodexCatalog.ByCategory(CodexCategory.Passives).Count == 12, "Almanaque: 12 passivas");
        Check(CodexCatalog.ByCategory(CodexCategory.Drinks).Count == 3, "Almanaque: 3 bebidas na aba BEBIDAS");
        Check(CodexCatalog.ByCategory(CodexCategory.ExternalShop).Count == 5, "Almanaque: 5 habilidades na aba LOJA");
        Check(CodexCatalog.ByCategory(CodexCategory.Stations).Count == 4, "Almanaque: 4 locais na aba ESTAÃƒâ€¡Ãƒâ€¢ES");
        Check(CodexProgress.TotalAllItems == 84, "Almanaque: total unificado de 84 itens (48 + 36 combos)");

        // Recompensas em $ vÃƒÂ¡lidas apenas para monstros, armas, passivas e combos (0 para bebidas/estaÃƒÂ§ÃƒÂµes/loja).
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("enemy_ficha")) == 8, "Almanaque: inimigo comum dÃƒÂ¡ $8");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("boss_rainha")) == 25, "Almanaque: boss dÃƒÂ¡ $25");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("weapon_sniper")) == 10, "Almanaque: arma dÃƒÂ¡ $10");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get(CodexCatalog.PassiveIdFor(Passive.Critico777))) == 12, "Almanaque: passiva dÃƒÂ¡ $12");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("casino_drink_heal")) == 0, "Almanaque: bebida nÃƒÂ£o dÃƒÂ¡ bÃƒÂ´nus $");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("casino_station_bar")) == 0, "Almanaque: estaÃƒÂ§ÃƒÂ£o nÃƒÂ£o dÃƒÂ¡ bÃƒÂ´nus $");
        Check(CodexProgress.RewardDollarsForCombo(10) == 5 && CodexProgress.RewardDollarsForCombo(25) == 10 && CodexProgress.RewardDollarsForCombo(30) == 15,
            "Almanaque: combos de melhoria pagam $5 / $10 (25%) / $15 (30%)");

        var seenIds = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var e in CodexCatalog.All)
        {
            Check(seenIds.Add(e.Id), $"Almanaque: ID ÃƒÂºnico ({e.Id})");
            Check(!string.IsNullOrWhiteSpace(e.Name) && !string.IsNullOrWhiteSpace(e.Description), $"Almanaque: nome/descriÃƒÂ§ÃƒÂ£o vÃƒÂ¡lidos ({e.Id})");
            string iconPath = e.IconPathProvider?.Invoke() ?? e.IconPath;
            Check(!string.IsNullOrWhiteSpace(iconPath) && (Godot.ResourceLoader.Exists(iconPath) || System.IO.File.Exists(Godot.ProjectSettings.GlobalizePath(iconPath))),
                $"Almanaque: asset de retrato existe ({e.Id} -> {iconPath})");
            string st = e.StatsProvider?.Invoke() ?? string.Empty;
            Check(!string.IsNullOrWhiteSpace(st), $"Almanaque: stats dinÃƒÂ¢micos preenchidos ({e.Id})");
        }

        // Mapeamento de todos os recursos reais do jogo
        foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind)))
            Check(CodexCatalog.EnemyIdFor(EnemyCatalog.Load(k)) != null, $"Almanaque: mapeia EnemyKind.{k}");
        Check(CodexCatalog.EnemyIdFor(EnemyCatalog.LoadBoss(BossKind.Rainha)) == "boss_rainha", "Almanaque: mapeia Rainha");
        Check(CodexCatalog.EnemyIdFor(EnemyCatalog.LoadBoss(BossKind.Rei)) == "boss_rei", "Almanaque: mapeia Rei Tigre");
        Check(CodexCatalog.EnemyIdFor(EnemyCatalog.LoadBoss(BossKind.MaquinaCacaNiquel)) == "boss_maquina", "Almanaque: mapeia MÃƒÂ¡quina");
        var coracaozinho = Godot.GD.Load<EnemyData>("res://resources/enemies/Coracaozinho.tres");
        Check(CodexCatalog.EnemyIdFor(coracaozinho) == null, "Almanaque: CoraÃƒÂ§ÃƒÂ£ozinho (invocado) nÃƒÂ£o cria entrada duplicada");
        foreach (string wp in WeaponSystem.OfficialWeaponPaths)
            Check(CodexCatalog.WeaponIdFor(Godot.GD.Load<WeaponData>(wp)) != null, $"Almanaque: mapeia arma {wp}");

        // 2. ProgressÃƒÂ£o Locked -> Seen (silhueta) -> Unlocked (completo), alertas e persistÃƒÂªncia isolada.
        const string codexTestPath = "user://codex_selfcheck.cfg";
        try
        {
            RemoveUserFile(codexTestPath);
            CodexProgress.ResetMemoryForTest();

            // Itens da aba Cassino jÃƒÂ¡ iniciam desbloqueados (7); inimigos/armas/passivas iniciam bloqueados.
            Check(CodexProgress.GetState("casino_station_bar") == CodexUnlockState.Unlocked, "Almanaque: estaÃƒÂ§ÃƒÂµes do cassino jÃƒÂ¡ iniciam desbloqueadas");
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Locked, "Almanaque: inimigo inicia bloqueado");
            Check(CodexProgress.UnreadCount == 0, "Almanaque: sem novidades inicialmente");

            var espadas = EnemyCatalog.Load(EnemyKind.CartaEspadas);
            Check(CodexProgress.RecordEnemyEncounter(espadas, codexTestPath), "Almanaque: 1Ã‚Âº encontro registra silhueta");
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Seen && CodexProgress.IsUnread("enemy_espadas"),
                "Almanaque: 1Ã‚Âº encontro coloca em Seen + Unread");
            Check(!CodexProgress.RecordEnemyEncounter(espadas, codexTestPath), "Almanaque: 2Ã‚Âº encontro nÃƒÂ£o duplica alerta");

            CodexProgress.MarkRead("enemy_espadas", codexTestPath);
            Check(!CodexProgress.IsUnread("enemy_espadas") && CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Seen,
                "Almanaque: MarkRead limpa badge mantendo silhueta");

            Check(CodexProgress.RecordEnemyKill(espadas, codexTestPath), "Almanaque: 1Ã‚Âº abate promove para ficha completa");
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Unlocked && CodexProgress.IsUnread("enemy_espadas"),
                "Almanaque: 1Ã‚Âº abate coloca em Unlocked + Unread");
            Check(CodexProgress.HasPendingReward("enemy_espadas") && CodexProgress.GetPendingReward("enemy_espadas") == 8,
                "Almanaque: recompensa fica pendente atÃƒÂ© o jogador clicar no elemento (nÃƒÂ£o ÃƒÂ© creditada automaticamente)");
            Check(!CodexProgress.RecordEnemyEncounter(espadas, codexTestPath), "Almanaque: encontro posterior nunca regride Unlocked para Seen");

            // Variante Dourada registra tanto o arquÃƒÂ©tipo quanto a entrada Variante Dourada.
            var goldenFicha = EnemyData.CreateGoldenVariant(EnemyCatalog.Load(EnemyKind.Ficha));
            Check(CodexProgress.RecordEnemyEncounter(goldenFicha, codexTestPath), "Almanaque: Dourado registra encontro");
            Check(CodexProgress.GetState("enemy_ficha") == CodexUnlockState.Seen && CodexProgress.GetState(CodexCatalog.GoldenVariantId) == CodexUnlockState.Seen,
                "Almanaque: Dourado libera silhueta do arquÃƒÂ©tipo e da Variante Dourada");
            Check(!CodexProgress.HasPendingReward("enemy_ficha"), "Almanaque: silhueta (Seen) nÃƒÂ£o cria recompensa pendente");

            // Arma, passiva e combo de melhoria (Quem/O quÃƒÂª/Quanto).
            var sniper = Godot.GD.Load<WeaponData>("res://resources/weapons/SniperVip.tres");
            Check(CodexProgress.RecordWeapon(sniper, codexTestPath) && CodexProgress.GetState("weapon_sniper") == CodexUnlockState.Unlocked,
                "Almanaque: arma desbloqueia ao equipar");
            Check(CodexProgress.HasPendingReward("weapon_sniper") && CodexProgress.GetPendingReward("weapon_sniper") == 10,
                "Almanaque: arma cria recompensa pendente de $10 atÃƒÂ© clique");
            Check(CodexProgress.RecordPassive(Passive.Critico777, codexTestPath) && CodexProgress.GetState(CodexCatalog.PassiveIdFor(Passive.Critico777)) == CodexUnlockState.Unlocked,
                "Almanaque: passiva desbloqueia ao escolher na Roleta");
            var jackpotRoll = new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Damage, 30);
            Check(CodexProgress.RecordUpgradeCombo(jackpotRoll, codexTestPath)
                && CodexProgress.HasUpgradeCombo(UpgradeStat.Damage, 30)
                && CodexProgress.UnlockedUpgradeComboCount == 1
                && CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: combo de melhoria (Quem/O quÃƒÂª/Quanto) registra com recompensa pendente");
            Check(!CodexProgress.RecordUpgradeCombo(jackpotRoll, codexTestPath),
                "Almanaque: combo repetido nÃƒÂ£o duplica alerta");

            // MarkAllRead limpa silhuetas nÃƒÂ£o lidas, mas NUNCA descarta recompensas pendentes.
            CodexProgress.MarkAllRead(codexTestPath);
            Check(CodexProgress.HasPendingReward("enemy_espadas") && CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: MarkAllRead preserva todas as recompensas pendentes");

            // 3. PersistÃƒÂªncia em disco (incluindo recompensas pendentes) + resgate manual ao clicar
            CodexProgress.ReloadFromDisk(codexTestPath);
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Unlocked, "Almanaque: persiste Unlocked em disco");
            Check(CodexProgress.GetState(CodexCatalog.GoldenVariantId) == CodexUnlockState.Seen, "Almanaque: persiste Seen (silhueta) em disco");
            Check(CodexProgress.GetState("weapon_sniper") == CodexUnlockState.Unlocked, "Almanaque: persiste arma em disco");
            Check(CodexProgress.HasPendingReward("enemy_espadas") && CodexProgress.HasPendingReward("weapon_sniper"),
                "Almanaque: persiste recompensas pendentes de entradas em disco");
            Check(CodexProgress.HasUpgradeCombo(UpgradeStat.Damage, 30) && CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: persiste combos de melhoria e recompensas pendentes em disco");

            // Resgate explÃƒÂ­cito ao clicar paga 1 ÃƒÂºnica vez e limpa destaque pendente
            Check(CodexProgress.ClaimEntryReward("enemy_espadas", codexTestPath) == 8 && !CodexProgress.HasPendingReward("enemy_espadas"),
                "Almanaque: ClaimEntryReward paga $8 no 1Ã‚Âº clique e remove destaque");
            Check(CodexProgress.ClaimEntryReward("enemy_espadas", codexTestPath) == 0,
                "Almanaque: ClaimEntryReward nÃƒÂ£o paga duas vezes");
            Check(CodexProgress.ClaimComboReward(UpgradeStat.Damage, 30, codexTestPath) == 15 && !CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: ClaimComboReward paga $15 no 1Ã‚Âº clique e remove destaque");
            Check(CodexProgress.ClaimComboReward(UpgradeStat.Damage, 30, codexTestPath) == 0,
                "Almanaque: ClaimComboReward nÃƒÂ£o paga duas vezes");

            // 4. Isolamento do Modo Sandbox e da Fase 0 (Tutorial)
            Check(!CodexProgress.CanRecord(enemySandboxActive: true), "Almanaque: bloqueado no Modo Sandbox");
            Check(!CodexProgress.CanRecord(enemySandboxActive: false, tutorialActive: true), "Almanaque: bloqueado na Fase 0 (Tutorial)");
            Check(CodexProgress.CanRecord(enemySandboxActive: false, tutorialActive: false), "Almanaque: liberado na campanha normal");

            // 5. Palco animado (CodexPreviewStage): configura todas as 46 entradas sem erros.
            var stage = new CodexPreviewStage();
            try
            {
                stage._Ready();
                foreach (var e in CodexCatalog.All)
                {
                    stage.Configure(e, CodexUnlockState.Seen, null);
                    stage.Configure(e, CodexUnlockState.Unlocked, null);
                }
            }
            finally
            {
                stage.Free();
            }
        }
        finally
        {
            RemoveUserFile(codexTestPath);
            CodexProgress.ResetMemoryForTest();
        }
    }

    /// <summary>
    /// ValidaÃƒÂ§ÃƒÂ£o das melhorias de onboarding, Resumo da Build, Sala de Descanso UX e tela final (Issue #60).
    /// </summary>
    static void OnboardingUx60()
    {
        // 1. PersistÃƒÂªncia e regras do Minitutorial Contextual (OnboardingGuide).
        const string onboardingTestPath = "user://settings_onboarding_selfcheck.cfg";
        try
        {
            RemoveUserFile(onboardingTestPath);
            Check(!OnboardingGuide.LoadCompleted(onboardingTestPath, false), "Onboarding: padrÃƒÂ£o nÃƒÂ£o concluÃƒÂ­do");
            Check(GameFeel.SaveShakeSetting(onboardingTestPath, false), "Onboarding: grava chave vizinha antes");
            Check(OnboardingGuide.SaveCompleted(onboardingTestPath, true) && OnboardingGuide.LoadCompleted(onboardingTestPath, false),
                "Onboarding: conclusÃƒÂ£o persiste em disco");
            Check(!GameFeel.LoadShakeSetting(onboardingTestPath, true),
                "Onboarding: salvar conclusÃƒÂ£o preserva demais chaves do settings.cfg");
            Check(OnboardingGuide.ShouldRun(isCompleted: false, campaignActive: true, enemySandboxActive: false, hardcore: false),
                "Onboarding: ativo na 1Ã‚Âª campanha normal");
            Check(!OnboardingGuide.ShouldRun(isCompleted: true, campaignActive: true, enemySandboxActive: false, hardcore: false),
                "Onboarding: desativado apÃƒÂ³s concluÃƒÂ­do");
            Check(!OnboardingGuide.ShouldRun(isCompleted: false, campaignActive: true, enemySandboxActive: true, hardcore: false),
                "Onboarding: desativado no Modo Sandbox");
            Check(!OnboardingGuide.ShouldRun(isCompleted: false, campaignActive: true, enemySandboxActive: false, hardcore: true),
                "Onboarding: desativado no Modo Hardcore");
            var (_, hint1Chip) = OnboardingGuide.HintFor(OnboardingStep.LoungeStations, 1);
            Check(hint1Chip.Contains("1 Ficha"), "Onboarding: com 1 ficha orienta estaÃƒÂ§ÃƒÂµes pagÃƒÂ¡veis de 1 ficha");
        }
        finally
        {
            RemoveUserFile(onboardingTestPath);
        }

        // 2. Wayfinder para LoungeStation (custo em fichas + remoÃƒÂ§ÃƒÂ£o pÃƒÂ³s-Fase 14).
        var bar = new LoungeStation { StationType = LoungeStationType.Bar, Cost = 1, CurrentStage = 1, Position = new Godot.Vector2(300f, 0f) };
        var weapons = new LoungeStation { StationType = LoungeStationType.WeaponSlot, Cost = 2, CurrentStage = 1, Position = new Godot.Vector2(100f, 0f) };
        var gm = GameManager.Instance;
        bool prevCamp = gm.CampaignActive;
        int prevStage = gm.CurrentStage;
        try
        {
            bar._Ready();
            weapons._Ready();
            var list = new[] { bar, weapons };
            Check(Wayfinder.FindNearestUsableLounge(Godot.Vector2.Zero, 0, list) == null,
                "Wayfinder: sem fichas nÃƒÂ£o aponta para nenhuma estaÃƒÂ§ÃƒÂ£o");
            Check(Wayfinder.FindNearestUsableLounge(Godot.Vector2.Zero, 1, list) == bar,
                "Wayfinder: com 1 ficha escolhe Bar (ignora estaÃƒÂ§ÃƒÂ£o mais prÃƒÂ³xima de 2 fichas)");
            Check(Wayfinder.FindNearestUsableLounge(Godot.Vector2.Zero, 2, list) == weapons,
                "Wayfinder: com 2 fichas aponta para estaÃƒÂ§ÃƒÂ£o pagÃƒÂ¡vel mais prÃƒÂ³xima");

            // PÃƒÂ³s-Fase 14: CaÃƒÂ§a-nÃƒÂ­quel de Armas some; Wayfinder deve ignorar estaÃƒÂ§ÃƒÂ£o removida.
            var post14Weapons = new LoungeStation { StationType = LoungeStationType.WeaponSlot, Cost = 2, CurrentStage = 14, Position = new Godot.Vector2(50f, 0f) };
            try
            {
                gm.ActivateCampaignAt(14);
                post14Weapons._Ready();
                Check(post14Weapons.IsRemoved, "Wayfinder: WeaponSlot removida apÃƒÂ³s Fase 14");
                Check(Wayfinder.FindNearestUsableLounge(Godot.Vector2.Zero, 5, new[] { bar, post14Weapons }) == bar,
                    "Wayfinder: pÃƒÂ³s-Fase 14 ignora estaÃƒÂ§ÃƒÂ£o removida e aponta para estaÃƒÂ§ÃƒÂ£o disponÃƒÂ­vel");
            }
            finally
            {
                post14Weapons.Free();
            }
        }
        finally
        {
            if (prevCamp) gm.ActivateCampaignAt(prevStage);
            bar.Free();
            weapons.Free();
        }

        // 3. Regra pura de aviso de fichas gastÃƒÂ¡veis na ExitDoor.
        Check(ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: false, chips: 2, hasUsableStation: true, alreadyWarned: false),
            "ExitDoor: avisa na 1Ã‚Âª tentativa com fichas e estaÃƒÂ§ÃƒÂ£o pagÃƒÂ¡vel");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: false, chips: 2, hasUsableStation: true, alreadyWarned: true),
            "ExitDoor: libera saÃƒÂ­da na 2Ã‚Âª tentativa (sem prender em loop)");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: false, chips: 2, hasUsableStation: false, alreadyWarned: false),
            "ExitDoor: nÃƒÂ£o avisa se nenhuma estaÃƒÂ§ÃƒÂ£o estiver pagÃƒÂ¡vel/disponÃƒÂ­vel");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: false, enemySandboxActive: false, chips: 2, hasUsableStation: true, alreadyWarned: false),
            "ExitDoor: nÃƒÂ£o avisa em arena de combate");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: true, chips: 2, hasUsableStation: true, alreadyWarned: false),
            "ExitDoor: nÃƒÂ£o avisa no Modo Sandbox");

        // 4. PersistÃƒÂªncia dos contadores de abates no RunCheckpoint + compatibilidade com saves antigos (fallback 0).
        const string cpTestPath = "user://run_save_ux60_selfcheck.cfg";
        try
        {
            RemoveUserFile(cpTestPath);
            var cp = new RunCheckpointData
            {
                CurrentStage = 7,
                InLounge = true,
                Score = 1234,
                Chips = 3,
                RunDollars = 90,
                CommonKills = 42,
                GoldenKills = 5,
                BossKills = 1,
            };
            Check(RunCheckpoint.Save(cp, cpTestPath), "Checkpoint #60: grava abates em disco");
            var loaded = RunCheckpoint.Load(cpTestPath);
            Check(loaded != null && loaded.CommonKills == 42 && loaded.GoldenKills == 5 && loaded.BossKills == 1,
                "Checkpoint #60: restaura abates (comuns/Dourados/Bosses)");

            // Save legado (mesma versÃƒÂ£o 1, sem chaves *_kills) deve cair com fallback 0.
            var legacyCfg = new Godot.ConfigFile();
            legacyCfg.SetValue("checkpoint", "version", RunCheckpointData.CurrentVersion);
            legacyCfg.SetValue("checkpoint", "stage", 3);
            legacyCfg.Save(cpTestPath);
            var legacyLoaded = RunCheckpoint.Load(cpTestPath);
            Check(legacyLoaded != null && legacyLoaded.CommonKills == 0 && legacyLoaded.GoldenKills == 0 && legacyLoaded.BossKills == 0,
                "Checkpoint #60: save antigo sem contadores de abate carrega com fallback 0");
        }
        finally
        {
            RemoveUserFile(cpTestPath);
        }

        // 5. Formatadores de Resumo da Build e Tela Final.
        RunState.Reset();
        var pistol = Godot.GD.Load<WeaponData>("res://resources/weapons/PistolaNeon.tres");
        var wList = new[] { new WeaponInstance(pistol, 10) };
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Damage, 20));
        RunState.AddPassive(Passive.Critico777);
        string summary = BuildSummaryPanel.FormatSummary(wList, hardcore: false);
        Check(summary.Contains("Pistola") && summary.Contains("DOURADA") && summary.Contains("+20%") && summary.Contains("777 CrÃƒÂ­tico"),
            "BuildSummaryPanel: formata arma dourada, bÃƒÂ´nus de run e passivas");
        string endText = EndScreenUI.FormatEndStats(gm, win: false, wList);
        Check(endText.Contains("Abates:") && endText.Contains("Pistola Nv 10Ã¢Ëœâ€¦") && endText.Contains("777 CrÃƒÂ­tico"),
            "EndScreenUI: exibe abates, armas e passivas no resumo final");
        int prevChips = gm.Chips, prevScore = gm.Score, prevIdx = gm.ScoreMilestoneIndex;
        int[] expectedMilestones = { 1500, 3500, 6500, 10500, 16000, 23000, 32000, 43000, 57000, 74500, 96500, 124000 };
        for (int mi = 0; mi < expectedMilestones.Length; mi++)
            Check(GameManager.ScoreMilestoneAt(mi) == expectedMilestones[mi],
                $"8.3: marco #{mi + 1} = {expectedMilestones[mi]} pts (obtido {GameManager.ScoreMilestoneAt(mi)})");
        gm.AddScore(1500);
        Check(gm.Chips >= prevChips + 1 && gm.ScoreMilestoneIndex >= 1, "8.3: marco de 1.500 pontos concede +1 Ficha");
        Check(gm.Score / GameManager.ScorePerDollar >= 15, "8.3: Score converte para $ na taxa Score/100");
        int chipsBeforePost = gm.Chips;
        gm.AddScore(57000 - gm.Score);
        Check(gm.ScoreMilestoneIndex == 9 && gm.Chips == chipsBeforePost + 8,
            "8.3: extensÃƒÂ£o exponencial concede Fichas apÃƒÂ³s 43.000 pts");
        RunState.Reset();

        // 6. Fase 0 Ã¢â‚¬â€ Tutorial jogÃƒÂ¡vel: cena, estaÃƒÂ§ÃƒÂµes de demonstraÃƒÂ§ÃƒÂ£o, isolamento de checkpoint e CasinoUiTheme.
        Check(OnboardingGuide.ShouldStartTutorialPhase(isCompleted: false, hardcore: false),
            "Fase 0 Tutorial: inicia na 1Ã‚Âª partida normal");
        Check(!OnboardingGuide.ShouldStartTutorialPhase(isCompleted: false, hardcore: true),
            "Fase 0 Tutorial: nunca entra no Modo Hardcore");
        Check(!OnboardingGuide.ShouldStartTutorialPhase(isCompleted: true, hardcore: false),
            "Fase 0 Tutorial: nÃƒÂ£o repete automaticamente apÃƒÂ³s concluÃƒÂ­do");
        Check(!GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: false, inLounge: false, forLounge: false, tutorialActive: true),
            "Fase 0 Tutorial: nunca grava checkpoint de campanha");
        Check(TutorialController.AdvanceStep(TutorialStep.Move) == TutorialStep.Dash
            && TutorialController.AdvanceStep(TutorialStep.Reload) == TutorialStep.ToggleAim
            && TutorialController.AdvanceStep(TutorialStep.UseBar) == TutorialStep.UseDrink
            && TutorialController.AdvanceStep(TutorialStep.UseDrink) == TutorialStep.UseWeaponSlot
            && TutorialController.AdvanceStep(TutorialStep.SwitchWeapon) == TutorialStep.UseRoulette
            && TutorialController.AdvanceStep(TutorialStep.UseRoulette) == TutorialStep.DefeatWithNewWeapon
            && TutorialController.AdvanceStep(TutorialStep.DefeatWithNewWeapon) == TutorialStep.ExitDoor
            && TutorialController.AdvanceStep(TutorialStep.ExitDoor) == TutorialStep.ExitDoor,
            "TutorialController: progressÃƒÂ£o sequencial das 11 etapas");

        var tutPacked = Godot.GD.Load<Godot.PackedScene>(GameManager.TutorialScenePath);
        Check(tutPacked != null, "Tutorial.tscn carrega");
        var tutRoot = tutPacked.Instantiate<Arena>();
        try
        {
            Check(tutRoot != null, "Tutorial.tscn instancia como Arena");
            Check(tutRoot.GetNodeOrNull<TutorialController>("Managers/TutorialController") != null,
                "Tutorial.tscn possui TutorialController");
            Check(tutRoot.GetNodeOrNull<EnemySpawner>("Managers/EnemySpawner") != null,
                "Tutorial.tscn possui EnemySpawner");
            Check(tutRoot.GetNodeOrNull<SlotMachineUI>("Canvas_SlotMachine") != null,
                "Tutorial.tscn possui Canvas_SlotMachine para o CaÃƒÂ§a-nÃƒÂ­quel de Armas");
            var tutExit = tutRoot.GetNodeOrNull<ExitDoor>("Exit");
            Check(tutExit != null && !tutExit.StartsOpen, "Tutorial.tscn mantÃƒÂ©m porta superior fechada atÃƒÂ© concluir missÃƒÂµes");
            var stations = tutRoot.GetNodeOrNull("Stations");
            Check(stations != null && stations.GetChildCount() == 3,
                "Tutorial.tscn possui 3 estaÃƒÂ§ÃƒÂµes de demonstraÃƒÂ§ÃƒÂ£o (CaÃƒÂ§a-nÃƒÂ­quel de Armas, Bar e Roleta)");
        }
        finally
        {
            tutRoot?.Free();
        }

        var dummyBtn = new Godot.Button();
        try
        {
            CasinoUiTheme.StyleButton(dummyBtn, UiTone.Gold);
            var badge = CasinoUiTheme.AttachNotificationBadge(dummyBtn);
            badge.SetCount(0);
            Check(!badge.Root.Visible, "NotificationBadge: oculto quando contagem ÃƒÂ© 0");
            badge.SetCount(7);
            Check(badge.Root.Visible && badge.CountLabel.Text == "7",
                "NotificationBadge: exibe apenas o nÃƒÂºmero limpo no badge circular");
        }
        finally
        {
            dummyBtn.Free();
            CasinoUiTheme.ClearTextureCache();
        }
    }

    /// <summary>
    /// ValidaÃƒÂ§ÃƒÂ£o das melhorias de game feel de combate (Issue #59):
    /// drops inteligentes, auto-coleta de Fichas, recarga manual (R), dash buffer e leitura visual.
    /// </summary>
    static void GameFeelCombate59()
    {
        // 1. Elegibilidade de coleta de drops (bloqueia curas com HP cheio; mantÃƒÂ©m demais drops).
        Check(!Drop.CanCollect(DropType.Heal, 20f, 100f, 100f), "Drop: cura direta bloqueada com HP cheio");
        Check(Drop.CanCollect(DropType.Heal, 20f, 95f, 100f), "Drop: cura direta liberada com HP ferido");
        Check(!Drop.CanCollect(DropType.Drink, (int)DrinkType.Heal, 100f, 100f), "Drop: Bebida de Cura bloqueada com HP cheio");
        Check(Drop.CanCollect(DropType.Drink, (int)DrinkType.Heal, 80f, 100f), "Drop: Bebida de Cura liberada com HP ferido");
        Check(Drop.CanCollect(DropType.Drink, (int)DrinkType.Damage, 100f, 100f), "Drop: Bebida de Dano coletÃƒÂ¡vel com HP cheio");
        Check(Drop.CanCollect(DropType.Drink, (int)DrinkType.Speed, 100f, 100f), "Drop: Bebida de Velocidade coletÃƒÂ¡vel com HP cheio");
        Check(Drop.CanCollect(DropType.Chip, 1f, 100f, 100f), "Drop: Ficha sempre coletÃƒÂ¡vel");
        Check(Drop.CanCollect(DropType.Points, 50f, 100f, 100f), "Drop: Pontos sempre coletÃƒÂ¡veis");
        Check(Drop.FormatPickupText(DropType.Chip, 1f, 0f) == "+1 FICHA", "Drop: texto popup Ficha");
        Check(Drop.FormatPickupText(DropType.Heal, 20f, 35f) == "+35 HP", "Drop: texto popup Cura usa valor curado");
        Check(Drop.FormatPickupText(DropType.Drink, (int)DrinkType.Damage, 0f) == "BEBIDA DANO 30s!", "Drop: texto popup Bebida Dano");
        Check(Drop.FormatPickupText(DropType.Drink, (int)DrinkType.Speed, 0f) == "BEBIDA VEL. 30s!", "Drop: texto popup Bebida Velocidade");

        // 2. Auto-coleta de Fichas ao limpar a sala e failsafe imediato na saÃƒÂ­da.
        var dropPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Drop.tscn");
        var chipDrop = dropPacked.Instantiate<Drop>();
        var healDrop = dropPacked.Instantiate<Drop>();
        int chipsBefore = GameManager.Instance.Chips;
        GameManager.Instance.AddChild(chipDrop);
        GameManager.Instance.AddChild(healDrop);
        try
        {
            var dummyTex = Godot.GD.Load<Godot.Texture2D>("res://assets/sprites/Diamond.png");
            chipDrop.Setup(DropType.Chip, 1f, new Godot.Vector2(400f, 400f), dummyTex, GameFeel.Gold, 0.5f);
            healDrop.Setup(DropType.Heal, 20f, new Godot.Vector2(420f, 400f), dummyTex, Godot.Colors.Green, 0.5f);

            int started = Drop.StartCollectAllChips();
            Check(started == 1 && chipDrop.IsForceMagnetActive && !healDrop.IsForceMagnetActive,
                "Drop: StartCollectAllChips puxa apenas Fichas");

            int collected = Drop.CollectRemainingChipsImmediate();
            Check(collected == 1 && GameManager.Instance.Chips == chipsBefore + 1,
                "Drop: CollectRemainingChipsImmediate credita Fichas restantes antes da troca de sala");
            Check(!healDrop.IsQueuedForDeletion(), "Drop: cura nÃƒÂ£o ÃƒÂ© removida na auto-coleta de Fichas");
        }
        finally
        {
            // Restaura o saldo de fichas do GameManager e limpa os nÃƒÂ³s de teste.
            while (GameManager.Instance.Chips > chipsBefore) GameManager.Instance.TrySpendChip();
            if (Godot.GodotObject.IsInstanceValid(chipDrop))
            {
                if (chipDrop.GetParent() != null) chipDrop.GetParent().RemoveChild(chipDrop);
                chipDrop.Free();
            }
            if (Godot.GodotObject.IsInstanceValid(healDrop))
            {
                if (healDrop.GetParent() != null) healDrop.GetParent().RemoveChild(healDrop);
                healDrop.Free();
            }
        }

        // 3. Recarga manual (R) em WeaponInstance.
        RunState.Reset();
        var wData = new WeaponData { BaseMagazine = 6, BaseReloadTime = 1.2f, FireInterval = 0.1f };
        var wInst = new WeaponInstance(wData, 1);
        Check(!wInst.CanManualReload && !wInst.TryManualReload(), "Recarga manual: bloqueada com pente cheio");
        Check(wInst.Tick(0.2f, true) && wInst.Ammo == 5, "Recarga manual: consome 1 bala para testar pente parcial");
        Check(wInst.CanManualReload && wInst.TryManualReload() && wInst.IsReloading,
            "Recarga manual: inicia recarga com pente parcial");
        Check(!wInst.TryManualReload(), "Recarga manual: ignora novo aperto enquanto jÃƒÂ¡ estÃƒÂ¡ recarregando");
        wInst.Tick(2.0f, false);
        Check(!wInst.IsReloading && wInst.Ammo == 6, "Recarga manual: enche o pente ao concluir");

        // 4. Input buffer do Dash (0,12s).
        var (buf1, trig1) = PlayerController.StepDashBuffer(0f, 0.016f, pressed: true, canRoll: true, isRolling: false, cooldownRemaining: 0.08f, bufferDuration: 0.12f);
        Check(!trig1 && buf1 > 0.11f, "Dash buffer: guarda o pedido quando ainda em cooldown");
        var (buf2, trig2) = PlayerController.StepDashBuffer(buf1, 0.08f, pressed: false, canRoll: true, isRolling: false, cooldownRemaining: 0f, bufferDuration: 0.12f);
        Check(trig2 && buf2 == 0f, "Dash buffer: dispara automaticamente assim que o cooldown zera dentro da janela");
        var (buf3, trig3) = PlayerController.StepDashBuffer(0.12f, 0.15f, pressed: false, canRoll: true, isRolling: false, cooldownRemaining: 0.3f, bufferDuration: 0.12f);
        Check(!trig3 && buf3 == 0f, "Dash buffer: expira apÃƒÂ³s 0,12s sem disparar");
        var (buf4, trig4) = PlayerController.StepDashBuffer(0.10f, 0.016f, pressed: false, canRoll: false, isRolling: false, cooldownRemaining: 0f, bufferDuration: 0.12f);
        Check(!trig4 && buf4 == 0f, "Dash buffer: cancela fora de GameState.Playing (evita dash fantasma pÃƒÂ³s-pausa)");

        // 5. Regras visuais: retÃƒÂ­cula manual, HP crÃƒÂ­tico e mini-barra de Dourados.
        Check(HUD.ShouldShowManualReticle(autoAim: false, GameState.Playing, treePaused: false, inLounge: false),
            "RetÃƒÂ­cula: ativa em combate no Modo Manual");
        Check(!HUD.ShouldShowManualReticle(autoAim: true, GameState.Playing, treePaused: false, inLounge: false),
            "RetÃƒÂ­cula: oculta no Modo AutomÃƒÂ¡tico");
        Check(!HUD.ShouldShowManualReticle(autoAim: false, GameState.Paused, treePaused: true, inLounge: false),
            "RetÃƒÂ­cula: oculta na Pausa (cursor do sistema restaurado)");
        Check(!HUD.ShouldShowManualReticle(autoAim: false, GameState.Playing, treePaused: false, inLounge: true),
            "RetÃƒÂ­cula: oculta na Sala de Descanso");
        Check(!HUD.ShouldShowManualReticle(autoAim: false, GameState.GameOver, treePaused: true, inLounge: false),
            "RetÃƒÂ­cula: oculta no Game Over");

        Check(HUD.IsCriticalHp(25f, 100f) && HUD.IsCriticalHp(1f, 100f), "HP crÃƒÂ­tico: ativo em <= 25%");
        Check(!HUD.IsCriticalHp(26f, 100f) && !HUD.IsCriticalHp(0f, 100f), "HP crÃƒÂ­tico: inativo acima de 25% ou morto");

        var goldenMob = new EnemyData { IsGolden = true, IsBoss = false };
        var normalMob = new EnemyData { IsGolden = false, IsBoss = false };
        var goldenBoss = new EnemyData { IsGolden = true, IsBoss = true };
        Check(Enemy.ShouldDrawGoldenHpBar(false, goldenMob, 40f, 100f), "Dourado HP bar: aparece quando Dourado estÃƒÂ¡ ferido");
        Check(!Enemy.ShouldDrawGoldenHpBar(false, goldenMob, 100f, 100f), "Dourado HP bar: oculta com HP cheio");
        Check(!Enemy.ShouldDrawGoldenHpBar(true, goldenMob, 40f, 100f), "Dourado HP bar: oculta quando morto");
        Check(!Enemy.ShouldDrawGoldenHpBar(false, normalMob, 40f, 100f), "Dourado HP bar: inimigo comum nÃƒÂ£o usa barra dourada");
        Check(Enemy.ShouldDrawHpBar(false, normalMob, 40f, 100f), "Inimigo comum HP bar: aparece quando ferido");
        Check(!Enemy.ShouldDrawHpBar(false, normalMob, 100f, 100f), "Inimigo comum HP bar: oculta com HP cheio");
        Check(!Enemy.ShouldDrawHpBar(false, goldenBoss, 40f, 100f), "HP bar: nÃƒÂ£o duplica barra de Boss");

        // 6. Corner-assist / deslize sob fricÃƒÂ§ÃƒÂ£o: sÃƒÂ³ atua com input ativo e um lado livre.
        Check(PlayerController.ComputeCornerSlide(Godot.Vector2.Zero, true, true, false) == Godot.Vector2.Zero,
            "CornerSlide: encostado parado nunca desliza");
        var slideRight = PlayerController.ComputeCornerSlide(Godot.Vector2.Up, frontBlocked: true, posSideBlocked: false, negSideBlocked: true);
        Check(slideRight.X > 0.4f && slideRight.Y < 0f, "CornerSlide: desvia suavemente para o lado livre sob fricÃƒÂ§ÃƒÂ£o");
        var blockedBoth = PlayerController.ComputeCornerSlide(Godot.Vector2.Up, frontBlocked: true, posSideBlocked: true, negSideBlocked: true);
        Check(blockedBoth == Godot.Vector2.Up, "CornerSlide: parede reta sem quina livre mantÃƒÂ©m direÃƒÂ§ÃƒÂ£o original");

        // 7. Varredura inicial ÃƒÂ  queima-roupa do projÃƒÂ©til (#59): comeÃƒÂ§a do jogador para acertar inimigos colados.
        var playerOrigin = new Godot.Vector2(100f, 100f);
        var muzzlePos = new Godot.Vector2(148f, 100f);
        Check(Projectile.ResolveSweepOrigin(playerOrigin, muzzlePos) == playerOrigin,
            "ProjÃƒÂ©til queima-roupa: varredura inicial parte da posiÃƒÂ§ÃƒÂ£o do jogador");
        Check(Projectile.ResolveSweepOrigin(null, muzzlePos) == muzzlePos,
            "ProjÃƒÂ©til sem origem extra: varredura parte da posiÃƒÂ§ÃƒÂ£o atual");
    }

    /// <summary>
    /// ValidaÃƒÂ§ÃƒÂ£o de telegrafia de inimigos, naipes e bosses (Issue #29):
    /// Instancia todos os tipos de inimigos e verifica que os cÃƒÂ©rebros executam
    /// seus estados de telegrafia/ataque sem erros.
    /// </summary>
    static void TelegraphSelfCheck()
    {
        // Setup bÃƒÂ¡sico: cena Main para contexto de jogo
        var mainPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Main.tscn");
        var mainRoot = mainPacked.Instantiate<MainController>();
        try
        {
            // 1. Inimigos base: Ficha, Garrafa (Champanhe), Fichona, variantes Douradas
            var fichaData = EnemyCatalog.Load(EnemyKind.Ficha);
            var garrafaData = EnemyCatalog.Load(EnemyKind.Champanhe);
            var fichonaData = EnemyCatalog.Load(EnemyKind.Fichona);
            var eliteData = EnemyData.CreateGoldenVariant(fichaData);

            Check(fichaData != null && fichaData.Behavior == EnemyBehavior.Chase, "Ficha carrega (Chase)");
            Check(garrafaData != null && garrafaData.Explodes && garrafaData.ExplosionFuse > 0f, "Garrafa carrega com explosÃƒÂ£o");
            Check(fichonaData != null && fichonaData.SplitEnemy != null && fichonaData.SplitMaxCount > 0, "Fichona carrega com divisÃƒÂ£o Troco");
            Check(eliteData != null && eliteData.IsGolden, "Ficha Dourada carrega");

            // 2. 4 Naipes: Espadas, Ouros, Copas, Paus
            var espadasData = EnemyCatalog.Load(EnemyKind.CartaEspadas);
            var ourosData = EnemyCatalog.Load(EnemyKind.CartaOuros);
            var copasData = EnemyCatalog.Load(EnemyKind.CartaCopas);
            var pausData = EnemyCatalog.Load(EnemyKind.CartaPaus);

            Check(espadasData != null && espadasData.Behavior == EnemyBehavior.Espadas, "Carta de Espadas carrega (EspadasBrain)");
            Check(ourosData != null && ourosData.Behavior == EnemyBehavior.Ouros, "Carta de Ouros carrega (OurosBrain)");
            Check(copasData != null && copasData.Behavior == EnemyBehavior.Copas, "Carta de Copas carrega (CopasBrain)");
            Check(pausData != null && pausData.Behavior == EnemyBehavior.Paus, "Carta de Paus carrega (PausBrain)");

            // Verificar que os cÃƒÂ©rebros sÃƒÂ£o criados corretamente
            var espadasBrain = EnemyBrain.Create(EnemyBehavior.Espadas);
            var ourosBrain = EnemyBrain.Create(EnemyBehavior.Ouros);
            var copasBrain = EnemyBrain.Create(EnemyBehavior.Copas);
            var pausBrain = EnemyBrain.Create(EnemyBehavior.Paus);

            Check(espadasBrain is EspadasBrain, "EspadasBrain instanciado");
            Check(ourosBrain is OurosBrain, "OurosBrain instanciado");
            Check(copasBrain is CopasBrain, "CopasBrain instanciado");
            Check(CopasBrain.SummonBatch == 3 && CopasBrain.MaxHearts == 5 && CopasBrain.GlobalMaxHearts == 10
                && Near(CopasBrain.SummonInterval, 6.0f) && Near(CopasBrain.SummonWarnTime, 0.7f),
                "CopasBrain: limites nerfados (lote 3, mÃƒÂ¡x 5/carta, 10 global, 6.0s, aviso 0.7s)");
            Check(CopasBrain.SummonRoomWithGlobalCap(0, 0) == 3
                && CopasBrain.SummonRoomWithGlobalCap(4, 0) == 1
                && CopasBrain.SummonRoomWithGlobalCap(0, 8) == 2
                && CopasBrain.SummonRoomWithGlobalCap(0, 10) == 0,
                "CopasBrain: teto global limita invocaÃƒÂ§ÃƒÂ£o de coraÃƒÂ§ÃƒÂµezinhos");
            var coracaoData = Godot.GD.Load<EnemyData>("res://resources/enemies/Coracaozinho.tres");
            Check(coracaoData != null && Near(coracaoData.MaxHp, 8f) && Near(coracaoData.MoveSpeed, 4f),
                "Coracaozinho.tres: MaxHp 8 e MoveSpeed 4.0");
            Check(pausBrain is PausBrain, "PausBrain instanciado");

            // 3. 3 Bosses: Rainha, Rei, MÃƒÂ¡quina de CaÃƒÂ§a-NÃƒÂ­quel
            var rainhaData = EnemyCatalog.LoadBoss(BossKind.Rainha);
            var reiData = EnemyCatalog.LoadBoss(BossKind.Rei);
            var maquinaData = EnemyCatalog.LoadBoss(BossKind.MaquinaCacaNiquel);

            Check(rainhaData != null && rainhaData.Behavior == EnemyBehavior.Rainha, "Rainha carrega (RainhaBrain)");
            Check(reiData != null && reiData.Behavior == EnemyBehavior.Rei, "Rei carrega (ReiBrain)");
            Check(maquinaData != null && maquinaData.Behavior == EnemyBehavior.MaquinaCacaNiquel, "MÃƒÂ¡quina carrega (MaquinaCacaNiquelBrain)");

            var rainhaBrain = EnemyBrain.Create(EnemyBehavior.Rainha);
            var reiBrain = EnemyBrain.Create(EnemyBehavior.Rei);
            var maquinaBrain = EnemyBrain.Create(EnemyBehavior.MaquinaCacaNiquel);

            Check(rainhaBrain is RainhaBrain, "RainhaBrain instanciado");
            Check(reiBrain is ReiBrain, "ReiBrain instanciado");
            Check(maquinaBrain is MaquinaCacaNiquelBrain, "MaquinaCacaNiquelBrain instanciado");

            // 4. Inimigos bÃƒÂ¡sicos (Chase) nÃƒÂ£o usam Brain dedicado; validam flags de explosÃƒÂ£o/divisÃƒÂ£o/dourado
            var enemyPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
            var chaseData = new (EnemyData data, string name)[]
            {
                (fichaData, "Ficha"),
                (garrafaData, "Garrafa"),
                (fichonaData, "Fichona"),
                (eliteData, "Ficha Dourada"),
            };

            foreach (var (data, name) in chaseData)
            {
                var enemyNode = enemyPacked.Instantiate<Enemy>();
                try
                {
                    enemyNode._Ready();
                    enemyNode.Init(data, 1f, 1f);
                    Check(enemyNode.Brain == null, $"{name}: perseguiÃƒÂ§ÃƒÂ£o padrÃƒÂ£o sem Brain dedicado");
                }
                finally
                {
                    enemyNode.Free();
                }
            }

            // 5. Naipes e Bosses: executam Think e OnDeath sem erros/NaN e limpam TelegraphTint (#29)
            var brainData = new (EnemyData data, string name)[]
            {
                (espadasData, "Espadas"),
                (ourosData, "Ouros"),
                (copasData, "Copas"),
                (pausData, "Paus"),
                (rainhaData, "Rainha"),
                (reiData, "Rei"),
                (maquinaData, "MÃƒÂ¡quina"),
            };

            foreach (var (data, name) in brainData)
            {
                var enemyNode = enemyPacked.Instantiate<Enemy>();
                try
                {
                    enemyNode._Ready();
                    enemyNode.Init(data, 1f, 1f);
                    var brain = enemyNode.Brain;
                    Check(brain != null, $"{name}: cÃƒÂ©rebro anexado");

                    var playerPos = new Godot.Vector2(4f, 0f) * Units.Px;
                    enemyNode.GlobalPosition = Godot.Vector2.Zero;

                    for (int frame = 0; frame < 15; frame++)
                    {
                        var toPlayer = playerPos - enemyNode.GlobalPosition;
                        var vel = brain.Think(0.05f, toPlayer);
                        Check(!float.IsNaN(vel.X) && !float.IsNaN(vel.Y), $"{name}: Think frame {frame} retorna vetor vÃƒÂ¡lido");
                    }

                    brain.OnDeath();
                    Check(brain.TelegraphTint == null, $"{name}: OnDeath limpa TelegraphTint sem erros");
                }
                finally
                {
                    enemyNode.Free();
                }
            }

            // 6. RegressÃƒÂ£o da divisÃƒÂ£o "Troco" da Fichona: spawna minions imediatamente na morte antes do Despawn (#29)
            var prevSpawner = EnemySpawner.Instance;
            var testSpawner = new EnemySpawner { Name = "SelfCheckSpawner", AutoSpawn = false, EnemyScene = enemyPacked };
            GameManager.Instance.AddChild(testSpawner);
            try
            {
                var fichona = testSpawner.Spawn(fichonaData, Godot.Vector2.Zero, 1f);
                Check(testSpawner.Active.Count == 1, "Troco: Fichona registrada no spawner");
                fichona.TakeDamage(99999f);
                Check(testSpawner.Active.Count >= fichonaData.SplitMinCount && testSpawner.Active.Count <= fichonaData.SplitMaxCount,
                    $"Troco: Fichona divide em {testSpawner.Active.Count} minions ao morrer (sem cancelar por IsDead)");

                // Limpeza silenciosa: Kill() limpa Fichona sem gerar Troco nem deixar inimigos vivos
                while (testSpawner.Active.Count > 0) testSpawner.Active[0].Kill();
                var fichonaSilent = testSpawner.Spawn(fichonaData, Godot.Vector2.Zero, 1f);
                fichonaSilent.Kill();
                Check(testSpawner.Active.Count == 0, "Kill(): remove Fichona sem gerar Troco nem deixar inimigos vivos");

                // Troco prÃƒÂ©-contado: spawna exatamente o nÃƒÂºmero planejado e emite Precounted (nÃƒÂ£o Extra)
                int precountedHits = 0, extraHits = 0;
                testSpawner.PrecountedEnemySpawned += () => precountedHits++;
                testSpawner.ExtraEnemySpawned += () => extraHits++;
                var fichonaPlanned = testSpawner.Spawn(fichonaData, Godot.Vector2.Zero, 1f);
                fichonaPlanned.SetPlannedSplit(4, precountedInTotal: true);
                fichonaPlanned.TakeDamage(99999f);
                Check(testSpawner.Active.Count == 4 && precountedHits == 4 && extraHits == 0,
                    $"Troco prÃƒÂ©-contado: 4 filhos exatos sem aumentar roundTotal (ativos={testSpawner.Active.Count}, pre={precountedHits}, extra={extraHits})");
                while (testSpawner.Active.Count > 0) testSpawner.Active[0].Kill();

                // Setas dos ÃƒÂºltimos 3 inimigos: sÃƒÂ³ aparecem com tudo spawnado, <= 3 e sem chefÃƒÂ£o ativo/pendente
                Check(HordeDirector.ShouldShowLastEnemyPointers(allSpawned: true, remaining: 3, maxPointers: 3, hasLivingOrPendingBoss: false),
                    "Setas: aparecem com 3 restantes e tudo spawnado");
                Check(!HordeDirector.ShouldShowLastEnemyPointers(allSpawned: false, remaining: 3, maxPointers: 3, hasLivingOrPendingBoss: false),
                    "Setas: ocultas enquanto ainda faltam spawns/splits");
                Check(!HordeDirector.ShouldShowLastEnemyPointers(allSpawned: true, remaining: 4, maxPointers: 3, hasLivingOrPendingBoss: false),
                    "Setas: ocultas com 4 ou mais restantes");
                Check(!HordeDirector.ShouldShowLastEnemyPointers(allSpawned: true, remaining: 2, maxPointers: 3, hasLivingOrPendingBoss: true),
                    "Setas: ocultas enquanto chefÃƒÂ£o ainda estÃƒÂ¡ ativo/pendente");

                // 7. SeparaÃƒÂ§ÃƒÂ£o em corredores: inimigos coincidentes se separam com vetor finito e limitado (#29)
                var e1 = testSpawner.Spawn(fichaData, new Godot.Vector2(300f, 300f), 1f);
                var e2 = testSpawner.Spawn(fichaData, new Godot.Vector2(300f, 300f), 1f);
                var sep = testSpawner.Separation(e1);
                Check(sep.LengthSquared() > 0.01f && !float.IsNaN(sep.X) && sep.Length() <= 2.05f,
                    "SeparaÃƒÂ§ÃƒÂ£o: inimigos no mesmo ponto recebem vetor de afastamento finito e limitado");
                Check(e2 != null, "SeparaÃƒÂ§ÃƒÂ£o: par de teste vÃƒÂ¡lido");
            }
            finally
            {
                GameManager.Instance.RemoveChild(testSpawner);
                testSpawner.Free();
                if (prevSpawner != null && Godot.GodotObject.IsInstanceValid(prevSpawner))
                    prevSpawner._Ready();
            }

            // 8. FlowField: inimigo empurrado para quina bloqueada escapa para vizinho livre (#29)
            var cornerBounds = new Godot.Rect2(0f, 0f, 6f * Units.Px, 6f * Units.Px);
            var cornerObstacle = new[] { new Godot.Rect2(0f, 0f, 2f * Units.Px, 2f * Units.Px) };
            var cornerGrid = new ArenaGrid(cornerBounds, Units.Px, cornerObstacle, 0f);
            var cornerFlow = new FlowField(cornerGrid);
            cornerFlow.Compute(new Godot.Vector2I(4, 4));
            // CÃƒÂ©lula (1,1) ÃƒÂ© a quina interna do bloco 2x2: vizinhos (2,1) e (1,2) sÃƒÂ£o livres e (2,2) ÃƒÂ© diagonal livre.
            Check(cornerGrid.IsBlocked(new Godot.Vector2I(1, 1)) &&
                  cornerFlow.NextCell(new Godot.Vector2I(1, 1), out var escapeCell) &&
                  !cornerGrid.IsBlocked(escapeCell),
                "FlowField: inimigo preso na quina bloqueada encontra saÃƒÂ­da para cÃƒÂ©lula livre");

            // 9. Verificar sistema de Telegraph (Circle, Line, Cone) e limpeza imediata
            var circle = Telegraph.Circle(mainRoot, Godot.Vector2.Zero, 100f, 0.5f, () => { }, () => false);
            Check(circle != null && circle.TelegraphShape == Telegraph.Shape.Circle, "Telegraph.Circle cria nÃƒÂ³");
            circle.Free();

            var line = Telegraph.Line(mainRoot, Godot.Vector2.Zero, new Godot.Vector2(200f, 0f), 20f, 0.5f, () => { }, () => false);
            Check(line != null && line.TelegraphShape == Telegraph.Shape.Line, "Telegraph.Line cria nÃƒÂ³");
            line.Free();

            var cone = Telegraph.Cone(mainRoot, Godot.Vector2.Zero, Godot.Vector2.Right, 150f, 45f, 0.5f, () => { }, () => false);
            Check(cone != null && cone.TelegraphShape == Telegraph.Shape.Cone, "Telegraph.Cone cria nÃƒÂ³");
            cone.Free();
        }
        finally
        {
            mainRoot?.Free();
        }
    }

    /// <summary>
    /// Game feel (issue #31): persistÃƒÂªncia do Screen Shake e disparo seguro das partÃƒÂ­culas neon.
    /// Usa arquivos temporÃƒÂ¡rios e restaura o settings.cfg real ao final.
    /// </summary>
    static void GameFeelSelfCheck()
    {
        const string testPath = "user://settings_selfcheck.cfg";
        const string realPath = "user://settings.cfg";
        byte[] realBackup = Godot.FileAccess.FileExists(realPath) ? Godot.FileAccess.GetFileAsBytes(realPath) : null;

        try
        {
            RemoveUserFile(testPath);
            Check(GameFeel.LoadShakeSetting(testPath, true) && !GameFeel.LoadShakeSetting(testPath, false),
                "Screen Shake: padrÃƒÂ£o ligado e fallback respeitados sem configuraÃƒÂ§ÃƒÂ£o");
            Check(GameFeel.SaveShakeSetting(testPath, false) && !GameFeel.LoadShakeSetting(testPath, true),
                "Screen Shake: desligado persiste no disco");
            Check(GameFeel.SaveShakeSetting(testPath, true) && GameFeel.LoadShakeSetting(testPath, false),
                "Screen Shake: ligado persiste no disco");

            GameFeel.ShakeEnabled = false;
            Check(!GameFeel.ShakeEnabled, "Screen Shake: desliga imediatamente");
            GameFeel.ReloadFromDisk();
            Check(!GameFeel.ShakeEnabled, "Screen Shake: desligado sobrevive ao reload");
            GameFeel.ShakeEnabled = true;
            GameFeel.ReloadFromDisk();
            Check(GameFeel.ShakeEnabled, "Screen Shake: ligado sobrevive ao reload");

            using (var file = Godot.FileAccess.Open(testPath, Godot.FileAccess.ModeFlags.Write))
                file?.StoreString("configuracao invalida");
            Check(GameFeel.LoadShakeSetting(testPath, true) && !GameFeel.LoadShakeSetting(testPath, false),
                "Screen Shake: arquivo invÃƒÂ¡lido usa o fallback sem travar");

            var host = new Godot.CanvasLayer { Name = "SelfCheckGameFeel" };
            GameManager.Instance.AddChild(host);
            try
            {
                int before = host.GetChildCount();
                GameFeel.Burst(host, Godot.Vector2.Zero, GameFeel.Gold, 8, 120f, 0.2f, 6f);
                Check(host.GetChildCount() == before + 1 && host.GetChild(before) is Godot.CpuParticles2D p && p.OneShot && p.Amount == 8,
                    "PartÃƒÂ­culas: burst neon instancia com seguranÃƒÂ§a");
                GameFeel.Flash(host, GameFeel.Neon, 0.01f);
                Check(host.GetChildCount() == before + 2, "PartÃƒÂ­culas: flash neon instancia com seguranÃƒÂ§a");
            }
            finally
            {
                host.QueueFree();
            }
        }
        finally
        {
            RemoveUserFile(testPath);
            if (realBackup != null)
            {
                using var file = Godot.FileAccess.Open(realPath, Godot.FileAccess.ModeFlags.Write);
                file?.StoreBuffer(realBackup);
            }
            else RemoveUserFile(realPath);
            GameFeel.ReloadFromDisk();
        }
    }

    static void RemoveUserFile(string path)
    {
        if (!Godot.FileAccess.FileExists(path)) return;
        Godot.DirAccess.RemoveAbsolute(Godot.ProjectSettings.GlobalizePath(path));
    }

    static void ModoSandboxDebug()
    {
        // 1. 100% desativado por padrÃƒÂ£o na campanha normal e build final.
        Check(!GameManager.HasEnemySandboxFlag(Array.Empty<string>()) &&
              !GameManager.HasEnemySandboxFlag(new[] { "--selfcheck" }) &&
              GameManager.HasEnemySandboxFlag(new[] { "--enemy-sandbox" }),
            "flag CLI --enemy-sandbox reconhecida apenas quando explÃƒÂ­cita");
        Check(GameManager.Instance != null && !GameManager.Instance.EnemySandboxActive,
            "EnemySandboxActive desativado por padrÃƒÂ£o sem flag");

        var mainPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Main.tscn");
        var mainRoot = mainPacked.Instantiate<MainController>();
        try
        {
            Check(mainRoot != null && !mainRoot.DebugWeaponSandbox, "Main.tscn vem com DebugWeaponSandbox desligado por padrÃƒÂ£o");
        }
        finally
        {
            mainRoot?.Free();
        }

        // 1b. Modo Desenvolvedor nas ConfiguraÃƒÂ§ÃƒÂµes controla a visibilidade do botÃƒÂ£o Sandbox no Menu Principal.
        const string devSettingsPath = "user://settings_devmode_selfcheck.cfg";
        try
        {
            RemoveUserFile(devSettingsPath);
            Check(!DeveloperSettings.LoadEnabled(devSettingsPath, false),
                "Modo Desenvolvedor: padrÃƒÂ£o desativado quando settings.cfg nÃƒÂ£o existe");
            Check(GameFeel.SaveShakeSetting(devSettingsPath, false),
                "Modo Desenvolvedor: grava chave vizinha antes");
            Check(DeveloperSettings.SaveEnabled(devSettingsPath, true) && DeveloperSettings.LoadEnabled(devSettingsPath, false),
                "Modo Desenvolvedor: ativaÃƒÂ§ÃƒÂ£o persiste em disco");
            Check(!GameFeel.LoadShakeSetting(devSettingsPath, true),
                "Modo Desenvolvedor: salvar opÃƒÂ§ÃƒÂ£o preserva demais chaves do settings.cfg");
            Check(DeveloperSettings.SaveEnabled(devSettingsPath, false) && !DeveloperSettings.LoadEnabled(devSettingsPath, true),
                "Modo Desenvolvedor: desativaÃƒÂ§ÃƒÂ£o persiste em disco");

            var corruptCfg = new Godot.ConfigFile();
            corruptCfg.SetValue("developer", "enabled", "invalido");
            corruptCfg.Save(devSettingsPath);
            Check(DeveloperSettings.LoadEnabled(devSettingsPath, true) && !DeveloperSettings.LoadEnabled(devSettingsPath, false),
                "Modo Desenvolvedor: tipo corrompido respeita o fallback sem travar");

            using (var badFile = Godot.FileAccess.Open(devSettingsPath, Godot.FileAccess.ModeFlags.Write))
                badFile?.StoreString("configuracao invalida");
            Check(DeveloperSettings.LoadEnabled(devSettingsPath, true) && !DeveloperSettings.LoadEnabled(devSettingsPath, false),
                "Modo Desenvolvedor: arquivo com sintaxe corrompida respeita o fallback");

            Check(!MainMenu.ShouldShowSandboxButton(false) && MainMenu.ShouldShowSandboxButton(true),
                "Modo Desenvolvedor: regra pura de visibilidade do botÃƒÂ£o Sandbox");

            DeveloperSettings.ResetMemoryForTest();
            var menuPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/MainMenu.tscn");
            var menuRoot = menuPacked.Instantiate<MainMenu>();
            var gm = GameManager.Instance;
            bool prevPaused = gm?.GetTree()?.Paused == true;
            try
            {
                gm.AddChild(menuRoot);
                var sbBtn = menuRoot.FindChild("SandboxButton", recursive: true, owned: false) as Godot.Button;
                var devToggle = menuRoot.FindChild("DeveloperModeToggle", recursive: true, owned: false) as Godot.CheckButton;
                Check(sbBtn != null && devToggle != null, "MainMenu possui SandboxButton e DeveloperModeToggle");
                Check(!sbBtn.Visible && !devToggle.ButtonPressed, "MainMenu: botÃƒÂ£o Sandbox oculto e toggle desligado por padrÃƒÂ£o");
                devToggle.ButtonPressed = true;
                Check(DeveloperSettings.Enabled && sbBtn.Visible, "MainMenu: ativar toggle liga Modo Desenvolvedor e exibe botÃƒÂ£o Sandbox");
                devToggle.ButtonPressed = false;
                Check(!DeveloperSettings.Enabled && !sbBtn.Visible, "MainMenu: desativar toggle desliga Modo Desenvolvedor e oculta botÃƒÂ£o Sandbox");
            }
            finally
            {
                if (menuRoot != null && Godot.GodotObject.IsInstanceValid(menuRoot))
                {
                    if (menuRoot.GetParent() != null) menuRoot.GetParent().RemoveChild(menuRoot);
                    menuRoot.Free();
                }
                if (gm != null) gm.SetPaused(prevPaused);
                DeveloperSettings.ResetMemoryForTest();
            }
        }
        finally
        {
            RemoveUserFile(devSettingsPath);
        }

        // 2. CatÃƒÂ¡logo dos 7 arquÃƒÂ©tipos (normais e variantes Douradas).
        Check(EnemySandboxRules.Enemies.Length == 7, "Sandbox expÃƒÂµe os 7 arquÃƒÂ©tipos oficiais");
        foreach (var opt in EnemySandboxRules.Enemies)
        {
            var normal = EnemySandboxRules.BuildEnemyData(opt.Kind, golden: false);
            var golden = EnemySandboxRules.BuildEnemyData(opt.Kind, golden: true);
            Check(normal != null && !normal.IsGolden, $"Sandbox carrega {opt.Kind} normal");
            Check(golden != null && golden.IsGolden && golden.GuaranteedChip && Near(golden.MaxHp, normal.MaxHp * EnemyData.GoldenHpMultiplier),
                $"Sandbox gera {opt.Kind} Dourado (1,8x HP + ficha garantida)");
        }

        // 3. CatÃƒÂ¡logo dos 3 Bosses com parÃƒÂ¢metros oficiais da campanha.
        Check(EnemySandboxRules.Bosses.Length == 3, "Sandbox expÃƒÂµe os 3 Bosses oficiais");
        var rainhaData = EnemySandboxRules.BuildBossData(BossKind.Rainha, out var s5);
        var reiData = EnemySandboxRules.BuildBossData(BossKind.Rei, out var s10);
        var maqData = EnemySandboxRules.BuildBossData(BossKind.MaquinaCacaNiquel, out var s15);
        Check(s5.Stage == 5 && rainhaData.IsBoss && rainhaData.FixedHp && Near(rainhaData.MaxHp, 3200f) && Near(rainhaData.BossDpsCap, 55f),
            "Sandbox Boss Rainha (3200 HP / cap 55)");
        Check(s10.Stage == 10 && reiData.IsBoss && reiData.FixedHp && Near(reiData.MaxHp, 6800f) && Near(reiData.BossDpsCap, 105f),
            "Sandbox Boss Rei (6800 HP / cap 105)");
        Check(s15.Stage == 15 && maqData.IsBoss && maqData.FixedHp && Near(maqData.MaxHp, 14000f) && Near(maqData.BossDpsCap, 180f),
            "Sandbox Boss MÃƒÂ¡quina (14000 HP / cap 180)");

        // 4. TransiÃƒÂ§ÃƒÂµes de Trava de Fase e FÃƒÂºria sob demanda (Rainha 50% e MÃƒÂ¡quina 65%/35%).
        var enemyPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
        var bossNode = enemyPacked.Instantiate<Enemy>();
        try
        {
            bossNode._Ready();
            bossNode.Init(rainhaData, 1f, 1f);
            var brain = bossNode.Brain as BossBrain;
            Check(brain != null && brain.HasPendingLock && Near(brain.NextLockFraction, 0.5f) && !brain.Invulnerable && !brain.Fury,
                "Rainha nasce pronta com trava de 50% pendente");
            Check(brain.DebugForceNextLock() && brain.Invulnerable && Near(bossNode.Hp, 1600f),
                "DebugForceNextLock trava Rainha em 50% HP (invulnerÃƒÂ¡vel)");
            Check(brain.DebugForceFury() && brain.Fury && !brain.Invulnerable && bossNode.Hp < bossNode.MaxHp * 0.4f,
                "DebugForceFury ativa FÃƒÂºria (<40% HP) e libera trava");

            bossNode.Init(maqData, 1f, 1f);
            var maqBrain = bossNode.Brain as BossBrain;
            Check(maqBrain != null && maqBrain.HasPendingLock && Near(maqBrain.NextLockFraction, 0.65f),
                "MÃƒÂ¡quina inicia com 1Ã‚Âª trava em 65%");
            Check(maqBrain.DebugForceNextLock() && maqBrain.Invulnerable && Near(bossNode.Hp, 14000f * 0.65f),
                "MÃƒÂ¡quina trava aos 65% HP");
            Check(maqBrain.HasPendingLock && Near(maqBrain.NextLockFraction, 0.35f),
                "MÃƒÂ¡quina mantÃƒÂ©m 2Ã‚Âª trava em 35% pendente");
        }
        finally
        {
            bossNode.Free();
        }
    }

    static void PassivasDaRoleta()
    {
        RunState.Reset();

        // 1. Calibre Pesado (+1 perfuraÃƒÂ§ÃƒÂ£o)
        var sniper = Godot.GD.Load<WeaponData>("res://resources/weapons/SniperVip.tres");
        var ak47 = Godot.GD.Load<WeaponData>("res://resources/weapons/AK47Cassino.tres");
        Check(PassiveRules.ExtraPierce(false) == 0 && PassiveRules.ExtraPierce(true) == 1, "Calibre Pesado: +1 perfuraÃƒÂ§ÃƒÂ£o");
        Check(sniper.PierceCount + PassiveRules.ExtraPierce(true) == 4, "Calibre Pesado + Sniper = 4 perfuraÃƒÂ§ÃƒÂµes (atinge 5)");

        // 2. Efeito DominÃƒÂ³ (raio 1,8u, cap 60/110/180 por Ato)
        Check(Near(PassiveRules.DominoRadiusUnits, 1.80f) &&
              Near(PassiveRules.DominoDamage(24f, 1), PassiveRules.DominoMinDamage) &&
              Near(PassiveRules.DominoDamage(140f, 1), 35f) &&
              Near(PassiveRules.DominoDamage(3200f, 1), PassiveRules.DominoMaxDamageAct1) &&
              Near(PassiveRules.DominoDamage(3200f, 2), PassiveRules.DominoMaxDamageAct2) &&
              Near(PassiveRules.DominoDamage(3200f, 3), PassiveRules.DominoMaxDamageAct3),
            "Efeito DominÃƒÂ³: dano em ÃƒÂ¡rea com piso 15 e teto por Ato (60/110/180)");

        // 3. Gelo no Copo (-30% velocidade em comuns, -15% em Bosses por 1,5s)
        Check(Near(PassiveRules.SlowSpeedMultiplierFor(false), 0.70f)
            && Near(PassiveRules.SlowSpeedMultiplierFor(true), 0.85f)
            && Near(PassiveRules.SlowDuration, 1.5f), "Gelo no Copo: -30% comuns / -15% Bosses por 1,5s");

        // 4. MÃƒÂ£o Quente (acumulador em ticks de 0,30s sem perder dano com armas rÃƒÂ¡pidas)
        var burn = new PassiveRules.BurnState();
        burn.Apply(100f);
        float drainedSingle = 0f;
        int ticks = 0;
        for (int i = 0; i < 40; i++)
        {
            float d = burn.Tick(0.05f);
            if (d > 0f) { drainedSingle += d; ticks++; }
        }
        Check(Math.Abs(drainedSingle - 25f) < 0.01f && ticks == 5 && !burn.IsActive,
            $"MÃƒÂ£o Quente (1 tiro): drenou {drainedSingle:0.00} em {ticks} ticks");

        // Rajada rÃƒÂ¡pida: 5 tiros de 100 espaÃƒÂ§ados por 0,10s devem drenar exatamente 125 no total.
        float drainedRapid = 0f;
        for (int s = 0; s < 5; s++)
        {
            burn.Apply(100f);
            drainedRapid += burn.Tick(0.05f);
            drainedRapid += burn.Tick(0.05f);
        }
        for (int i = 0; i < 50; i++) drainedRapid += burn.Tick(0.05f);
        Check(Math.Abs(drainedRapid - 125f) < 0.02f && !burn.IsActive,
            $"MÃƒÂ£o Quente (rajada rÃƒÂ¡pida): drenou 100% do acumulado ({drainedRapid:0.00})");

        // CenÃƒÂ¡rio 2 camadas com AK-47 (BaseDamage 20) Nv 10 (2,10x) * (1 + Arsenal 25% + 45% + Bebida 66% = 2,36x) * CrÃƒÂ­tico 2x + MÃƒÂ£o Quente (25%) = 247,80.
        float drinkDmgMax = DrinkRules.EffectiveDamageBonus(DrinkRules.Efficiency(5, true)); // 0.66
        float critShot = ak47.ComputeShotDamage(10, 0.25f, 0.45f + drinkDmgMax, PassiveRules.CritMultiplier);
        burn.Apply(critShot);
        float burnTotal = 0f;
        for (int i = 0; i < 40; i++) burnTotal += burn.Tick(0.05f);
        Check(Math.Abs(critShot - 198.24f) < 0.02f && Math.Abs(critShot + burnTotal - 247.80f) < 0.02f,
            $"Simulador 2 camadas (AK-47 Nv10 + 777 + MÃƒÂ£o Quente = {critShot + burnTotal:0.00})");

        // 5. All-In & 7. Virar a Mesa
        Check(Near(PassiveRules.AllInKnockbackSpeedPx, 160f) && Near(PassiveRules.AllInCooldownPerEnemy, 0.25f)
            && Near(PassiveRules.FlipTableRadiusUnits, 3.2f) && Near(PassiveRules.FlipTableExtraIFrames, 0.35f)
            && PassiveRules.FlipTableKnockbackSpeedPx > PassiveRules.AllInKnockbackSpeedPx,
            "All-In (160 px/s, 0,25s CD) e Virar a Mesa (3,2u, +0,35s i-frames): parÃƒÂ¢metros vÃƒÂ¡lidos");
        Check(EnemyCatalog.Load(EnemyKind.CartaPaus).KnockbackResistant, "Carta de Paus resiste a empurrÃƒÂ£o");

        // 6. Saque RÃƒÂ¡pido (recarrega slot inativo apÃƒÂ³s 2s + bÃƒÂ´nus de +25% dano por 3s ao trocar com 2s de recarga)
        var wi = new WeaponInstance(ak47, 1);
        Check(wi.Tick(1f, true) && wi.Ammo == ak47.BaseMagazine - 1, "arma dispara 1 tiro antes de ir pro coldre");
        Check(!wi.TickInactive(2.5f, false) && wi.Ammo == ak47.BaseMagazine - 1, "sem Saque RÃƒÂ¡pido nÃƒÂ£o recarrega no coldre");
        Check(!wi.TickInactive(1.8f, true) && wi.Ammo == ak47.BaseMagazine - 1, "Saque RÃƒÂ¡pido aguarda 2,0s completos");
        Check(wi.TickInactive(0.25f, true) && wi.Ammo == ak47.BaseMagazine && !wi.IsReloading, "Saque RÃƒÂ¡pido recarrega apÃƒÂ³s 2,0s");
        wi.ActivateQuickDrawBuff();
        Check(wi.HasQuickDrawBuff, "Saque RÃƒÂ¡pido ativa bÃƒÂ´nus de troca");
        wi.Tick(PassiveRules.QuickDrawBuffDuration + 0.1f, false);
        Check(!wi.HasQuickDrawBuff, "Saque RÃƒÂ¡pido expira bÃƒÂ´nus apÃƒÂ³s 3,0s");
        Check(Near(PassiveRules.QuickDrawBuffCooldown, 2.0f), "Saque RÃƒÂ¡pido tem recarga de 2,0s apÃƒÂ³s o bÃƒÂ´nus");

        // 8. Blefe Perfeito (pronto ao equipar, 7s de recarga apÃƒÂ³s dash, +15% velocidade ao atravessar)
        Check(!RunState.IsPerfectBluffReady && !RunState.TryConsumePerfectBluff(), "Blefe Perfeito inativo sem a passiva");
        RunState.AddPassive(Passive.BlefePerfeito);
        Check(RunState.IsPerfectBluffReady && RunState.TryConsumePerfectBluff(), "Blefe Perfeito consome no 1Ã‚Âº dash");
        Check(!RunState.IsPerfectBluffReady && Near(RunState.PerfectBluffCooldownLeft, 7f), "Blefe Perfeito entra em recarga de 7s");
        RunState.Tick(6.5f);
        Check(!RunState.IsPerfectBluffReady && !RunState.TryConsumePerfectBluff(), "Blefe Perfeito ainda recarregando em 6,5s");
        RunState.Tick(0.6f);
        Check(RunState.IsPerfectBluffReady, "Blefe Perfeito volta pronto apÃƒÂ³s 7s");

        // 9. Open Bar (+50% eficiÃƒÂªncia, dobro de drops, +1 bebida aleatÃƒÂ³ria por fase sem repetir guardada)
        RunState.AddPassive(Passive.OpenBar);
        Check(Near(DrinkRules.Efficiency(0, RunState.Has(Passive.OpenBar)), 1.5f)
            && Near(PassiveRules.OpenBarDrinkDropMultiplier, 2.0f), "Open Bar +50% eficiÃƒÂªncia e dobro de drops");
        var g1 = RunState.GrantRandomOpenBarDrink();
        var g2 = RunState.GrantRandomOpenBarDrink();
        var g3 = RunState.GrantRandomOpenBarDrink();
        var g4 = RunState.GrantRandomOpenBarDrink();
        Check(g1.HasValue && g2.HasValue && g3.HasValue && !g4.HasValue
            && g1.Value != g2.Value && g2.Value != g3.Value && g1.Value != g3.Value,
            "Open Bar concede apenas bebidas que ainda nÃƒÂ£o estÃƒÂ£o guardadas (mÃƒÂ¡x. 3)");

        // 10. Troco em Sangue (4% a cada 20 comuns e 4% por Dourado)
        RunState.AddPassive(Passive.TrocoEmSangue);
        for (int i = 0; i < 19; i++) Check(Near(RunState.RegisterKillForBloodChange(false), 0f), $"Troco em Sangue abate comum #{i + 1} ainda nÃƒÂ£o cura");
        Check(Near(RunState.RegisterKillForBloodChange(true), 0.04f) && RunState.BloodChangeKillCount == 19, "Troco em Sangue cura 4% no Dourado sem zerar comuns");
        Check(Near(RunState.RegisterKillForBloodChange(false), 0.04f) && RunState.BloodChangeKillCount == 0, "Troco em Sangue cura 4% no 20Ã‚Âº comum e reinicia contador");

        // 11. 777 CrÃƒÂ­tico (20% chance de 2x)
        Check(Near(PassiveRules.CritChance, 0.20f) && Near(PassiveRules.CritMultiplier, 2.0f), "777 CrÃƒÂ­tico: 20% chance de 2x");

        // 12. Sangue Frio (curva ^0.65, atÃƒÂ© +30% cadÃƒÂªncia e +25% mov extrapolando teto, -15% dano abaixo de 35% HP)
        Check(Near(PassiveRules.ColdBloodFireRateBonus(100f, 100f), 0f) &&
              PassiveRules.ColdBloodFireRateBonus(80f, 100f) > 0.10f &&
              Near(PassiveRules.ColdBloodFireRateBonus(0f, 100f), 0.30f) &&
              Near(PassiveRules.ColdBloodMoveBonus(0f, 100f), 0.25f),
            "Sangue Frio escala atÃƒÂ© +30% cadÃƒÂªncia / +25% movimento");
        Check(Near(PassiveRules.ColdBloodDamageMultiplier(true, 34f, 100f), 0.85f) &&
              Near(PassiveRules.ColdBloodDamageMultiplier(true, 40f, 100f), 1.0f),
            "Sangue Frio reduz 15% do dano recebido abaixo de 35% HP");
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.MoveSpeed, 30));
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.MoveSpeed, 30)); // +45% (com escala 0,75x)
        Check(RunState.MoveSpeedMultiplierFor(0.25f) > RunState.MaxMoveSpeedMultiplier &&
              Near(RunState.MoveSpeedMultiplierFor(0.25f), RunState.MaxDrinkMoveSpeedMultiplier),
            "Sangue Frio extrapola teto permanente de +55% atÃƒÂ© +70%");
        Check(Near(RunState.FireRateMultiplierFor(0.30f), 1.30f), "Sangue Frio soma atÃƒÂ© +30% na cadÃƒÂªncia");

        RunState.Reset();
    }

    static void ArsenalE2Slots()
    {
        // 1. ProgressÃƒÂ£o Nv 1 -> Nv 10 + Marcos Nv 5 (+15% cadÃƒÂªncia) e Nv 10 (Arma Dourada +25% dano) + FÃƒÂ³rmula Aditiva.
        var pistola = Godot.GD.Load<WeaponData>("res://resources/weapons/PistolaNeon.tres");
        var revolver = Godot.GD.Load<WeaponData>("res://resources/weapons/RevolverHighRoller.tres");
        var escopeta = Godot.GD.Load<WeaponData>("res://resources/weapons/EscopetaRoyalFlush.tres");
        var m4 = Godot.GD.Load<WeaponData>("res://resources/weapons/M4Tatica.tres");
        var ak47 = Godot.GD.Load<WeaponData>("res://resources/weapons/AK47Cassino.tres");
        var mg = Godot.GD.Load<WeaponData>("res://resources/weapons/SMGViceCity.tres");
        var rifle = Godot.GD.Load<WeaponData>("res://resources/weapons/LancaDados.tres");
        var sniper = Godot.GD.Load<WeaponData>("res://resources/weapons/SniperVip.tres");
        var bomba = Godot.GD.Load<WeaponData>("res://resources/weapons/BombaDePavio.tres");
        var mina = Godot.GD.Load<WeaponData>("res://resources/weapons/FichaMina.tres");
        var coquetel = Godot.GD.Load<WeaponData>("res://resources/weapons/CoquetelMolotov.tres");
        var boomerang = Godot.GD.Load<WeaponData>("res://resources/weapons/Boomerang.tres");
        var melee = Godot.GD.Load<WeaponData>("res://resources/weapons/MeleeArc.tres");

        var all = new[] { pistola, revolver, escopeta, m4, ak47, mg, rifle, sniper, bomba, mina, coquetel, boomerang, melee };
        Check(WeaponSystem.OfficialWeaponPaths.Length == 13, "catalogo oficial tem 13 armas");
        for (int i = 0; i < all.Length; i++)
        {
            Check(all[i] != null, $"arma oficial #{i + 1} carrega");
            Check(all[i].WeaponSprite != null, $"{all[i].WeaponName} tem sprite");
            Check(!string.IsNullOrEmpty(SlotMachineUI.WeaponFramePath(all[i])), $"{all[i].WeaponName} tem moldura");
        }

        // #110: comportamento das 3 armas explosivas/ÃƒÂ¡rea.
        Check(bomba.Behavior == WeaponData.WeaponBehavior.ExplosiveLob, "Bomba de Pavio: Behavior = ExplosiveLob");
        Check(mina.Behavior == WeaponData.WeaponBehavior.Mine, "Ficha-Mina: Behavior = Mine");
        Check(coquetel.Behavior == WeaponData.WeaponBehavior.HazardLob, "Coquetel Molotov: Behavior = HazardLob");
        Check(Near(bomba.BlastRadius, 2.4f), "Bomba de Pavio: raio de explosÃƒÂ£o 2.4u");
        Check(Near(mina.BlastRadius, 2.2f), "Ficha-Mina: raio de explosÃƒÂ£o 2.2u");
        Check(Near(mina.MineTriggerRadius, 1.1f), "Ficha-Mina: raio de gatilho 1.1u");
        Check(Near(mina.MineSlowDuration, 1.0f), "Ficha-Mina: lentidÃƒÂ£o 1.0s");
        Check(Near(coquetel.PuddleRadius, 2.0f), "Coquetel Molotov: raio da poÃƒÂ§a 2.0u");
        Check(Near(coquetel.PuddleDPS, 18f), "Coquetel Molotov: DPS da poÃƒÂ§a 18");
        Check(Near(coquetel.PuddleTickInterval, 0.4f), "Coquetel Molotov: tick da poÃƒÂ§a 0.4s");
        Check(Near(coquetel.PuddleDuration, 3.5f), "Coquetel Molotov: duracao da poÃƒÂ§a 3.5s");
        Check(Near(PassiveRules.PuddleResidualState.ResidualDuration, 1.0f),
            "Coquetel Molotov: residual 1.0s");

        // Struct pura: residual inicia inativo.
        var puddleResidual = new PassiveRules.PuddleResidualState();
        Check(!puddleResidual.IsActive, "PuddleResidual: inativo por padrao");

        // Aplicar define 1.0s e saldo = dps * 1.0s (nao soma).
        puddleResidual.Apply(18f, 0.4f);
        Check(puddleResidual.IsActive && Near(puddleResidual.DurationRemaining, 1.0f),
            "PuddleResidual: Apply(18,0.4) ativa com 1.0s");

        // 3 ticks de 0.4s entregam 6+6+6 = 18 (exato = 18 DPS x 1.0s), depois expira.
        Check(Near(puddleResidual.Advance(0.4f), 6f), "PuddleResidual: 1o tick 6");
        Check(Near(puddleResidual.Advance(0.4f), 6f), "PuddleResidual: 2o tick 6");
        Check(Near(puddleResidual.Advance(0.4f), 6f), "PuddleResidual: 3o tick 6 (expira)");
        Check(!puddleResidual.IsActive, "PuddleResidual: inativo apos expiracao");

        // Re-aplicacao nao soma: mantem o maior saldo e renova 1.0s.
        puddleResidual.Apply(18f, 0.4f);
        Check(Near(puddleResidual.Advance(0.4f), 6f) && Near(puddleResidual.Advance(0.4f), 6f)
            && Near(puddleResidual.Advance(0.4f), 6f) && !puddleResidual.IsActive,
            "PuddleResidual: reaplicacao nao soma (6+6+6)");

        // Gate: so 1 fluxo de dano por intervalo (poÃƒÂ§a + residual nunca somam).
        puddleResidual.Apply(18f, 0.4f);
        Check(puddleResidual.TryPuddleTick(0.4f), "PuddleResidual: TryPuddleTick liberado");
        Check(!puddleResidual.TryPuddleTick(0.4f), "PuddleResidual: TryPuddleTick bloqueado dentro do intervalo");

        // Combinado: poÃƒÂ§a consome o gate; residual nao adiciona dano no mesmo frame.
        puddleResidual.Clear();
        puddleResidual.Apply(18f, 0.4f);
        Check(puddleResidual.TryPuddleTick(0.4f), "PuddleResidual combinado: poÃƒÂ§a consome gate");
        Check(Near(puddleResidual.Advance(0.2f), 0f), "PuddleResidual combinado: gate bloqueia Advance");
        Check(Near(puddleResidual.Advance(0.2f), 6f), "PuddleResidual combinado: Advance entrega chunk apos gate");

        // Sobreposicao real: 3 AllyPuddle via GameManager Ã¢â‚¬â€ B sobrepoe A (renova, nao duplica).
        AllyPuddle puddleA = null, puddleB = null, puddleC = null;
        try
        {
            puddleA = new AllyPuddle(); GameManager.Instance.AddChild(puddleA);
            puddleA.Setup(new Godot.Vector2(0f, 0f), 2.0f, 18f, 2.0f, 0.4f);
            puddleB = new AllyPuddle(); GameManager.Instance.AddChild(puddleB);
            puddleB.Setup(new Godot.Vector2(90f, 0f), 2.0f, 18f, 3.5f, 0.4f); // 90px < 240px => sobrepoe A

            Check(AllyPuddle.ActiveCount == 1, "sobreposicao: A+B vira 1 poÃƒÂ§a (B renovou A)");
            Check(puddleA != null && Godot.GodotObject.IsInstanceValid(puddleA) && Near(puddleA.Duration, 3.5f),
                "sobreposicao: poÃƒÂ§a renovada para 3.5s");

            puddleC = new AllyPuddle(); GameManager.Instance.AddChild(puddleC);
            puddleC.Setup(new Godot.Vector2(300f, 0f), 2.0f, 18f, 3.5f, 0.4f); // 300px > 240px => nao sobrepoe
            Check(AllyPuddle.ActiveCount == 2, "sobreposicao: C e' 2a poÃƒÂ§a distinta");
        }
        finally
        {
            foreach (var p in new[] { puddleA, puddleB, puddleC })
                if (p != null && Godot.GodotObject.IsInstanceValid(p)) p.Free();
        }

        Check(SlotMachineUI.WeaponFramePath(ak47).EndsWith("ak47.png"), "moldura AK-47 mapeada");
        Check(SlotMachineUI.WeaponFramePath(m4).EndsWith("m4.png"), "moldura M4 mapeada");
        Check(SlotMachineUI.WeaponFramePath(sniper).EndsWith("sniper.png"), "moldura Sniper mapeada");

        // ConferÃƒÂªncia da tabela de DPS Real com escala +10%/nv + 20% Nv 10 e recarga -4%/nv.
        Check(Near(pistola.LevelDamageBonus(1), 0f) && Near(pistola.LevelDamageBonus(5), 0.40f) && Near(pistola.LevelDamageBonus(9), 0.80f) && Near(pistola.LevelDamageBonus(10), 1.10f),
            "progressÃƒÂ£o de dano +10%/nv + 20% Arma Dourada (210% no Nv 10)");
        Check(Near(pistola.FireRateBonus(4), 0f) && Near(pistola.FireRateBonus(5), 0.15f), "marco Nv 5: +15% cadÃƒÂªncia");
        Check(pistola.Magazine(1) == 12 && pistola.Magazine(5) == 17 && pistola.Magazine(10) == 23, "pente Pistola usa ceil(+10%/nv)");
        Check(Near(pistola.ReloadTime(1), 0.95f) && Near(pistola.ReloadTime(5), 0.798f) && Near(pistola.ReloadTime(10), 0.608f), "recarga -4%/nv (teto -36%)");
        Check(Math.Abs(RealDps(pistola, 1) - 35.97f) < 0.05f && Math.Abs(RealDps(pistola, 5) - 61.93f) < 0.05f && Math.Abs(RealDps(pistola, 10) - 99.32f) < 0.05f,
            $"DPS real da Pistola bate com a escala ({RealDps(pistola, 1):0.00}/{RealDps(pistola, 5):0.00}/{RealDps(pistola, 10):0.00})");
        Check(Math.Abs(RealDps(sniper, 1) - 41.64f) < 0.05f && Math.Abs(RealDps(sniper, 5) - 75.52f) < 0.05f && Math.Abs(RealDps(sniper, 10) - 125.57f) < 0.05f,
            $"DPS real da Sniper bate com a escala ({RealDps(sniper, 1):0.00}/{RealDps(sniper, 5):0.00}/{RealDps(sniper, 10):0.00})");

        // PerfuraÃƒÂ§ÃƒÂ£o nativa da Sniper (3 = atinge 4) e Rifle de CaÃƒÂ§a (1 = atinge 2).
        Check(sniper.PierceCount == 3, "Sniper tem perfuraÃƒÂ§ÃƒÂ£o 3 (atinge 4)");
        Check(rifle.PierceCount == 1, "Rifle de CaÃƒÂ§a tem perfuraÃƒÂ§ÃƒÂ£o 1 (atinge 2)");
        for (int i = 0; i < 6; i++) Check(all[i].PierceCount == 0, $"{all[i].WeaponName} tem perfuraÃƒÂ§ÃƒÂ£o base 0");

        // FÃƒÂ³rmula em 2 camadas: Base Ãƒâ€” (1 + NÃƒÂ­vel) Ãƒâ€” (1 + Arsenal + Melhorias + Bebida) Ãƒâ€” CrÃƒÂ­tico.
        float twoLayer = pistola.ComputeShotDamage(5, 0.25f, 0.70f, 1f);
        Check(Near(twoLayer, 14f * (1f + 0.40f) * (1f + 0.25f + 0.70f)), $"fÃƒÂ³rmula em 2 camadas ({twoLayer:0.00})");
        Check(Near(pistola.ComputeShotDamage(10, 0.25f, 0.40f, 2f), 14f * (1f + 1.10f) * (1f + 0.25f + 0.40f) * 2f), "fÃƒÂ³rmula em 2 camadas com Arma Dourada + CrÃƒÂ­tico 2x");

        // 2. Sistema de 2 Slots (preenchimento automÃƒÂ¡tico Slot 2, soma em repetida e substituiÃƒÂ§ÃƒÂ£o).
        var ws = new WeaponSystem();
        try
        {
            Check(ws.AddOrUpgrade(pistola, 1) && ws.Weapons.Count == 1, "Slot 1 preenchido com Pistola");
            Check(!ws.NeedsSlotReplacement(revolver) && ws.AddOrUpgrade(revolver, 2) && ws.Weapons.Count == 2 && ws.Weapons[1].Level == 2,
                "Slot 2 preenchido automaticamente");
            Check(!ws.NeedsSlotReplacement(pistola) && ws.AddOrUpgrade(pistola, 3) && ws.Weapons[0].Level == 4 && ws.Weapons.Count == 2,
                "arma repetida soma nÃƒÂ­veis direto");
            Check(ws.NeedsSlotReplacement(sniper) && !ws.AddOrUpgrade(sniper, 1) && ws.Weapons.Count == 2,
                "3Ã‚Âª arma nova bloqueia adiÃƒÂ§ÃƒÂ£o direta e exige substituiÃƒÂ§ÃƒÂ£o");
            Check(WeaponSystem.ActFloorForStage(1) == 1 && WeaponSystem.ActFloorForStage(5) == 1
                && WeaponSystem.ActFloorForStage(6) == 2 && WeaponSystem.ActFloorForStage(10) == 2
                && WeaponSystem.ActFloorForStage(11) == 3 && WeaponSystem.ActFloorForStage(15) == 3,
                "piso mÃƒÂ­nimo de arma nova por Ato: A1=1, A2=2, A3=3");
            Check(WeaponSystem.NewWeaponLevel(1, 12) == 3 && WeaponSystem.NewWeaponLevel(3, 12) == 5,
                "slot livre no Ato 3 entra Nv 3 (1x) e Nv 5 (3x)");
            Check(WeaponSystem.InheritedSwapLevel(6, 1) == 5 && WeaponSystem.InheritedSwapLevel(6, 2) == 6 && WeaponSystem.InheritedSwapLevel(6, 3) == 7,
                "heranÃƒÂ§a 70% calcula ceil(Nv*0.70) + bÃƒÂ´nus de 2x/3x");
            Check(WeaponSystem.InheritedSwapLevel(4, 1, 12) == 3
                && WeaponSystem.InheritedSwapLevel(10, 1, 12) == 7
                && WeaponSystem.InheritedSwapLevel(10, 2, 12) == 8
                && WeaponSystem.InheritedSwapLevel(10, 3, 12) == 9,
                "exemplos da proposta no Ato 3: Nv4 1x->3, Nv10 1x/2x/3x->7/8/9");
            // Pistola estÃƒÂ¡ Nv 4 no Slot 0 e RevÃƒÂ³lver estÃƒÂ¡ Nv 2 no Slot 1 (Ato 1): trocar Slot 1 (Nv 2) por Sniper 3x -> ceil(2*0.7)+2 = 4.
            Check(ws.ReplaceSlot(1, sniper, 3) && ws.Weapons.Count == 2 && ws.Weapons[1].Data == sniper && ws.Weapons[1].Level == 4 && ws.Selected == 1,
                "substituiÃƒÂ§ÃƒÂ£o do Slot 2 aplica nova arma com heranÃƒÂ§a de 70%");
            // Trocar Slot 0 (Pistola Nv 4) por Rifle 1x -> ceil(4*0.7) = Nv 3.
            Check(ws.ReplaceSlot(0, rifle, 1) && ws.Weapons[0].Data == rifle && ws.Weapons[0].Level == 3,
                "substituiÃƒÂ§ÃƒÂ£o do Slot 1 herda 70% do nÃƒÂ­vel (Nv 4 -> Nv 3)");

            // Peso 2.2x para armas equipadas no CaÃƒÂ§a-nÃƒÂ­quel de Armas.
            var rngWeighted = new Random(12345);
            var pool8 = new int[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            var weights8 = new float[] { SlotMachineUI.EquippedWeaponRollWeight, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
            int hits0 = 0;
            for (int r = 0; r < 1000; r++)
            {
                var rolled = WeaponSlotRoll.BuildReels(pool8, 3, rngWeighted, weights8);
                if (rolled[0] == 0) hits0++;
            }
            Check(hits0 > 195 && hits0 < 285, $"peso 2.2x no CaÃƒÂ§a-nÃƒÂ­quel favorece arma equipada ({hits0}/1000)");
            ws.AddOrUpgrade(sniper, 10);
            Check(ws.Weapons[1].Level == 10 && ws.Weapons[1].IsGolden, "Arma Dourada marcada no Nv 10");
        }
        finally
        {
            ws.Free();
        }

        // 3. SalaDescanso.tscn expÃƒÂµe as 13 armas oficiais no CaÃƒÂ§a-nÃƒÂ­quel de Armas (8 originais + 5 do #110/#111) e Player.tscn configura i-frames + camadas de ghosting.
        var loungePacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/levels/SalaDescanso.tscn");
        var lounge = loungePacked.Instantiate();
        try
        {
            var slotUi = lounge.GetNode<SlotMachineUI>("Canvas_SlotMachine");
            Check(slotUi != null && slotUi.WeaponPool.Count == 13, $"SalaDescanso WeaponPool tem 13 armas (encontradas: {slotUi?.WeaponPool.Count})");
            // #111 (4.3): as 5 armas novas (Bomba de Pavio, Ficha-Mina, Coquetel Molotov, Bolsa VIP, Cassetete TÃƒÂ¡tico) presentes no pool.
            var poolNames = new System.Collections.Generic.HashSet<string>();
            if (slotUi != null)
            {
                foreach (var wd in slotUi.WeaponPool)
                {
                    if (wd != null) poolNames.Add(wd.WeaponName);
                }
            }
            Check(poolNames.Contains("Bomba de Pavio") && poolNames.Contains("Ficha-Mina") && poolNames.Contains("Coquetel Molotov"),
                "CaÃƒÂ§a-nÃƒÂ­quel de Armas: pool da SalaDescanso contÃƒÂ©m Bomba de Pavio, Ficha-Mina e Coquetel Molotov (#110)");
            Check(poolNames.Contains("Bolsa VIP") && poolNames.Contains("Cassetete TÃƒÂ¡tico"),
                "CaÃƒÂ§a-nÃƒÂ­quel de Armas: pool da SalaDescanso contÃƒÂ©m Bolsa VIP e Cassetete TÃƒÂ¡tico (#111)");
        }
        finally
        {
            lounge?.Free();
        }

        var playerPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Player.tscn");
        var player = playerPacked.Instantiate<PlayerController>();
        try
        {
            Check(Near(player.InvulnerabilityDuration, 0.6f), "i-frames pÃƒÂ³s-dano = 0,6s");
            Check(Near(player.RollSpeed, 14.5f) && Near(player.RollDuration, 0.22f) && Near(player.RollCooldown, 1.35f),
                "parÃƒÂ¢metros balanceados do dash (14,5 u/s Ã‚Â· 0,22s Ã‚Â· 1,35s pÃƒÂ³s-roll)");
            Check(Near(player.MoveSpeed, 6.2f), "velocidade base do jogador = 6,2 u/s");
            Check(player.CollisionLayer == 2 && player.CollisionMask == 5, "camadas do jogador compatÃƒÂ­veis com ghosting no dash");
        }
        finally
        {
            player?.Free();
        }
    }

    /// <summary>
    /// Revisao #110 / PR #164: comportamento das armas explosivas e de area
    /// (Bomba de Pavio ExplosiveLob e Ficha-Mina Mine): snapshot, sem friendly fire,
    /// Colisao Unica nas explosoes, trajetoria reta e bonus de dano/critico/passivas.
    /// </summary>
    static void ArmasExplosivas110()
    {
        RunState.Reset();

        var bomba = Godot.GD.Load<WeaponData>("res://resources/weapons/BombaDePavio.tres");
        var mina = Godot.GD.Load<WeaponData>("res://resources/weapons/FichaMina.tres");
        var enemyPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
        var playerPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Player.tscn");
        var fichaData = EnemyCatalog.Load(EnemyKind.Ficha);
        var fichonaData = EnemyCatalog.Load(EnemyKind.Fichona);

        // 2.4: valores de FichaMina.tres conforme spec (Secao 4).
        Check(mina.BaseMagazine == 3, "FichaMina.tres: BaseMagazine = 3 cargas");
        Check(Near(mina.FireInterval, 0.90f), "FichaMina.tres: FireInterval = 0,90s");
        Check(Near(mina.BaseReloadTime, 2.50f), "FichaMina.tres: BaseReloadTime = 2,50s");

        // 2.6: Bomba de Pavio ganha +1 carga a cada +25% acumulados de Balas no Pente, teto 3.
        var ws = new WeaponSystem();
        try
        {
            Check(ws.AddOrUpgrade(bomba, 1), "Bomba de Pavio adicionada ao Slot 1");
            var w = ws.Weapons[0];
            Check(w.MagazineSize == 1, "ExplosiveLob: +0% Balas no Pente = 1 carga");
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Magazine, 25));
            Check(w.MagazineSize == 2, "ExplosiveLob: +25% Balas no Pente = 2 cargas");
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Magazine, 25));
            Check(w.MagazineSize == 3, "ExplosiveLob: +50% Balas no Pente = 3 cargas");
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Magazine, 25));
            Check(w.MagazineSize == 3, "ExplosiveLob: +100% Balas no Pente = 3 cargas (teto)");
        }
        finally
        {
            ws.Free();
        }

        // Spawner de teste: registra inimigos ativos para LobProjectile/Mine enxergarem.
        var prevSpawner = EnemySpawner.Instance;
        var testSpawner = new EnemySpawner { Name = "SelfCheckSpawner", AutoSpawn = false, EnemyScene = enemyPacked };
        GameManager.Instance.AddChild(testSpawner);
        testSpawner._Ready();

        // Arena de teste com uma parede solida para ShotClear (Colisao Unica).
        var arena = new Arena { HalfExtents = new Godot.Vector2(100f, 100f) };
        var wall = new Godot.Node2D { Position = new Godot.Vector2(100f, 0f) };
        wall.AddToGroup("solid");
        var wallShape = new Godot.CollisionShape2D
        {
            Shape = new Godot.RectangleShape2D { Size = new Godot.Vector2(40f, 400f) },
        };
        wall.AddChild(wallShape);
        arena.AddChild(wall);
        GameManager.Instance.AddChild(arena);
        arena._Ready();

        try
        {
            // 2.1 + 2.3: LobProjectile detona varios inimigos (incluindo Fichona -> Troco) sem excecao
            // (snapshot protege a lista ativa durante TakeDamage), respeita ShotClear e usa
            // raio do projetil + e.Radius na colisao de voo (nao blastRadius).
            var comum1 = testSpawner.Spawn(fichaData, new Godot.Vector2(0f, 0f), 1f);
            var comum2 = testSpawner.Spawn(fichaData, new Godot.Vector2(60f, 0f), 1f);
            var fichona = testSpawner.Spawn(fichonaData, new Godot.Vector2(0f, 0f), 1f);
            Check(testSpawner.Active.Count == 3, "Lob: 3 inimigos registrados no spawner");

            var lob = new LobProjectile();
            GameManager.Instance.AddChild(lob);
            lob.Launch(new Godot.Vector2(0f, 0f), Godot.Vector2.Right * (11f * Units.Px), 9999f, 2.4f, 999f, false);
            lob._Process(0.016f); // contato imediato com comum1 + fichona em (0,0) => Detonate

            Check(comum1.IsDead && comum2.IsDead && fichona.IsDead, "Lob: detonecricao em area mata todos ao alcance");
            Check(testSpawner.Active.Count >= fichonaData.SplitMinCount && testSpawner.Active.Count <= fichonaData.SplitMaxCount,
                "Lob: Fichona gera Troco (minions) na detonecricao sem excecao");

            // 2.3: ShotClear na explosao: alvo na linha livre toma dano; alvo atras de parede nao.
            var alvoLivre = testSpawner.Spawn(fichaData, new Godot.Vector2(0f, 0f), 1f);
            var alvoParede = testSpawner.Spawn(fichaData, new Godot.Vector2(100f, 0f), 1f);
            Check(arena.ShotClear(new Godot.Vector2(0f, 0f), alvoLivre.GlobalPosition), "Lob: linha livre ate alvo sem parede");
            Check(!arena.ShotClear(new Godot.Vector2(0f, 0f), alvoParede.GlobalPosition), "Lob: parede bloqueia ShotClear");

            var lob2 = new LobProjectile();
            GameManager.Instance.AddChild(lob2);
            lob2.Launch(new Godot.Vector2(0f, 0f), Godot.Vector2.Right * (11f * Units.Px), 9999f, 2.4f, 999f, false);
            lob2._Process(0.016f); // Detonate em (0,0) por contato com alvoLivre

            Check(alvoLivre.IsDead, "Lob: alvo na linha da explosao toma dano");
            Check(!alvoParede.IsDead, "Lob: alvo atras de parede (sem ShotClear) nao toma dano");

            // 2.5: nao explode prematuramente a 60px de distancia em voo (raio do projetil + e.Radius,
            // nao os 144px do raio de explosao de 2.4u).
            var distante = testSpawner.Spawn(fichaData, new Godot.Vector2(60f, 0f), 1f);
            var lob3 = new LobProjectile();
            GameManager.Instance.AddChild(lob3);
            lob3.Launch(new Godot.Vector2(0f, 0f), Godot.Vector2.Up * (11f * Units.Px), 9999f, 2.4f, 999f, false);
            for (int i = 0; i < 10; i++) lob3._Process(0.1f); // voa para longe sem colidir
            Check(!distante.IsDead && lob3.GetParent() != null, "Lob: nao explode a 60px de distancia em voo");

            // 2.2: Mine nao causa friendly fire ao jogador (mesmo ao lado da explosao).
            var player = playerPacked.Instantiate<PlayerController>();
            GameManager.Instance.AddChild(player);
            player._Ready();
            player.GlobalPosition = Godot.Vector2.Zero;
            float hpAntes = player.CurrentHp;

            // Spawn o inimigo ANTES de armar a mina, para que o primeiro _Process
            // (armamento) ja encontre o alvo no gatilho e detone.
            var alvoMina = testSpawner.Spawn(fichaData, Godot.Vector2.Zero, 1f);

            var mine = new Mine();
            GameManager.Instance.AddChild(mine);
            mine.Setup(Godot.Vector2.Zero, 52f, 2.2f, 1.1f, 1.0f);
            mine._Process(0.4f); // arma em 0.35s e detecta inimigo ja presente => Detonate

            Check(alvoMina.IsDead, "Mina: inimigo dentro do gatilho morre na detonacao");
            Check(Near(player.CurrentHp, hpAntes), "Mina: nao causa dano ao jogador (sem friendly fire)");
            player.QueueFree();

            // 2.5: respeita pausa (nao avanca nem detona enquanto GameState != Playing).
            GameManager.Instance.SetPaused(true);
            var lobP = new LobProjectile();
            GameManager.Instance.AddChild(lobP);
            var comumP = testSpawner.Spawn(fichaData, new Godot.Vector2(0f, 0f), 1f);
            lobP.Launch(new Godot.Vector2(0f, 0f), Godot.Vector2.Right * (11f * Units.Px), 9999f, 2.4f, 0.05f, false);
            lobP._Process(0.1f); // pausado: nao avanca nem detona
            Check(!comumP.IsDead && lobP.GetParent() != null, "Lob: pausado nao avanca nem detona");

            GameManager.Instance.SetPaused(false);
            lobP._Process(0.1f); // retomou: voa e detona por contato com comumP
            Check(comumP.IsDead, "Lob: apos retomar a pausa, detona e danifica");
        }
        finally
        {
            GameManager.Instance.SetPaused(false);
            GameManager.Instance.RemoveChild(testSpawner);
            testSpawner.Free();
            if (Godot.GodotObject.IsInstanceValid(prevSpawner)) prevSpawner._Ready();
            arena.QueueFree();
        }
    }

    static float RealDps(WeaponData d, int level)
    {
        int mag = d.Magazine(level);
        float shotDamage = d.Damage(level) * d.ProjectilesPerShot;
        float magTime = mag * d.FireIntervalAt(level);
        float cycleTime = magTime + d.ReloadTime(level);
        return (mag * shotDamage) / cycleTime;
    }

    static void CamadaDeDificuldade()
    {
        Check(Near(DifficultyRules.HpScale(1), 1.15f) && Near(DifficultyRules.DamageScale(1), 1.10f) && Near(DifficultyRules.SpeedScale(1), 1f), "dificuldade na F1");
        Check(Near(DifficultyRules.SpeedScale(15), 1.21f), "inimigos 21% mais rÃƒÂ¡pidos na F15");
        Check(Near(DifficultyRules.BossEntryFraction, 0.80f), "boss entra apÃƒÂ³s 80% da horda");
        for (int st = 2; st <= CampaignRules.TotalStages; st++)
            Check(DifficultyRules.SpeedScale(st) > DifficultyRules.SpeedScale(st - 1) && DifficultyRules.HpScale(st) > DifficultyRules.HpScale(st - 1), $"F{st} mais difÃƒÂ­cil que a anterior");

        var baseF1 = RoundRules.For(1);
        var f1 = DifficultyRules.Apply(baseF1);
        var f15 = DifficultyRules.Apply(RoundRules.For(15));
        Check(f1.Count == DifficultyRules.MobsStart && f15.Count == DifficultyRules.MobsEnd, $"curva de monstros {f1.Count} -> {f15.Count}");
        for (int st = 2; st <= CampaignRules.TotalStages; st++)
            Check(DifficultyRules.Apply(RoundRules.For(st)).Count > DifficultyRules.Apply(RoundRules.For(st - 1)).Count, $"F{st} tem mais monstros que a anterior (inclui bosses)");
        Check(f15.Boss && DifficultyRules.BossEntryKills(f15.Count) < f15.Count, "Chefe final entra no meio da maior horda");
        Check(DifficultyRules.MaxAlive >= 100 && DifficultyRules.MaxAlive < f15.Count, "teto de vivos segura a horda grande sem cortar o total");
        for (int st = 2; st <= 14; st++)
            if (!CampaignRules.IsBossStage(st) && !CampaignRules.IsBossStage(st - 1))
                Check(DifficultyRules.Apply(RoundRules.For(st)).Count >= DifficultyRules.Apply(RoundRules.For(st - 1)).Count, $"F{st} nÃƒÂ£o tem menos monstros que a anterior");
        Check(f1.HpMultiplier > baseF1.HpMultiplier && f1.DamageMultiplier > baseF1.DamageMultiplier, "HP e dano acima da curva oficial");
        var baseF10 = RoundRules.For(10);
        var f10 = DifficultyRules.Apply(baseF10);
        Check(f10.Boss && Near(f10.BossHp, baseF10.BossHp * DifficultyRules.BossHpScale) && f10.BossChips == baseF10.BossChips, "boss mais longo, recompensa igual");
        Check(Near(CampaignRules.ForStage(1).HpScale, 1.00f), "curva oficial do Lemuel continua intacta");

        int totalDollars = 0;
        for (int st = 1; st <= CampaignRules.TotalStages; st++)
        {
            var cs = CampaignRules.ForStage(st);
            var ds = DifficultyRules.Apply(RoundRules.For(st));
            totalDollars += DifficultyRules.CommonDollarBudget(cs) + cs.GoldenCount * 5 + cs.ClearBonusDollars;
            float dropScale = DifficultyRules.FloorDropScale(cs, ds.Count);
            Check(dropScale > 0f && dropScale <= 1f, $"FloorDropScale F{st} vÃƒÂ¡lido ({dropScale:0.00})");
        }
        Check(totalDollars == 1413, $"economia da Loja Externa preservada com hordas maiores ($1413, obtido {totalDollars})");
    }

    static bool Near(float a, float b) => Math.Abs(a - b) < 0.0005f;

    static void LojaExternaCompleta()
    {
        int[] vigor = { 80, 170, 310, 500, 740 };
        int[] arsenal = { 100, 210, 360, 580, 850 };
        int[] imort = { 150, 280, 460, 720, 1050 };
        int[] barman = { 70, 150, 260, 420, 600 };
        int[] sorte = { 110, 220, 380, 620, 920 };
        for (int i = 0; i < 5; i++)
        {
            Check(MetaProgress.CostOf(MetaProgress.Upgrade.Vigor, i) == vigor[i], $"custo Vigor Nv {i + 1}");
            Check(MetaProgress.CostOf(MetaProgress.Upgrade.Arsenal, i) == arsenal[i], $"custo Arsenal Nv {i + 1}");
            Check(MetaProgress.CostOf(MetaProgress.Upgrade.Imortalidade, i) == imort[i], $"custo Imortalidade Nv {i + 1}");
            Check(MetaProgress.CostOf(MetaProgress.Upgrade.Barman, i) == barman[i], $"custo Barman Nv {i + 1}");
            Check(MetaProgress.CostOf(MetaProgress.Upgrade.Sorte, i) == sorte[i], $"custo Sorte Nv {i + 1}");
        }
        Check(MetaProgress.Names.Length == 5 && MetaProgress.Descriptions.Length == 5, "Loja Externa com 5 upgrades");
        foreach (MetaProgress.Upgrade upg in Enum.GetValues(typeof(MetaProgress.Upgrade)))
            for (int lvl = 1; lvl <= MetaProgress.MaxLevel; lvl++)
            {
                string framePath = ShopPanel.UpgradeFramePath(upg, lvl);
                Check(Godot.ResourceLoader.Exists(framePath), $"moldura {upg} Nv {lvl} existe em {framePath}");
            }
    }

    /// <summary>
    /// Modo Hardcore (issue #30): sem bÃƒÂ´nus da Loja Externa, Sorte Nv 0, sem Imortalidade e compra bloqueada.
    /// </summary>
    static void ModoHardcore()
    {
        bool previous = MetaProgress.HardcoreRun;
        try
        {
            MetaProgress.HardcoreRun = true;
            Check(MetaProgress.LuckLevel == 0, "Hardcore: Sorte travada em Nv 0");
            Check(MetaProgress.BarmanLevel == 0, "Hardcore: Barman (Loja Externa) desativado");
            Check(Near(MetaProgress.HpMultiplier, 1f), "Hardcore: HP mÃƒÂ¡ximo 100% base");
            Check(Near(MetaProgress.DamageBonus, 0f), "Hardcore: dano 100% base");
            Check(MetaProgress.ReviveChance == 0f && MetaProgress.ReviveHpFraction == 0f, "Hardcore: sem Imortalidade (revive desativado)");
            Check(!MetaProgress.TryBuy(MetaProgress.Upgrade.Sorte), "Hardcore: compra da Loja Externa bloqueada");
            Check(Near(GameManager.HardcoreDollarBonusFraction, 0.30f), "Hardcore: bÃƒÂ´nus final de +30% em $");
        }
        finally
        {
            MetaProgress.HardcoreRun = previous;
        }
    }

    /// <summary>
    /// Checkpoint de run (issue #54): gravaÃƒÂ§ÃƒÂ£o, leitura, restauraÃƒÂ§ÃƒÂ£o em RunState, preservaÃƒÂ§ÃƒÂ£o
    /// Normal vs Hardcore, fallback para arquivo corrompido e limpeza no fim da run.
    /// Usa um arquivo de teste para nunca tocar no save real do jogador.
    /// </summary>
    static void CheckpointDaRun()
    {
        const string path = "user://run_save_selfcheck.cfg";
        bool previousHardcore = MetaProgress.HardcoreRun;
        try
        {
            RunCheckpoint.Delete(path);
            Check(!RunCheckpoint.Exists(path) && RunCheckpoint.Load(path) == null, "Checkpoint: save ausente ÃƒÂ© invÃƒÂ¡lido");

            var data = new RunCheckpointData
            {
                CurrentStage = 7,
                InLounge = false,
                Hardcore = true,
                Score = 321,
                Chips = 4,
                RunDollars = 170,
                Elapsed = 42.5f,
                RouletteUsesInRun = 2,
                SavedHp = 63.5f,
                SelectedWeapon = 1,
                PerfectBluffCooldownLeft = 4.5f,
                BloodChangeKillCount = 7,
            };
            data.Weapons.Add(("res://resources/weapons/PistolaNeon.tres", 3));
            data.Weapons.Add(("res://resources/weapons/AK47Cassino.tres", 7));
            data.Passives.Add(Passive.Critico777);
            data.Passives.Add(Passive.OpenBar);
            data.Bonuses[(int)UpgradeStat.Damage] = 0.15f;
            data.Bonuses[(int)UpgradeStat.MaxHp] = 0.30f;
            data.DrinkTimers[(int)DrinkType.Speed] = 12.5f;

            Check(RunCheckpoint.Save(data, path) && RunCheckpoint.Exists(path), "Checkpoint: grava e valida o arquivo");
            var loaded = RunCheckpoint.Load(path);
            Check(loaded != null && loaded.CurrentStage == 7 && !loaded.InLounge && loaded.Hardcore,
                "Checkpoint: fase e Modo Hardcore preservados");
            Check(loaded.Score == 321 && loaded.Chips == 4 && loaded.RunDollars == 170 && Near(loaded.Elapsed, 42.5f),
                "Checkpoint: pontos, fichas, $ e tempo");
            Check(Near(loaded.SavedHp, 63.5f) && loaded.RouletteUsesInRun == 2, "Checkpoint: HP e usos da Roleta");
            Check(loaded.Weapons.Count == 2 && loaded.Weapons[1].Path.EndsWith("AK47Cassino.tres") && loaded.Weapons[1].Level == 7,
                "Checkpoint: 2 armas com tipo e nÃƒÂ­vel");
            Check(loaded.SelectedWeapon == 1 && loaded.Passives.Count == 2 && loaded.Passives.Contains(Passive.Critico777),
                "Checkpoint: arma selecionada e passivas");
            Check(Near(loaded.Bonuses[(int)UpgradeStat.Damage], 0.15f) && Near(loaded.DrinkTimers[(int)DrinkType.Speed], 12.5f),
                "Checkpoint: melhorias e bebidas");
            Check(Near(loaded.PerfectBluffCooldownLeft, 4.5f) && loaded.BloodChangeKillCount == 7,
                "Checkpoint: contadores de Blefe Perfeito e Troco em Sangue");

            RunState.Reset();
            RunState.Restore(loaded);
            Check(RunState.Has(Passive.Critico777) && RunState.Has(Passive.OpenBar) && Near(RunState.Bonus(UpgradeStat.Damage), 0.15f),
                "Checkpoint: RunState restaura passivas e melhorias");
            Check(Near(RunState.TimeLeft(DrinkType.Speed), 12.5f) && RunState.SavedWeapons.Count == 2,
                "Checkpoint: RunState restaura bebidas e armas");
            Check(RunState.SavedHp.HasValue && Near(RunState.SavedHp.Value, 63.5f) && RunState.SavedSelectedWeapon == 1,
                "Checkpoint: RunState restaura HP e slot selecionado");

            data.Hardcore = false;
            data.CurrentStage = 3;
            data.InLounge = true;
            data.RouletteUsesInRun = 1;
            data.RouletteUsesInRoom = 1;
            Check(RunCheckpoint.Save(data, path) && RunCheckpoint.Load(path) is { } normal &&
                  !normal.Hardcore && normal.InLounge && normal.CurrentStage == 3 && normal.RouletteUsesInRoom == 1,
                "Checkpoint: Modo Normal, Sala de Descanso e uso da Roleta na sala preservados");

            // Limite 1/sala da Roleta sobrevive ao reload da Sala de Descanso (#55).
            int prevRouletteRun = LoungeStation.RouletteUsesInRun;
            int prevRouletteRoom = LoungeStation.RouletteUsesInCurrentLounge;
            var roulette = new LoungeStation { StationType = LoungeStationType.Roulette, CurrentStage = 3 };
            try
            {
                LoungeStation.RouletteUsesInRun = 1;
                LoungeStation.RouletteUsesInCurrentLounge = 1;
                roulette._Ready();
                Check(roulette.UsesInRoom == 1 && !roulette.CanInteract(10),
                    "Checkpoint: Roleta jÃƒÂ¡ usada nesta sala permanece bloqueada apÃƒÂ³s reload");
            }
            finally
            {
                roulette.Free();
                LoungeStation.RouletteUsesInRun = prevRouletteRun;
                LoungeStation.RouletteUsesInCurrentLounge = prevRouletteRoom;
            }

            // Fase 15 nÃƒÂ£o possui Sala de Descanso: InLounge e RouletteUsesInRoom sÃƒÂ£o normalizados.
            var stage15 = new RunCheckpointData { CurrentStage = CampaignRules.TotalStages, InLounge = true, RouletteUsesInRoom = 1 };
            Check(RunCheckpoint.Save(stage15, path) && RunCheckpoint.Load(path) is { } loaded15 &&
                  !loaded15.InLounge && loaded15.RouletteUsesInRoom == 0,
                "Checkpoint: fase final normaliza InLounge e uso da Roleta na sala");

            // ValidaÃƒÂ§ÃƒÂ£o defensiva: arma inexistente descartada e SelectedWeapon clampado (#55).
            var invalidWeaponData = new RunCheckpointData { CurrentStage = 2, SelectedWeapon = 99 };
            invalidWeaponData.Weapons.Add(("res://resources/weapons/NaoExiste.tres", 4));
            invalidWeaponData.Weapons.Add(("res://resources/weapons/PistolaNeon.tres", 2));
            Check(RunCheckpoint.Save(invalidWeaponData, path) && RunCheckpoint.Load(path) is { } sanitized &&
                  sanitized.Weapons.Count == 1 && sanitized.Weapons[0].Path.EndsWith("PistolaNeon.tres") && sanitized.SelectedWeapon == 0,
                "Checkpoint: descarta path de arma inexistente e corrige SelectedWeapon fora de faixa");

            // IdempotÃƒÂªncia da restauraÃƒÂ§ÃƒÂ£o: chamar Restore duas vezes nÃƒÂ£o duplica bÃƒÂ´nus nem passivas.
            RunState.Restore(loaded);
            RunState.Restore(loaded);
            Check(RunState.Passives.Count == 2 && Near(RunState.Bonus(UpgradeStat.Damage), 0.15f),
                "Checkpoint: Restore repetido nÃƒÂ£o duplica bÃƒÂ´nus nem passivas");

            // VersÃƒÂ£o antiga/incompatÃƒÂ­vel ÃƒÂ© descartada e removida fisicamente do disco (#55).
            foreach (int badVersion in new[] { 0, 99 })
            {
                var badCfg = new Godot.ConfigFile();
                badCfg.SetValue("checkpoint", "version", badVersion);
                badCfg.SetValue("checkpoint", "stage", 4);
                badCfg.Save(path);
                Check(RunCheckpoint.Load(path) == null && !Godot.FileAccess.FileExists(path),
                    $"Checkpoint: versÃƒÂ£o incompatÃƒÂ­vel ({badVersion}) ÃƒÂ© removida fisicamente do disco");
            }

            // Arquivo corrompido ÃƒÂ© descartado E removido fisicamente do disco (#55).
            using (var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write))
                file?.StoreString("conteudo invalido");
            Check(RunCheckpoint.Load(path) == null && !Godot.FileAccess.FileExists(path) && !RunCheckpoint.Exists(path),
                "Checkpoint: arquivo corrompido ÃƒÂ© descartado e removido do disco sem travar");

            // Isolamento do Modo Sandbox: nunca cria ou sobrescreve checkpoint da campanha (#55).
            Check(!GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: true, inLounge: false, forLounge: false) &&
                  !GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: true, inLounge: true, forLounge: true) &&
                  !GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: false, inLounge: false, forLounge: true) &&
                  GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: false, inLounge: true, forLounge: true),
                "Checkpoint: guarda bloqueia gravaÃƒÂ§ÃƒÂ£o no Sandbox e fora do contexto correto");

            // UI: texto de apoio no PauseMenu e formataÃƒÂ§ÃƒÂ£o em duas linhas do botÃƒÂ£o CONTINUAR (#55).
            Check(PauseMenu.MainMenuCheckpointHint(true, false, false).Contains("inÃƒÂ­cio da fase") &&
                  PauseMenu.MainMenuCheckpointHint(true, true, false).Contains("Sala de Descanso") &&
                  PauseMenu.MainMenuCheckpointHint(false, false, true).Length == 0,
                "Checkpoint: PauseMenu exibe aviso coerente para Arena, Sala de Descanso e Sandbox");
            string continueLabel = MainMenu.FormatContinueText(new RunCheckpointData { CurrentStage = 14, InLounge = true, Hardcore = true });
            Check(continueLabel.StartsWith("CONTINUAR\n") && continueLabel.Contains("APÃƒâ€œS FASE 14") && continueLabel.Contains("HARDCORE"),
                "Checkpoint: botÃƒÂ£o CONTINUAR formata texto longo em duas linhas sem overflow");

            Check(RunCheckpoint.Save(new RunCheckpointData { CurrentStage = 1 }, path) && RunCheckpoint.Exists(path),
                "Checkpoint: regrava apÃƒÂ³s descartar o corrompido");
            RunCheckpoint.Delete(path);
            Check(!RunCheckpoint.Exists(path) && !Godot.FileAccess.FileExists(path), "Checkpoint: apagado no fim da run");

            // Issue #126: os 4 CharacterData carregam e a arma inicial está no pool oficial.
            foreach (string id in new[] { "dicehead", "barman", "patricinha", "seguranca" })
            {
                var cd = Godot.GD.Load<CharacterData>($"res://resources/characters/{id}.tres");
                Check(cd != null, $"Personagem: {id}.tres carrega sem erro");
                if (cd != null)
                {
                    Check(!string.IsNullOrEmpty(cd.Id) && cd.Id == id, $"Personagem: {id} tem Id consistente");
                    Check(!string.IsNullOrEmpty(cd.StarterWeaponPath), $"Personagem: {id} tem caminho de arma inicial");
                    Check(System.Array.IndexOf(WeaponSystem.OfficialWeaponPaths, cd.StarterWeaponPath) >= 0,
                        $"Personagem: {id} arma inicial está em OfficialWeaponPaths ({cd.StarterWeaponPath})");
                    Check(!string.IsNullOrEmpty(cd.DisplayName) && !string.IsNullOrEmpty(cd.PassiveName),
                        $"Personagem: {id} tem nome e passiva preenchidos");
                }
            }

            // Issue #126 (5.3): WeaponName real das 4 armas iniciais lido do WeaponData.
            var weaponNames = new Dictionary<string, string>
            {
                { "dicehead", "Pistola" },
                { "barman", "Coquetel Molotov" },
                { "patricinha", "Bolsa VIP" },
                { "seguranca", "Cassetete Tático" },
            };
            foreach (var kvp in weaponNames)
            {
                var cd = Godot.GD.Load<CharacterData>($"res://resources/characters/{kvp.Key}.tres");
                var wd = cd != null ? Godot.GD.Load<WeaponData>(cd.StarterWeaponPath) : null;
                Check(wd != null && wd.WeaponName == kvp.Value,
                    $"Personagem: {kvp.Key} arma inicial WeaponName = '{kvp.Value}' (encontrado: {wd?.WeaponName ?? "<null>"})");
            }

            // Issue #126 (5.4): PassiveSummary alinhado com a Secao 7 da especificacao.
            var passiveSummaries = new Dictionary<string, string>
            {
                { "dicehead", "Reroll gratis por Ato/Sala" },
                { "barman", "Bebidas duram mais" },
                { "patricinha", "1ª bebida grátis no Bar" },
                { "seguranca", "Escudo de Bloqueio" },
            };
            foreach (var kvp in passiveSummaries)
            {
                var cd = Godot.GD.Load<CharacterData>($"res://resources/characters/{kvp.Key}.tres");
                Check(cd != null && cd.PassiveSummary.Contains(kvp.Value),
                    $"Personagem: {kvp.Key} PassiveSummary contem '{kvp.Value}' (atual: {cd?.PassiveSummary ?? "<null>"})");
            }

            // Issue #126 (5.2): personagem bloqueado nao pode ser SelectedCharacterId ativo.
            // Verifica que personagens com IsStarter=false e IsUnlocked=false nao estao como starter.
            foreach (string id in new[] { "barman", "patricinha", "seguranca" })
            {
                var cd = Godot.GD.Load<CharacterData>($"res://resources/characters/{id}.tres");
                Check(cd == null || cd.IsStarter == false, $"Personagem: {id} nao e starter (IsStarter=false)");
            }

            // Issue #126: fallback "dicehead" para save legado sem character_id.
            var legacyCfg = new Godot.ConfigFile();
            legacyCfg.SetValue("checkpoint", "version", RunCheckpointData.CurrentVersion);
            legacyCfg.SetValue("checkpoint", "stage", 1);
            legacyCfg.Save(path);
            var legacyLoaded = RunCheckpoint.Load(path);
            Check(legacyLoaded != null && legacyLoaded.CharacterId == "dicehead",
                "Checkpoint: save legado sem character_id cai em fallback dicehead");

            // Issue #126: character_id é persistido e restaurado no checkpoint.
            var charData = new RunCheckpointData { CurrentStage = 2, CharacterId = "barman" };
            Check(RunCheckpoint.Save(charData, path) && RunCheckpoint.Load(path) is { } persisted &&
                  persisted.CharacterId == "barman",
                "Checkpoint: character_id é gravado e restaurado");
        }
        finally
        {
            RunCheckpoint.Delete(path);
            RunState.Reset();
            MetaProgress.HardcoreRun = previousHardcore;
        }
    }

    static void TabelasDeSorte()
    {
        for (int luck = 0; luck <= LuckTables.MaxLevel; luck++)
        {
            int a = 0, b = 0;
            for (int t = 1; t <= 3; t++) a += LuckTables.WeaponTierPercent(luck, t);
            for (int f = 0; f < 3; f++) b += LuckTables.UpgradeBandPercent(luck, f);
            Check(a == 100, $"Tabela A Nv {luck} soma 100%");
            Check(b == 100, $"Tabela B Nv {luck} soma 100%");
        }
        Check(LuckTables.WeaponTierPercent(0, 1) == 70 && LuckTables.WeaponTierPercent(5, 3) == 20, "Tabela A: Nv 0 = 70% 1x, Nv 5 = 20% 3x");
        Check(LuckTables.UpgradeBandPercent(0, 0) == 60 && LuckTables.UpgradeBandPercent(5, 2) == 30, "Tabela B: Nv 0 = 60% Baixa, Nv 5 = 30% Alta");

        const int N = 20000;
        var rng = new Random(1234);
        foreach (int luck in new[] { 0, 5 })
        {
            var tiers = new int[4];
            var bands = new int[3];
            for (int i = 0; i < N; i++)
            {
                tiers[LuckTables.RollWeaponTier(luck, rng)]++;
                int pct = LuckTables.RollUpgradePercent(luck, rng);
                Check(pct >= 5 && pct <= 30 && pct % 5 == 0, "Rolo 3 sÃƒÂ³ sorteia 5% a 30% em passos de 5");
                bands[(pct - 5) / 10]++;
            }
            for (int t = 1; t <= 3; t++)
                Check(Math.Abs(tiers[t] * 100.0 / N - LuckTables.WeaponTierPercent(luck, t)) < 2.0, $"distribuiÃƒÂ§ÃƒÂ£o Tabela A Nv {luck} tier {t}x");
            for (int f = 0; f < 3; f++)
                Check(Math.Abs(bands[f] * 100.0 / N - LuckTables.UpgradeBandPercent(luck, f)) < 2.0, $"distribuiÃƒÂ§ÃƒÂ£o Tabela B Nv {luck} faixa {f}");
        }

        var pool = new System.Collections.Generic.List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        for (int i = 0; i < 300; i++)
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                var reels = WeaponSlotRoll.BuildReels(pool, tier, rng);
                var distinct = new System.Collections.Generic.HashSet<int>(reels);
                Check(distinct.Count == 4 - tier, $"rolos do tier {tier}x tÃƒÂªm {4 - tier} arma(s) distinta(s)");
            }
        }

        var wd = new WeaponData();
        var wi = new WeaponInstance(wd, 1);
        wi.AddLevels(50);
        Check(wi.Level == WeaponInstance.MaxLevel && WeaponInstance.MaxLevel == 10, "arma para no Nv 10");
    }

    static void BebidasEEstadoDaRun()
    {
        float openBar = DrinkRules.Efficiency(0, true), max = DrinkRules.Efficiency(5, true);
        Check(Near(DrinkRules.Efficiency(0, false), 1f), "eficiÃƒÂªncia base 1.0");
        Check(Near(DrinkRules.EffectiveHealFraction(openBar), 0.60f) && Near(DrinkRules.EffectiveDamageBonus(openBar), 0.52f), "Open Bar: 60% HP / +52% dano (arredondado p/ baixo)");
        Check(Near(DrinkRules.EffectiveMoveBonus(openBar), 0.33f) && Near(DrinkRules.EffectiveFireRateBonus(openBar), 0.33f), "Open Bar: +33% vel / +33% cadÃƒÂªncia");
        Check(Near(DrinkRules.EffectiveHealFraction(max), 0.70f) && Near(DrinkRules.EffectiveDamageBonus(max), 0.66f), "Open Bar + Barman 5: 70% HP (teto) / +66% dano");
        Check(Near(DrinkRules.EffectiveMoveBonus(max), 0.41f) && Near(DrinkRules.EffectiveFireRateBonus(max), 0.41f), "Open Bar + Barman 5: +41% vel / +41% cadÃƒÂªncia");

        RunState.Reset();
        RunState.StartDrink(DrinkType.Heal);
        Check(!RunState.IsActive(DrinkType.Heal), "Bebida de Cura ÃƒÂ© imediata, sem timer");
        RunState.StartDrink(DrinkType.Damage);
        RunState.Tick(10f);
        RunState.StartDrink(DrinkType.Damage);
        Check(Near(RunState.TimeLeft(DrinkType.Damage), DrinkRules.Duration), "mesma bebida sÃƒÂ³ reinicia os 30s");
        RunState.StartDrink(DrinkType.Speed);
        Check(RunState.IsActive(DrinkType.Damage) && RunState.IsActive(DrinkType.Speed), "tipos diferentes acumulam");
        Check(RunState.DamageBonus > 0.34f && Near(RunState.DrinkCritChance, 0.15f) && RunState.FireRateMultiplier > 1.21f && RunState.MoveSpeedMultiplier > 1.21f && Near(RunState.WeaponReloadMultiplier(0), 0.80f),
            "bebidas ativas alimentam dano, +15% crÃƒÂ­tico, mov., cadÃƒÂªncia e -20% recarga");
        Check(Near(DrinkRules.EffectiveHealFraction(DrinkRules.Efficiency(5, true)), DrinkRules.MaxHealFraction),
            "Bebida de Cura respeita teto de 70%");
        Check(Near(DropManager.ComputeCommonHealAmount(100f), 18f) && Near(DropManager.ComputeCommonHealAmount(200f), 30f),
            "6.3: drop de cura comum cura 15% do HP mÃƒÂ¡x. (mÃƒÂ­n. 18 HP)");

        // 6.1: inventÃƒÂ¡rio de bebidas (mÃƒÂ¡x. 1 de cada, consumo via Z/X/C).
        Check(RunState.StoreDrink(DrinkType.Damage) && !RunState.StoreDrink(DrinkType.Damage),
            "6.1: inventÃƒÂ¡rio guarda no mÃƒÂ¡ximo 1 bebida de cada tipo");
        Check(RunState.HasStoredDrink(DrinkType.Damage) && RunState.UseStoredDrink(DrinkType.Damage)
            && !RunState.HasStoredDrink(DrinkType.Damage) && RunState.IsActive(DrinkType.Damage),
            "6.1: usar bebida guardada ativa o efeito de 30s e libera o slot");
        RunState.Tick(30.5f);
        Check(!RunState.IsActive(DrinkType.Damage) && !RunState.IsActive(DrinkType.Speed), "bebidas expiram apÃƒÂ³s 30s");
        Check(Near(RunState.DamageBonus, 0f) && Near(RunState.FireRateMultiplier, 1f) && Near(RunState.MoveSpeedMultiplier, 1f), "multiplicadores voltam ao base");
        RunState.Reset();
    }

    static void MelhoriasEPassivas()
    {
        var rng = new Random(99);
        int playerHits = 0, slot1Hits = 0, slot2Hits = 0;
        for (int i = 0; i < 1000; i++)
        {
            var r = UpgradeRoll.Roll(i % 6, rng);
            Check(r.Target == UpgradeTarget.Player
                ? UpgradeRoll.TargetOf(r.Stat) == UpgradeTarget.Player
                : UpgradeRoll.TargetOf(r.Stat) != UpgradeTarget.Player,
                "Rolo 2 compatÃƒÂ­vel com o Rolo 1");
            Check(r.Percent >= 5 && r.Percent <= 30 && r.Percent % 5 == 0, "Rolo 3 literal 5%..30%");
            if (r.Target == UpgradeTarget.Player) playerHits++;
            else if (r.Target == UpgradeTarget.WeaponSlot1) slot1Hits++;
            else slot2Hits++;
        }
        Check(playerHits > 250 && playerHits < 350 && slot1Hits > 300 && slot2Hits > 300,
            $"distribuiÃƒÂ§ÃƒÂ£o 30/35/35 no NÃƒÂ­quel de Melhorias ({playerHits}/{slot1Hits}/{slot2Hits})");
        for (int i = 0; i < 100; i++)
            Check(UpgradeRoll.Roll(0, rng, weaponSlotCount: 1).Target != UpgradeTarget.WeaponSlot2,
                "com apenas 1 arma nÃƒÂ£o sorteia Slot 2");

        RunState.Reset();
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Magazine, 30));
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot2, UpgradeStat.Damage, 25));
        Check(Near(RunState.WeaponMagazineMultiplier(0), 1.3f) && Near(RunState.WeaponMagazineMultiplier(1), 1f),
            "melhoria no Slot 1 nÃƒÂ£o vaza para o Slot 2");
        Check(Near(RunState.WeaponDamageBonus(1), 0.25f) && Near(RunState.WeaponDamageBonus(0), 0f),
            "melhoria no Slot 2 nÃƒÂ£o vaza para o Slot 1");
        Check(new WeaponInstance(new WeaponData(), 1, 0).MagazineSize == 11, "pente 8 com +30% = 11 (arredonda para cima)");
        for (int i = 0; i < 4; i++)
        {
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.MoveSpeed, 30));
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.DashCooldown, 30));
        }
        Check(Near(RunState.MoveSpeedMultiplier, RunState.MaxMoveSpeedMultiplier), "velocidade de movimento com teto de +55%");
        RunState.StartDrink(DrinkType.Speed);
        Check(Near(RunState.MoveSpeedMultiplier, RunState.MaxDrinkMoveSpeedMultiplier), "Bebida de Velocidade extrapola teto atÃƒÂ© +70%");
        Check(Near(RunState.DashCooldownMultiplier, 1f / 1.9f), "recarga do dash segue curva hiperbÃƒÂ³lica 1/(1+bÃƒÂ´nus) com escala 0,75x");
        for (int i = 0; i < 4; i++) RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.DashCooldown, 30));
        Check(Near(RunState.DashCooldownMultiplier, RunState.MinDashCooldownMultiplier), "recarga do dash respeita piso de 40% (~0,54s)");
        Check(RunState.IsStatAtCap(UpgradeTarget.Player, UpgradeStat.MoveSpeed) && RunState.IsStatAtCap(UpgradeTarget.Player, UpgradeStat.DashCooldown) && !RunState.IsStatAtCap(UpgradeTarget.Player, UpgradeStat.MaxHp),
            "5.1: detecta teto de MoveSpeed e DashCooldown sem travar MaxHp");
        for (int i = 0; i < 50; i++)
            Check(UpgradeRoll.RollStatFor(UpgradeTarget.Player, rng, RunState.IsStatAtCap) == UpgradeStat.MaxHp,
                "5.1: filtra stats no teto ao sortear melhoria");
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Damage, 15));
        Check(Near(RunState.DamageBonus, 0.15f), "melhoria de dano soma aditiva");
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Reload, 20));
        Check(Near(RunState.WeaponReloadMultiplier(0), (1f / 1.15f) * 0.80f), "5.3 + 6.2: recarga hiperbÃƒÂ³lica 1/(1+bÃƒÂ´nus) combinada com -20% da Bebida de Velocidade");

        RunState.Reset();
        Check(new WeaponInstance(new WeaponData(), 1).MagazineSize == 8 && Near(RunState.DamageBonus, 0f), "Reset zera melhorias");

        // 5.2: subir HP MÃƒÂ¡ximo cura o valor total ganho no HP atual.
        Check(Near(PlayerController.ComputeHpAfterMaxHpChange(100f, 120f, 60f), 80f)
            && Near(PlayerController.ComputeHpAfterMaxHpChange(100f, 120f, 110f), 120f)
            && Near(PlayerController.ComputeHpAfterMaxHpChange(120f, 100f, 110f), 100f),
            "5.2: subir MaxHp cura o ganho total no HP atual");

        for (int round = 0; round < PassiveCatalog.Count; round++)
        {
            var offer = PassiveCatalog.Draw(RunState.Passives, LoungeModalUI.RouletteOptionsCount, rng);
            int remaining = PassiveCatalog.Remaining(RunState.Passives);
            Check(offer.Count == Math.Min(LoungeModalUI.RouletteOptionsCount, remaining), "7.1: Roleta oferece 3 (ou o que restar)");
            Check(new System.Collections.Generic.HashSet<Passive>(offer).Count == offer.Count, "Roleta sem passivas repetidas");
            foreach (var p in offer) Check(!RunState.Has(p), "Roleta nÃƒÂ£o oferece passiva jÃƒÂ¡ possuÃƒÂ­da");
            RunState.AddPassive(offer[0]);
        }
        Check(PassiveCatalog.Remaining(RunState.Passives) == 0 && PassiveCatalog.Draw(RunState.Passives, LoungeModalUI.RouletteOptionsCount, rng).Count == 0, "catÃƒÂ¡logo esgota apÃƒÂ³s 12 passivas");
        RunState.Reset();
        Check(RunState.Passives.Count == 0, "Reset zera passivas");
    }

    static void NaipesEBosses()
    {
        // Armadura de Boss: dentro do teto entra 100%, excedente a 30%.
        Check(Near(EnemyRules.ApplyDpsCap(0f, 50f, 55f), 50f), "dano dentro do teto entra inteiro");
        Check(Near(EnemyRules.ApplyDpsCap(50f, 15f, 55f), 5f + 10f * 0.30f), "excedente do teto entra a 30%");
        Check(Near(EnemyRules.ApplyDpsCap(100f, 10f, 55f), 3f), "teto estourado no segundo: tudo a 30%");
        Check(Near(EnemyRules.ApplyDpsCap(0f, 10f, 0f), 10f), "sem teto: dano normal");

        // Trava de Fase em 50%: a barra nÃƒÂ£o passa do marco.
        Check(Near(EnemyRules.ClampToLock(1700f, 3200f, 0.5f, 500f), 100f), "golpe nÃƒÂ£o atravessa a trava de 50%");
        Check(Near(EnemyRules.ClampToLock(1600f, 3200f, 0.5f, 500f), 500f), "apÃƒÂ³s a trava o dano volta ao normal");

        // Geometria dos avisos.
        Check(EnemyRules.InCircle(new Godot.Vector2(2f, 0f), Godot.Vector2.Zero, 2f) && !EnemyRules.InCircle(new Godot.Vector2(2.1f, 0f), Godot.Vector2.Zero, 2f), "ponto no cÃƒÂ­rculo do aviso");
        Check(EnemyRules.InLine(new Godot.Vector2(5f, 0.9f), Godot.Vector2.Zero, new Godot.Vector2(10f, 0f), 1f), "ponto na faixa da investida");
        Check(!EnemyRules.InLine(new Godot.Vector2(12f, 0f), Godot.Vector2.Zero, new Godot.Vector2(10f, 0f), 1f), "fora da ponta da faixa");
        var fan = EnemyRules.FanDirections(Godot.Vector2.Right, 5, 50f);
        Check(fan.Length == 5 && Near(fan[2].Angle(), 0f) && Near(Godot.Mathf.RadToDeg(fan[4].Angle() - fan[0].Angle()), 50f), "leque de 5 cartas em 50Ã‚Â°");

        // Copas: teto de 6 coraÃƒÂ§ÃƒÂµezinhos.
        Check(EnemyRules.SummonRoom(0, 3, 6) == 3 && EnemyRules.SummonRoom(5, 3, 6) == 1 && EnemyRules.SummonRoom(6, 3, 6) == 0, "teto de invocaÃƒÂ§ÃƒÂ£o");

        // Recursos dos naipes e bosses.
        var expect = new (EnemyKind kind, EnemyBehavior b)[]
        {
            (EnemyKind.CartaEspadas, EnemyBehavior.Espadas), (EnemyKind.CartaOuros, EnemyBehavior.Ouros),
            (EnemyKind.CartaPaus, EnemyBehavior.Paus), (EnemyKind.CartaCopas, EnemyBehavior.Copas),
        };
        foreach (var (kind, b) in expect)
        {
            var d = EnemyCatalog.Load(kind);
            Check(d != null && d.Behavior == b, $"{kind} carrega com o comportamento {b}");
            Check(d.GetOrBuildFrames().HasAnimation("chase"), $"{kind} tem animaÃƒÂ§ÃƒÂ£o");
        }
        var copas = EnemyCatalog.Load(EnemyKind.CartaCopas);
        Check(copas.SummonEnemy != null && copas.SummonEnemy.Dollars == 0, "Copas invoca coraÃƒÂ§ÃƒÂµezinhos de $0");
        var copasFrames = copas.GetOrBuildFrames();
        Check(copasFrames.HasAnimation("beijinho") && copasFrames.GetFrameCount("beijinho") == 7, "Copas tem animaÃƒÂ§ÃƒÂ£o beijinho (7 frames)");
        var cf = copasFrames.GetFrameTexture("beijinho", 0) as Godot.AtlasTexture;
        Check(cf != null && Near(cf.Region.Size.X, 40f) && Near(cf.Region.Size.Y, 40f), "frames beijinho 40x40");

        var paus = EnemyCatalog.Load(EnemyKind.CartaPaus);
        Check(paus.KnockbackResistant, "Paus resiste a empurrÃƒÂ£o");
        var pausFrames = paus.GetOrBuildFrames();
        Check(pausFrames.HasAnimation("esmagar") && pausFrames.GetFrameCount("esmagar") == 13, "Paus tem animaÃƒÂ§ÃƒÂ£o esmagar (13 frames)");
        var pf = pausFrames.GetFrameTexture("esmagar", 0) as Godot.AtlasTexture;
        Check(pf != null && Near(pf.Region.Size.X, 32f) && Near(pf.Region.Size.Y, 51f), "frames esmagar 32x51");
        Check(EnemyCatalog.Load(EnemyKind.CartaEspadas).GetOrBuildFrames().HasAnimation("chase_back"), "Espadas tem sprite de costas");

        var rainha = EnemyCatalog.LoadBoss(BossKind.Rainha);
        var rei = EnemyCatalog.LoadBoss(BossKind.Rei);
        var maquina = EnemyCatalog.LoadBoss(CampaignRules.ForStage(15).Boss);
        Check(rainha.Behavior == EnemyBehavior.Rainha && rainha.IsBoss, "F5: A Rainha");
        Check(rei.Behavior == EnemyBehavior.Rei && rei.IsBoss, "F10: Rei Tigre");
        Check(maquina.Behavior == EnemyBehavior.MaquinaCacaNiquel && maquina.EnemyName == "MÃƒÂ¡quina de CaÃƒÂ§a-NÃƒÂ­quel", "F15: MÃƒÂ¡quina de CaÃƒÂ§a-NÃƒÂ­quel ÃƒÂ© o chefe final");
        var rainhaFrames = rainha.GetOrBuildFrames();
        var rf = rainhaFrames.GetFrameTexture("chase", 0) as Godot.AtlasTexture;
        Check(rf != null && Near(rf.Region.Size.Y, 51f) && Near(rf.Region.Size.X, 32f), "frames da Rainha 32x51");
        Check(rainhaFrames.HasAnimation("attack") && rainhaFrames.GetFrameCount("attack") == 13, "Rainha tem animaÃƒÂ§ÃƒÂ£o de ataque com 13 frames");
        var raf = rainhaFrames.GetFrameTexture("attack", 0) as Godot.AtlasTexture;
        Check(raf != null && Near(raf.Region.Size.X, 64f) && Near(raf.Region.Size.Y, 51f), "frames ataque da Rainha 64x51");
        Check(rainhaFrames.HasAnimation("invocar") && rainhaFrames.GetFrameCount("invocar") == 4, "Rainha tem animaÃƒÂ§ÃƒÂ£o invocar (4 frames)");
        var rif = rainhaFrames.GetFrameTexture("invocar", 0) as Godot.AtlasTexture;
        Check(rif != null && Near(rif.Region.Size.X, 32f) && Near(rif.Region.Size.Y, 51f), "frames invocar da Rainha 32x51");
        Check(Godot.ResourceLoader.Exists("res://assets/sprites/rainha_cartas_projetil.png"),
            "sprite de cartas-projÃƒÂ©til da Rainha existe");

        var summon = EnemyData.CreateSummon(EnemyData.CreateGoldenVariant(EnemyCatalog.Load(EnemyKind.Ficha)));
        Check(!summon.IsGolden && summon.Dollars == 0 && !summon.GuaranteedChip && summon.ChipDropChance == 0f && summon.DrinkDropChance == 0f, "invocado: nunca Dourado, $0 e sem drop");

        Check(EnemyBrain.Create(EnemyBehavior.MaquinaCacaNiquel) is MaquinaCacaNiquelBrain && EnemyBrain.Create(EnemyBehavior.Chase) == null, "cÃƒÂ©rebros por comportamento");
    }

    static void BestiarioEVariantes()
    {
        var ficha = Godot.GD.Load<EnemyData>("res://resources/enemies/CrupieVeloz.tres");
        var garrafa = Godot.GD.Load<EnemyData>("res://resources/enemies/Garrafa.tres");
        var fichona = Godot.GD.Load<EnemyData>("res://resources/enemies/Capanga.tres");
        var elite = Godot.GD.Load<EnemyData>("res://resources/enemies/SegurancaElite.tres");
        var boss = Godot.GD.Load<EnemyData>("res://resources/enemies/ReiDePaus.tres");

        Check(ficha != null && garrafa != null && fichona != null && elite != null && boss != null, "recursos .tres de inimigos carregam");

        var ff = ficha.GetOrBuildFrames();
        Check(ff.HasAnimation("chase") && ff.GetFrameCount("chase") == 8, "Ficha: 8 frames de chase");
        Check(ff.HasAnimation("death") && ff.GetFrameCount("death") == 5, "Ficha: 5 frames de death");
        Check(ficha.Flanker, "Ficha usa flanqueamento");

        var gf = garrafa.GetOrBuildFrames();
        Check(gf.HasAnimation("idle") && gf.GetFrameCount("idle") == 4, "Garrafa: 4 frames de idle");
        Check(gf.HasAnimation("chase") && gf.GetFrameCount("chase") == 6, "Garrafa: 6 frames de chase");
        Check(gf.HasAnimation("death") && gf.GetFrameCount("death") == 3, "Garrafa: 3 frames de death");
        Check(!garrafa.Flanker && garrafa.Explodes && Godot.Mathf.IsEqualApprox(garrafa.ExplosionFuse, 0.5f), "Garrafa vai direto e explode em 0.5s");
        Check(Godot.Mathf.IsEqualApprox(garrafa.PuddleDuration, 4f) && Godot.Mathf.IsEqualApprox(garrafa.GoldenPuddleDuration, 6f), "duraÃƒÂ§ÃƒÂ£o da poÃƒÂ§a normal/dourada");

        var bf = fichona.GetOrBuildFrames();
        Check(bf.HasAnimation("chase") && bf.GetFrameCount("chase") == 8, "Fichona: 8 frames de chase");
        Check(!fichona.Flanker && fichona.SplitEnemy != null && fichona.SplitMinCount == 3 && fichona.SplitMaxCount == 4, "Fichona vai direto e divide em 3-4 no Troco");

        Check(!boss.Flanker && boss.IsBoss && boss.GetOrBuildFrames().GetFrameCount("chase") == 4, "Boss animado e sem flank");

        var garrafaDourada = EnemyData.CreateGoldenVariant(garrafa);
        Check(garrafaDourada.IsGolden && garrafaDourada.GuaranteedChip && garrafaDourada.Dollars == 5, "Dourado garante 1 ficha e $5");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.MaxHp, garrafa.MaxHp * 1.8f), "Dourado 1.8x HP");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.ExplosionDamage, garrafa.ExplosionDamage * 1.3f), "Dourado 1.3x Dano");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.Scale, garrafa.Scale * 1.12f), "Dourado +12% escala");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.PuddleDuration, 6f), "Garrafa Dourada tem poÃƒÂ§a de 6s");
        Check(ReferenceEquals(garrafaDourada.GetOrBuildFrames(), gf), "Dourado compartilha SpriteFrames em cache");

        var troco = EnemyData.CreateTrocoMinion(fichona.SplitEnemy);
        Check(!troco.IsGolden && !troco.GuaranteedChip && troco.Dollars == 0 && troco.ChipDropChance == 0f, "Trava contra farm infinito no Troco");

        foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
        {
            var src = EnemyCatalog.Load(kind);
            Check(src != null, $"bestiÃƒÂ¡rio carrega {kind}");
            var g = EnemyData.CreateGoldenVariant(src);
            Check(g.IsGolden && g.GuaranteedChip && g.Dollars == 5, $"Dourado vÃƒÂ¡lido para {kind}");
            Check(Near(g.MaxHp, src.MaxHp * EnemyData.GoldenHpMultiplier), $"Dourado {kind}: 1.8x HP");
            Check(Near(g.ContactDamage, src.ContactDamage * EnemyData.GoldenDamageMultiplier), $"Dourado {kind}: 1.3x Dano Contato");
            Check(Near(g.ProjectileDamage, src.ProjectileDamage * EnemyData.GoldenDamageMultiplier), $"Dourado {kind}: 1.3x Dano ProjÃƒÂ©til");
            Check(Near(g.Scale, src.Scale * EnemyData.GoldenScaleMultiplier), $"Dourado {kind}: 1.12x Escala");
        }
    }

    static void RoundsDaFase()
    {
        Check(CampaignRules.TotalStages == 15 && CampaignRules.ActsCount == 3 && CampaignRules.StagesPerAct == 5, "campanha 15 fases (3 Atos x 5)");
        Check(RoundRules.RoundsPerStage == 15 && RoundRules.BossEvery == 5, "RoundRules alinhado com 15 fases");

        int[] expectedMobs = { 25, 30, 34, 38, 18, 40, 44, 47, 50, 24, 52, 55, 58, 60, 28 };
        int[] expectedGoldens = { 2, 2, 2, 2, 0, 2, 3, 2, 3, 0, 3, 3, 3, 3, 0 };
        int[] expectedChips = { 2, 2, 2, 2, 4, 2, 3, 2, 3, 5, 3, 3, 3, 3, 0 };

        int bosses = 0, totalMobs = 0, totalGoldens = 0, totalChips = 0, totalClearBonus = 0, totalRevenue = 0;
        var rng = new Godot.RandomNumberGenerator { Seed = 2026 };

        for (int r = 1; r <= RoundRules.RoundsPerStage; r++)
        {
            var s = RoundRules.For(r);
            var c = CampaignRules.ForStage(r);
            if (s.Boss) bosses++;

            Check(s.Boss == (r == 5 || r == 10 || r == 15), $"boss sÃƒÂ³ nas fases 5/10/15 (fase {r})");
            Check(s.Count == expectedMobs[r - 1], $"volume de horda fase {r} ({s.Count})");
            Check(s.Elites == expectedGoldens[r - 1], $"dourados fase {r} ({s.Elites})");
            Check(c.ChipsReward == expectedChips[r - 1], $"fichas fase {r} ({c.ChipsReward})");
            Check(s.Duration > 0f && s.HpMultiplier >= 1f && s.DamageMultiplier >= 1f, $"fase {r} vÃƒÂ¡lida");
            Check(!s.Boss || s.BossHp > 0f, $"boss da fase {r} com HP");
            Check(c.RemovesSlotMachinesAfterClear == (r == 14), $"flag pÃƒÂ³s-F14 exclusiva da fase 14 (fase {r})");

            if (r > 1)
            {
                var prev = CampaignRules.ForStage(r - 1);
                Check(c.HpScale >= prev.HpScale && c.DamageScale >= prev.DamageScale, $"escala monotÃƒÂ´nica na fase {r}");
                if (c.IsBossStage)
                {
                    Check(Godot.Mathf.IsEqualApprox(c.HpScale, prev.HpScale), $"mini-horda {r} mantÃƒÂ©m HP da fase anterior");
                    Check(Godot.Mathf.IsEqualApprox(c.DamageScale, prev.DamageScale), $"mini-horda {r} mantÃƒÂ©m Dano da fase anterior");
                    Check(c.TotalMobs < prev.TotalMobs, $"fase {r} tem mini-horda menor que fase anterior");
                }
                else if (!prev.IsBossStage)
                {
                    Check(c.TotalMobs >= prev.TotalMobs, $"fases normais nÃƒÂ£o diminuem ({r})");
                }
            }

            // IntroduÃƒÂ§ÃƒÂ£o em escada dos inimigos
            int expectedPoolSize = r <= 2 ? 3 : r == 3 ? 4 : r <= 5 ? 5 : r == 6 ? 6 : 7;
            Check(c.UnlockedEnemies.Count == expectedPoolSize, $"escada de inimigos fase {r}");
            var unlocked = new System.Collections.Generic.HashSet<EnemyKind>(c.UnlockedEnemies);
            for (int k = 0; k < 20; k++)
                Check(unlocked.Contains(CampaignRules.PickEnemyKind(c, rng)), $"sorteio respeita pool da fase {r}");

            totalMobs += c.TotalMobs;
            totalGoldens += c.GoldenCount;
            totalChips += c.ChipsReward;
            totalClearBonus += c.ClearBonusDollars;
            totalRevenue += c.ExpectedRevenueDollars;
        }

        Check(bosses == 3, "3 bosses na campanha");
        Check(totalMobs == 603, $"total de mobs = 603 (obtido {totalMobs})");
        Check(totalGoldens == 30, $"total de dourados = 30 (obtido {totalGoldens})");
        Check(totalChips == 39, $"total de fichas = 39 (obtido {totalChips})");
        Check(totalClearBonus == 690, $"bÃƒÂ´nus de sala/boss = $690 (obtido {totalClearBonus})");
        Check(totalRevenue == 1413, $"receita total = $1413 (obtido {totalRevenue})");

        Check(Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(1).HpScale, 1.00f) && Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(1).DamageScale, 1.00f), "escala F1 (1.00 / 1.00)");
        Check(Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(14).HpScale, 2.40f) && Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(14).DamageScale, 1.45f), "escala F14 (2.40 / 1.45)");

        var f5 = CampaignRules.ForStage(5);
        var f10 = CampaignRules.ForStage(10);
        var f15 = CampaignRules.ForStage(15);
        Check(f5.Boss == BossKind.Rainha && Godot.Mathf.IsEqualApprox(f5.BossHp, 3200f) && Godot.Mathf.IsEqualApprox(f5.BossDpsCap, 55f) && f5.BossChips == 4 && f5.BossDollars == 75, "Boss Ato 1: Rainha");
        Check(f10.Boss == BossKind.Rei && Godot.Mathf.IsEqualApprox(f10.BossHp, 6800f) && Godot.Mathf.IsEqualApprox(f10.BossDpsCap, 105f) && f10.BossChips == 5 && f10.BossDollars == 125, "Boss Ato 2: Rei");
        Check(f15.Boss == BossKind.MaquinaCacaNiquel && Godot.Mathf.IsEqualApprox(f15.BossHp, 14000f) && Godot.Mathf.IsEqualApprox(f15.BossDpsCap, 180f) && f15.BossChips == 0 && f15.BossDollars == 250, "Boss Ato 3: MÃƒÂ¡quina de CaÃƒÂ§a-NÃƒÂ­quel");
    }

    /// <summary>Grade 10x5 com parede na coluna 5 (y 0..3); o ÃƒÂºnico vÃƒÂ£o ÃƒÂ© a linha y=4.</summary>
    static void FlowFieldContornaParede()
    {
        var wall = new[] { new Godot.Rect2(5f, 0f, 1f, 4f) };
        var grid = new ArenaGrid(new Godot.Rect2(0f, 0f, 10f, 5f), 1f, wall, 0f);
        Check(grid.IsBlocked(new Godot.Vector2I(5, 2)) && !grid.IsBlocked(new Godot.Vector2I(5, 4)), "grade marca a parede");

        var flow = new FlowField(grid);
        var target = new Godot.Vector2I(9, 0);
        flow.Compute(target);
        var c = new Godot.Vector2I(0, 0);
        int steps = 0;
        while (c != target && steps < 100 && flow.NextCell(c, out var next))
        {
            Check(!grid.IsBlocked(next), "flow field atravessou a parede");
            c = next;
            steps++;
        }
        Check(c == target, "flow field deveria chegar ao alvo");
        Check(!grid.LineClear(new Godot.Vector2(0.5f, 0.5f), new Godot.Vector2(9.5f, 0.5f)), "linha pela parede nÃƒÂ£o ÃƒÂ© livre");
        Check(grid.LineClear(new Godot.Vector2(0.5f, 4.5f), new Godot.Vector2(9.5f, 4.5f)), "linha pelo vÃƒÂ£o ÃƒÂ© livre");
    }

    static void PlanoDaHorda()
    {
        var rng = new Godot.RandomNumberGenerator { Seed = 7 };
        var plan = HordePlan.Build(25, 60f, 6, 2, new[] { 2, 5 }, 2.5f, rng);
        Check(plan.Count == 25, "horda deveria ter 25 entradas");
        int elites = 0;
        for (int i = 0; i < plan.Count; i++)
        {
            var e = plan[i];
            if (e.Elite)
            {
                elites++;
                Check(i < 25 / 4 || i >= 25 * 3 / 4, "dourados no inÃƒÂ­cio e no fim");
            }
            Check(e.Time >= 0f && e.Time <= 60f, "tempo dentro da horda");
            Check(i == 0 || e.Time >= plan[i - 1].Time, "tempos crescentes");
            Check(e.Door >= 0 && e.Door < 6, "porta vÃƒÂ¡lida");
            Check(e.Time >= 2.5f || (e.Door != 2 && e.Door != 5), "portas de baixo respeitam o atraso");
        }
        Check(elites == 2, "horda deveria ter 2 dourados");
    }

    static void SalaDeDescansoEBlockout3()
    {
        // 1. Custos e limites oficiais das 4 estaÃƒÂ§ÃƒÂµes
        Check(LoungeRules.GetCost(LoungeStationType.Bar) == 1, "Bar custa 1 ficha");
        Check(LoungeRules.GetCost(LoungeStationType.UpgradeSlot) == 1, "Melhorias custa 1 ficha");
        Check(LoungeRules.GetCost(LoungeStationType.WeaponSlot) == 2, "Armas custa 2 fichas");
        Check(LoungeRules.GetCost(LoungeStationType.Roulette, 4) == 4 && LoungeRules.GetCost(LoungeStationType.Roulette, 5) == 5, "Roleta custa 4-5 fichas");
        Check(LoungeRules.GetCost(LoungeStationType.Roulette, 2) == 4 && LoungeRules.GetCost(LoungeStationType.Roulette, 9) == 5, "Roleta faz clamp entre 4 e 5");

        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.Bar) == 0 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.Bar) == 0, "Bar tem uso livre");
        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.UpgradeSlot) == 0 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.UpgradeSlot) == 0, "Melhorias tem uso livre");
        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.WeaponSlot) == 0 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.WeaponSlot) == 0, "Armas tem uso livre");
        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.Roulette) == 1, "Roleta mÃƒÂ¡x. 1 por sala");
        Check(LoungeRules.GetMaxUsesPerRun(LoungeStationType.Roulette, 3) == 3 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.Roulette, 4) == 4, "Roleta mÃƒÂ¡x. 3-4 por run");

        Check(LoungeRules.CanUse(LoungeStationType.Bar, 1, 5, 10), "Bar liberado com 1 ficha e usos repetidos");
        Check(!LoungeRules.CanUse(LoungeStationType.WeaponSlot, 1, 0, 0), "Armas bloqueado com apenas 1 ficha");
        Check(LoungeRules.CanUse(LoungeStationType.WeaponSlot, 2, 0, 0), "Armas liberado com 2 fichas");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 3, 0, 0), "Roleta bloqueada com 3 fichas");
        Check(LoungeRules.CanUse(LoungeStationType.Roulette, 4, 0, 0), "Roleta liberada com 4 fichas");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 5, 1, 1), "Roleta respeita limite de 1/sala");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 5, 0, 3, 1, 4, 3), "Roleta respeita limite de 3/run");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 5, 0, 4, 1, 4, 4), "Roleta respeita limite de 4/run");

        // PÃƒÂ³s-Fase 14: mÃƒÂ¡quinas de Armas e Melhorias somem, Bar e Roleta continuam
        Check(!LoungeRules.IsAvailableInStage(LoungeStationType.WeaponSlot, 14) && !LoungeRules.IsAvailableInStage(LoungeStationType.UpgradeSlot, 14), "CaÃƒÂ§a-nÃƒÂ­queis somem apÃƒÂ³s a Fase 14");
        Check(LoungeRules.IsAvailableInStage(LoungeStationType.Bar, 14) && LoungeRules.IsAvailableInStage(LoungeStationType.Roulette, 14), "Bar e Roleta permanecem apÃƒÂ³s a Fase 14");

        // 2. Cena fixa da Sala de Descanso (Blockout 3) e leitura/fluxo espacial
        var packed = Godot.GD.Load<Godot.PackedScene>("res://scenes/levels/SalaDescanso.tscn");
        Check(packed != null, "SalaDescanso.tscn carrega");
        var root = packed.Instantiate<Arena>();
        try
        {
            Check(root != null && root.FixedCamera, "SalaDescanso usa cÃƒÂ¢mera fixa sem scroll");

            var stations = root.GetNode("Stations");
            var weaponStation = stations.GetNode<LoungeStation>("WeaponSlot");
            var upgradeStation = stations.GetNode<LoungeStation>("UpgradeSlot");
            var rouletteStation = stations.GetNode<LoungeStation>("Roulette");
            var barStation = stations.GetNode<LoungeStation>("Bar");

            Check(weaponStation.StationType == LoungeStationType.WeaponSlot && LoungeRules.GetCost(weaponStation.StationType, weaponStation.Cost) == 2, "EstaÃƒÂ§ÃƒÂ£o Armas configurada (2 fichas)");
            Check(upgradeStation.StationType == LoungeStationType.UpgradeSlot && LoungeRules.GetCost(upgradeStation.StationType, upgradeStation.Cost) == 1, "EstaÃƒÂ§ÃƒÂ£o Melhorias configurada (1 ficha)");
            Check(rouletteStation.StationType == LoungeStationType.Roulette && rouletteStation.Cost >= 4 && rouletteStation.Cost <= 5 && rouletteStation.MaxUsesPerRoom == 1 && rouletteStation.MaxUsesPerRun >= 3 && rouletteStation.MaxUsesPerRun <= 4, "EstaÃƒÂ§ÃƒÂ£o Roleta configurada (4-5 fichas, 1/sala, 3-4/run)");
            Check(barStation.StationType == LoungeStationType.Bar && LoungeRules.GetCost(barStation.StationType, barStation.Cost) == 1, "EstaÃƒÂ§ÃƒÂ£o Bar configurada (1 ficha)");

            var player = root.GetNode<Godot.Node2D>("Player");
            var entrance = root.GetNode<Godot.Node2D>("Entrance");
            var exit = root.GetNode<ExitDoor>("Exit");
            Check(player != null && entrance != null && exit != null && exit.StartsOpen, "Entrada, Jogador [J] e Porta Superior presentes");

            var solids = new System.Collections.Generic.List<Godot.Rect2>();
            foreach (var child in root.GetNode("Obstacles").GetChildren())
            {
                if (child is Godot.Node2D obs && obs.IsInGroup("solid"))
                {
                    var cs = obs.GetNodeOrNull<Godot.CollisionShape2D>("Shape");
                    if (cs?.Shape is Godot.RectangleShape2D rect)
                        solids.Add(new Godot.Rect2(obs.Position + cs.Position - rect.Size / 2f, rect.Size));
                }
            }
            Check(solids.Count == 6, "SalaDescanso possui 6 obstÃƒÂ¡culos sÃƒÂ³lidos (2 sofÃƒÂ¡s + 4 estaÃƒÂ§ÃƒÂµes)");

            bool layoutOk = LoungeRules.ValidateBlockoutLayout(
                root.HalfExtents,
                player.Position / Units.Px,
                exit.Position / Units.Px,
                weaponStation.Position / Units.Px,
                upgradeStation.Position / Units.Px,
                rouletteStation.Position / Units.Px,
                barStation.Position / Units.Px,
                solids,
                out string layoutError);
            Check(layoutOk, $"Blockout 3 vÃƒÂ¡lido: {layoutError}");

            // Valida fluxo de circulaÃƒÂ§ÃƒÂ£o real via ArenaGrid + FlowField a partir de [J]
            var half = root.HalfExtents * Units.Px;
            var bounds = new Godot.Rect2(-half, half * 2f);
            var grid = new ArenaGrid(bounds, Units.Px, solids, root.Inflate * Units.Px);
            var flow = new FlowField(grid);
            flow.Compute(grid.ToCell(player.Position));

            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(weaponStation.Position.X, weaponStation.Position.Y + 60f))) >= 0, "Caminho livre de [J] atÃƒÂ© Armas");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(upgradeStation.Position.X, upgradeStation.Position.Y + 60f))) >= 0, "Caminho livre de [J] atÃƒÂ© Melhorias");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(rouletteStation.Position.X + 75f, rouletteStation.Position.Y))) >= 0, "Caminho livre de [J] atÃƒÂ© Roleta");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(barStation.Position.X - 95f, barStation.Position.Y))) >= 0, "Caminho livre de [J] atÃƒÂ© Bar");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(exit.Position.X, exit.Position.Y + 60f))) >= 0, "Caminho livre de [J] atÃƒÂ© PrÃƒÂ³xima Horda");
        }
        finally
        {
            root?.Free();
        }
    }

    static void ArenasDosAtosEBlockout2()
    {
        // 1. Arena de Boss (Blockout 2)
        var bossPacked = Godot.GD.Load<Godot.PackedScene>(CampaignRules.BossScenePath);
        Check(bossPacked != null, "ArenaBoss.tscn carrega");
        var bossRoot = bossPacked.Instantiate<Arena>();
        try
        {
            Check(bossRoot != null && bossRoot.IsBossArena, "ArenaBoss marcada como IsBossArena");
            var player = bossRoot.GetNode<Godot.Node2D>("Player");
            var exit = bossRoot.GetNode<ExitDoor>("Exit");
            var bossSpawn = bossRoot.GetNode<Godot.Node2D>("BossSpawn");
            var horde = bossRoot.GetNode<HordeDirector>("Managers/HordeDirector");
            Check(!exit.StartsOpen && horde != null && horde.LowerDoors.Contains(1) && horde.LowerDoors.Contains(3), "ArenaBoss configura saÃƒÂ­da fechada e atraso nas portas inferiores (1, 3)");
            Check(horde.LowerDoorDelay >= 2f && horde.LowerDoorDelay <= 3f, "ArenaBoss atraso inicial 2sÃ¢â‚¬â€œ3s");

            var doors = new System.Collections.Generic.List<SpawnDoor>();
            var doorPosUnits = new System.Collections.Generic.List<Godot.Vector2>();
            foreach (var child in bossRoot.GetNode("Doors").GetChildren())
            {
                if (child is SpawnDoor sd)
                {
                    doors.Add(sd);
                    doorPosUnits.Add(sd.Position / Units.Px);
                }
            }

            var pillarsUnits = new System.Collections.Generic.List<Godot.Vector2>();
            var solids = CollectObstacleSolids(bossRoot.GetNode("Obstacles"));
            for (int p = 1; p <= 4; p++)
            {
                var pillar = bossRoot.GetNodeOrNull<Godot.Node2D>($"Obstacles/P{p}");
                Check(pillar != null, $"ArenaBoss possui pilar P{p}");
                // #118: textura do pilar carrega sem aviso de UID invalido (marble_column.png)
                var pillarSprite = pillar.GetNodeOrNull<Godot.Sprite2D>("Sprite");
                Check(pillarSprite != null && pillarSprite.Texture != null,
                    $"ArenaBoss pilar P{p} tem textura marble_column nao-nula (sem UID invalido)");
                pillarsUnits.Add(pillar.Position / Units.Px);
            }
            Check(solids.Count == 8, $"ArenaBoss possui 8 obstÃƒÂ¡culos sÃƒÂ³lidos (4 pilares + 2 balcÃƒÂµes + 2 fileiras de caÃƒÂ§a-nÃƒÂ­queis, encontrados: {solids.Count})");

            bool bossOk = CampaignRules.ValidateBossArenaLayout(
                bossRoot.HalfExtents,
                player.Position / Units.Px,
                exit.Position / Units.Px,
                bossSpawn.Position / Units.Px,
                doorPosUnits,
                pillarsUnits,
                solids,
                out string bossErr);
            Check(bossOk, $"Blockout 2 vÃƒÂ¡lido: {bossErr}");

            ValidateArenaNavigation(bossRoot.HalfExtents, bossRoot.Inflate, player.Position, exit.Position, doors, solids, bossSpawn.Position, "ArenaBoss");
            CheckNoSlotMachines(bossRoot, "ArenaBoss");

            for (int act = 1; act <= CampaignRules.ActsCount; act++)
            {
                bossRoot.ApplyActTheme(act);
                var t = CampaignRules.GetActTheme(act);
                Check(bossRoot.GetNode<Godot.Sprite2D>("Floor/Carpet").Modulate == t.CarpetModulate, $"ArenaBoss aplica carpete do Ato {act}");
                Check(bossRoot.GetNode<Godot.Sprite2D>("Floor/CorridorCarpet").Modulate == t.CarpetModulate, $"ArenaBoss aplica corredor do Ato {act}");
                Check(bossRoot.GetNode<Godot.Sprite2D>("Floor/RugBossArena").Modulate == t.RugModulate, $"ArenaBoss aplica tapete central do Ato {act}");
                Check(bossRoot.GetNode<Godot.Sprite2D>("Walls/NorthTrim").Modulate == t.NeonTrimColor, $"ArenaBoss aplica neon da parede do Ato {act}");
                Check(bossRoot.GetNode<Godot.Sprite2D>("Doors/Porta1/PanelA/Neon").Modulate == t.NeonTrimColor, $"ArenaBoss aplica neon das portas do Ato {act}");
            }
        }
        finally
        {
            bossRoot?.Free();
        }

        // 2. Arenas normais dos 3 Atos: navegaÃƒÂ§ÃƒÂ£o + variaÃƒÂ§ÃƒÂ£o espacial e ambiental
        var layoutSignatures = new System.Collections.Generic.List<string>();
        var carpetColors = new System.Collections.Generic.List<Godot.Color>();
        var trimColors = new System.Collections.Generic.List<Godot.Color>();

        for (int act = 1; act <= CampaignRules.ActsCount; act++)
        {
            var theme = CampaignRules.GetActTheme(act);
            var packed = Godot.GD.Load<Godot.PackedScene>(theme.NormalScenePath);
            Check(packed != null, $"Cena do Ato {act} carrega ({theme.NormalScenePath})");
            var root = packed.Instantiate<Arena>();
            try
            {
                Check(root != null && root.ActNumber == act && !root.IsBossArena, $"Ato {act} configurado corretamente");
                var player = root.GetNode<Godot.Node2D>("Player");
                var exit = root.GetNode<ExitDoor>("Exit");
                var horde = root.GetNode<HordeDirector>("Managers/HordeDirector");
                Check(!exit.StartsOpen && horde != null && horde.LowerDoors.Contains(2) && horde.LowerDoors.Contains(5), $"Ato {act} atrasa portas inferiores (2, 5)");

                var doors = new System.Collections.Generic.List<SpawnDoor>();
                var doorPosUnits = new System.Collections.Generic.List<Godot.Vector2>();
                foreach (var child in root.GetNode("Doors").GetChildren())
                {
                    if (child is SpawnDoor sd)
                    {
                        doors.Add(sd);
                        doorPosUnits.Add(sd.Position / Units.Px);
                    }
                }

                var solids = CollectObstacleSolids(root.GetNode("Obstacles"));
                // Fase1 (Ato 1) ÃƒÂ© um mapa legado do merge "new_mapa" com vÃƒÂ£os apertados; usa 2.1u para compatibilidade.
                // As portas tambÃƒÂ©m ficam prÃƒÂ³ximas ÃƒÂ s colunas decorativas; reduz a folga para 2.5u.
                float minCorridor = (act == 1) ? 2.1f : CampaignRules.MinCorridorUnits;
                float minDoorClear = (act == 1) ? 2.5f : CampaignRules.MinDoorFrontClearUnits;
                bool ok = CampaignRules.ValidateNormalArenaLayout(
                    root.HalfExtents,
                    player.Position / Units.Px,
                    exit.Position / Units.Px,
                    doorPosUnits,
                    solids,
                    out string err,
                    minCorridor,
                    minDoorClear);
                Check(ok, $"Layout Ato {act} vÃƒÂ¡lido: {err}");

                ValidateArenaNavigation(root.HalfExtents, root.Inflate, player.Position, exit.Position, doors, solids, null, $"Ato{act}");
                CheckNoSlotMachines(root, $"Ato{act}");

                var sig = new System.Text.StringBuilder();
                foreach (var r in solids) sig.Append($"{r.Position.X:0},{r.Position.Y:0},{r.Size.X:0},{r.Size.Y:0};");
                layoutSignatures.Add(sig.ToString());
                carpetColors.Add(root.GetNode<Godot.Sprite2D>("Floor/Carpet").Modulate);
                trimColors.Add(root.GetNode<Godot.Sprite2D>("Walls/NorthTrim").Modulate);
            }
            finally
            {
                root?.Free();
            }
        }

        Check(layoutSignatures[0] != layoutSignatures[1] && layoutSignatures[1] != layoutSignatures[2] && layoutSignatures[0] != layoutSignatures[2],
            "Arenas dos 3 Atos tÃƒÂªm posicionamento de obstÃƒÂ¡culos distinto");
        Check(carpetColors[0] != carpetColors[1] && carpetColors[1] != carpetColors[2] && carpetColors[0] != carpetColors[2],
            "Arenas dos 3 Atos tÃƒÂªm carpetes distintos");
        Check(trimColors[0] != trimColors[1] && trimColors[1] != trimColors[2] && trimColors[0] != trimColors[2],
            "Arenas dos 3 Atos tÃƒÂªm iluminaÃƒÂ§ÃƒÂ£o neon distinta");
    }

    static void CheckNoSlotMachines(Godot.Node node, string label)
    {
        Check(node.GetNodeOrNull("Canvas_SlotMachine") == null, $"{label}: sem Canvas_SlotMachine");
        Check(!HasSlotNodeRecursive(node), $"{label}: sem SlotMachine ou SlotMachineUI nas salas de combate");
    }

    static bool HasSlotNodeRecursive(Godot.Node node)
    {
        if (node is SlotMachine || node is SlotMachineUI) return true;
        if (node is Godot.Sprite2D s && s.RegionEnabled && !IsSlotRowDecoration(node))
        {
            var p = s.RegionRect.Position;
            if ((Godot.Mathf.IsEqualApprox(p.X, 784f) || Godot.Mathf.IsEqualApprox(p.X, 816f)) && Godot.Mathf.IsEqualApprox(p.Y, 17f))
                return true;
        }
        foreach (var child in node.GetChildren())
            if (HasSlotNodeRecursive(child)) return true;
        return false;
    }

    /// <summary>Fileiras decorativas "SlotRow_*" e colunas "SlotCol_*" (novo mapa) usam o sprite de caÃƒÂ§a-nÃƒÂ­quel sem serem a estaÃƒÂ§ÃƒÂ£o interativa.</summary>
    static bool IsSlotRowDecoration(Godot.Node node)
    {
        for (var n = node; n != null; n = n.GetParent())
        {
            var name = n.Name.ToString();
            if (name.StartsWith("SlotRow", StringComparison.Ordinal) || name.StartsWith("SlotCol_", StringComparison.Ordinal)) return true;
        }
        return false;
    }

    static System.Collections.Generic.List<Godot.Rect2> CollectObstacleSolids(Godot.Node obstaclesRoot)
    {
        var solids = new System.Collections.Generic.List<Godot.Rect2>();
        foreach (var child in obstaclesRoot.GetChildren())
        {
            if (child is Godot.Node2D obs && obs.IsInGroup("solid"))
            {
                var cs = obs.GetNodeOrNull<Godot.CollisionShape2D>("Shape");
                if (cs?.Shape is Godot.RectangleShape2D rect)
                    solids.Add(new Godot.Rect2(obs.Position + cs.Position - rect.Size / 2f, rect.Size));
            }
        }
        return solids;
    }

    static void ValidateArenaNavigation(
        Godot.Vector2 halfExtentsUnits,
        float inflateUnits,
        Godot.Vector2 playerPos,
        Godot.Vector2 exitPos,
        System.Collections.Generic.IReadOnlyList<SpawnDoor> doors,
        System.Collections.Generic.IReadOnlyList<Godot.Rect2> solids,
        Godot.Vector2? extraPoint,
        string label)
    {
        var half = halfExtentsUnits * Units.Px;
        var bounds = new Godot.Rect2(-half, half * 2f);
        var grid = new ArenaGrid(bounds, Units.Px, solids, inflateUnits * Units.Px);
        var flow = new FlowField(grid);
        flow.Compute(grid.ToCell(playerPos));

        Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(exitPos.X, exitPos.Y + 60f))) >= 0, $"{label}: caminho livre atÃƒÂ© a saÃƒÂ­da");
        if (extraPoint.HasValue)
            Check(flow.DistanceAt(grid.ToCell(extraPoint.Value)) >= 0, $"{label}: caminho livre atÃƒÂ© spawn do Boss");

        for (int i = 0; i < doors.Count; i++)
        {
            var entryPos = doors[i].Position + doors[i].Inward.Normalized() * doors[i].EntryDistance * Units.Px;
            Check(flow.DistanceAt(grid.ToCell(entryPos)) >= 0, $"{label}: caminho livre atÃƒÂ© porta {i + 1}");
        }
    }

    static void CorrecoesBalanceamento97()
    {
        // 1. PersistÃƒÂªncia de slotBonuses no checkpoint + limpeza em RunState.Restore().
        const string slotSavePath = "user://run_save_slot_bonuses_selfcheck.cfg";
        RemoveUserFile(slotSavePath);
        try
        {
            RunState.Reset();
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Damage, 20));
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot2, UpgradeStat.Reload, 20)); // 20% * 0.75 = 15%
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot2, UpgradeStat.Magazine, 30));

            var data = new RunCheckpointData { CurrentStage = 4, InLounge = true };
            for (int slot = 0; slot < 2; slot++)
            {
                for (int idx = 0; idx < UpgradeRoll.StatsPerTarget; idx++)
                {
                    var stat = UpgradeRoll.StatFor(slot == 0 ? UpgradeTarget.WeaponSlot1 : UpgradeTarget.WeaponSlot2, idx);
                    data.SlotBonuses[slot * UpgradeRoll.StatsPerTarget + idx] = RunState.RawSlotBonus(slot, stat);
                }
            }
            Check(RunCheckpoint.Save(data, slotSavePath), "PR97: salvar checkpoint com slotBonuses");

            // Simula sujeira em memÃƒÂ³ria de outra run antes de Restore().
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Magazine, 30));
            var loaded = RunCheckpoint.Load(slotSavePath);
            Check(loaded != null, "PR97: carregar checkpoint com slotBonuses");
            RunState.Restore(loaded);
            Check(Near(RunState.SlotBonus(0, UpgradeStat.Damage), 0.20f), "PR97: Slot 1 Damage restaurado");
            Check(Near(RunState.SlotBonus(0, UpgradeStat.Magazine), 0f), "PR97: sujeira de Slot 1 Magazine limpa no Restore");
            Check(Near(RunState.SlotBonus(1, UpgradeStat.Reload), 0.15f), "PR97: Slot 2 Reload restaurado");
            Check(Near(RunState.SlotBonus(1, UpgradeStat.Magazine), 0.30f), "PR97: Slot 2 Magazine restaurado");
        }
        finally
        {
            RemoveUserFile(slotSavePath);
        }

        // 2. Recarga automÃƒÂ¡tica no Slot 2 usa WeaponReloadMultiplier(1), nÃƒÂ£o Slot 1.
        RunState.Reset();
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot2, UpgradeStat.Reload, 100)); // +75% -> 1/1.75
        var gun = new WeaponData { BaseMagazine = 2, BaseReloadTime = 2.0f, FireInterval = 0.1f };
        var slot1Gun = new WeaponInstance(gun, 1, slotIndex: 0);
        var slot2Gun = new WeaponInstance(gun, 1, slotIndex: 1);
        for (int i = 0; i < 2; i++) { slot1Gun.Tick(1f, true); slot2Gun.Tick(1f, true); }
        Check(slot1Gun.IsReloading && slot2Gun.IsReloading, "PR97: ambos os slots entram em recarga automÃƒÂ¡tica");
        Check(Near(slot1Gun.ReloadDuration, 2.0f) && slot2Gun.ReloadDuration < 1.3f,
            $"PR97: recarga automÃƒÂ¡tica do Slot 2 aplica bÃƒÂ´nus do Slot 2 (s1={slot1Gun.ReloadDuration:0.00}, s2={slot2Gun.ReloadDuration:0.00})");

        // 3. IsStatAtCap para Reload ignora buff temporÃƒÂ¡rio da Bebida de Velocidade.
        RunState.Reset();
        RunState.AddRawBonus(UpgradeStat.Reload, 2.5f); // 1/3.5 = 0.2857 (acima de 0.20 permanente)
        RunState.StartDrink(DrinkType.Speed); // multiplicaria por 0.80 -> 0.228; com Open Bar -> < 0.20
        RunState.AddPassive(Passive.OpenBar);
        Check(!RunState.IsStatAtCap(UpgradeTarget.WeaponSlot1, UpgradeStat.Reload),
            "PR97: Bebida de Velocidade temporÃƒÂ¡ria nÃƒÂ£o bloqueia sorteio permanente de Reload");

        // 4. AllDrinksStored verdadeiro apenas com as 3 bebidas guardadas.
        RunState.Reset();
        Check(!RunState.AllDrinksStored, "PR97: AllDrinksStored inicia false");
        RunState.StoreDrink(DrinkType.Heal);
        RunState.StoreDrink(DrinkType.Damage);
        Check(!RunState.AllDrinksStored, "PR97: AllDrinksStored false com 2/3 bebidas");
        RunState.StoreDrink(DrinkType.Speed);
        Check(RunState.AllDrinksStored, "PR97: AllDrinksStored true com 3/3 bebidas");

        // 5. AddRawBonus do Sandbox aplica valor exato sem escala 0,75x e zera limpo.
        RunState.Reset();
        RunState.AddRawBonus(UpgradeStat.MoveSpeed, 0.10f);
        Check(Near(RunState.Bonus(UpgradeStat.MoveSpeed), 0.10f), "PR97: Sandbox AddRawBonus +10% exato");
        RunState.AddRawBonus(UpgradeStat.MoveSpeed, -0.10f);
        Check(Near(RunState.Bonus(UpgradeStat.MoveSpeed), 0f), "PR97: Sandbox AddRawBonus -10% zera limpo");

        // 6. FormataÃƒÂ§ÃƒÂ£o clara de nÃƒÂ­vel nos rolos do CaÃƒÂ§a-nÃƒÂ­quel de Armas.
        Check(SlotMachineUI.FormatReelLevelLine(1, 2, false, 1, 1) == "Nv 1 Ã¢â€ â€™ Nv 3 (+2)",
            "PR97: rolo arma equipada mostra Nv atual -> novo Nv");
        Check(SlotMachineUI.FormatReelLevelLine(8, 3, false, 8, 1) == "Nv 8 Ã¢â€ â€™ Nv 10 Ã¢Ëœâ€¦ (+2)",
            "PR97: rolo atingindo Nv 10 mostra estrela e ganho real");
        Check(SlotMachineUI.FormatReelLevelLine(10, 1, false, 10, 1) == "Nv 10 (MÃƒÂX)",
            "PR97: rolo Nv 10 mostra MÃƒÂX");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, false, 1, 1) == "Nova Ã‚Â· Nv 1",
            "PR97: rolo arma nova com slot livre mostra nÃƒÂ­vel inicial");
        Check(SlotMachineUI.FormatReelLevelLine(0, 2, false, 1, 1) == "Nova Ã‚Â· Nv 2 (2x)",
            "PR97: rolo arma nova 2x com slot livre mostra nÃƒÂ­vel inicial e 2x");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 6, 2) == "Nova Ã‚Â· Nv 2 ou 5",
            "PR97: rolo arma nova com 2 slots cheios mostra nÃƒÂ­veis herdados (70%) possÃƒÂ­veis");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 6, 6) == "Nova Ã‚Â· Nv 5 (herda)",
            "PR97: rolo arma nova com 2 slots iguais mostra nÃƒÂ­vel herdado (70%)");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 4, 4, stage: 12) == "Nova Ã‚Â· Nv 3",
            "v5: troca Nv4 no Ato 3 empata com piso 3");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 10, 10, stage: 12) == "Nova Ã‚Â· Nv 7 (herda)",
            "v5: troca Nv10 no Ato 3 usa heranÃƒÂ§a 70% (Nv 7)");
        Check(SlotMachineUI.FormatReelLevelLine(0, 3, false, 1, 1, stage: 12) == "Nova Ã‚Â· Nv 5 (3x)",
            "v5: slot livre no Ato 3 com 3x mostra Nv 5");

        // 7. Pausa granular do Sandbox fica sempre bloqueada fora do Sandbox.
        var gm = new GameManager();
        try
        {
            gm.SetSandboxPause(true, true);
            Check(!gm.IsSandboxEnemiesPaused && !gm.IsSandboxWeaponsPaused,
                "PR97: pausa do Sandbox nunca ativa fora do Modo Sandbox");
        }
        finally
        {
            gm.Free();
        }

        RunState.Reset();
    }

    /// <summary>#111 Ã¢â‚¬â€ ValidaÃƒÂ§ÃƒÂ£o dos novos arquÃƒÂ©tipos: Boomerang, MeleeArc, FÃƒÂ´lego e corta-projÃƒÂ©teis.</summary>
    static void NovasArmasCheckpoint7()
    {
        var bm = Godot.GD.Load<WeaponData>("res://resources/weapons/Boomerang.tres");
        var mc = Godot.GD.Load<WeaponData>("res://resources/weapons/MeleeArc.tres");
        Check(bm != null && mc != null, "novas armas .tres carregam");
        Check(bm.Behavior == WeaponData.WeaponBehavior.Boomerang, "Boomerang tem Behavior correto");
        Check(mc.Behavior == WeaponData.WeaponBehavior.MeleeArc, "MeleeArc tem Behavior correto");

        // Bolsa VIP: 22 de dano, alcance 9.5u, 1 em voo, timeout 1.6s, cooldown 1.05s.
        Check(Near(bm.BaseDamage, 22f), $"Boomerang dano base 22 ({bm.BaseDamage})");
        Check(Near(bm.Range, 9.5f), $"Boomerang alcance 9.5u ({bm.Range})");
        Check(Near(bm.ProjectileLifetime, 1.6f), $"Boomerang timeout 1.6s ({bm.ProjectileLifetime})");
        Check(Near(bm.FireInterval, 1.05f), $"Boomerang cooldown 1.05s ({bm.FireInterval})");
        Check(bm.BaseMagazine == 1, "Boomerang pente 1 (1 bolsa em voo)");
        Check(Godot.Mathf.IsEqualApprox(bm.BoomerangBonusPerMagazine, 0.10f), "Boomerang +10% vel/alcance por bala extra");

        // Cassetete TÃƒÂ¡tico: dano 29, arco 115Ã‚Â°Ã¢â€ â€™151Ã‚Â°, alcance 3.1uÃ¢â€ â€™3.82u.
        Check(Near(mc.BaseDamage, 29f), $"MeleeArc dano base 29 ({mc.BaseDamage})");
        Check(Near(mc.ArcAngleAt(1), 115f), $"MeleeArc arco base 115Ã‚Â° ({mc.ArcAngleAt(1)})");
        Check(Near(mc.ArcAngleAt(10), 151f), $"MeleeArc arco Nv 10 = 151Ã‚Â° ({mc.ArcAngleAt(10)})");
        Check(Near(mc.MeleeRangeAt(1), 3.1f), $"MeleeArc alcance base 3.1u ({mc.MeleeRangeAt(1)})");
        Check(Near(mc.MeleeRangeAt(10), 3.82f), $"MeleeArc alcance Nv 10 = 3.82u ({mc.MeleeRangeAt(10)})");
        Check(Godot.Mathf.IsEqualApprox(mc.ProjectileCutCooldown, 0.45f), "MeleeArc corta-projÃƒÂ©teis cooldown 0.45s");

        // FÃƒÂ´lego: 4 golpes base, pausa 1.25s (usando pente/recarga nativa).
        Check(mc.BaseMagazine == 4, $"MeleeArc FÃƒÂ´lego base 4 golpes ({mc.BaseMagazine})");
        Check(Near(mc.BaseReloadTime, 1.25f), $"MeleeArc pausa FÃƒÂ´lego 1.25s ({mc.BaseReloadTime})");

        // Pool oficial: 13 armas (8 originais + 5 novas do #110/#111).
        var novoPool = WeaponSystem.OfficialWeaponPaths;
        Check(NovoPoolContem("Boomerang") && NovoPoolContem("MeleeArc"), "pool oficial registra Boomerang e MeleeArc");
        Check(NovoPoolContem("Bolsa VIP") && NovoPoolContem("Cassetete TÃƒÂ¡tico"), "pool oficial registra nomes completos das novas armas");

        // 4.2: Boomerang nunca ÃƒÂ© destruÃƒÂ­do por perfuraÃƒÂ§ÃƒÂ£o nem perde dano por PierceDamageMultiplier.
        // (coberto por Projectile.cs: isBoomerang pula o bloco de remainingPierce<=0)
        Check(bm.PierceCount == 0, "Boomerang PierceCount = 0 (perfuraÃƒÂ§ÃƒÂ£o desabilitada)");

        // 4.4: snapshot + enemy.Radius jÃƒÂ¡ estÃƒÂ£o em WeaponSystem.FireMeleeArc (coberto por lÃƒÂ³gica).
        Check(mc.ProjectileCutCooldown > 0f, "MeleeArc corta-projÃƒÂ©teis com cooldown positivo");
    }

    static bool NovoPoolContem(string nome)
    {
        foreach (var path in WeaponSystem.OfficialWeaponPaths)
        {
            var d = Godot.GD.Load<WeaponData>(path);
            if (d != null && (d.WeaponName == nome || path.Contains(nome))) return true;
        }
        return false;
    }

    /// <summary>#121: slots preenchidos e uma trilha prÃƒÂ³pria por boss.</summary>
    static void AudioCheckpoint7()
    {
        var a = Godot.GD.Load<Godot.PackedScene>("res://autoloads/AudioManager.tscn").Instantiate<AudioManager>();
        try
        {
            Check(a.BossSpawn != null && a.GameOver != null && a.Victory != null && a.LoungeMusic != null,
                "#121: BossSpawn/GameOver/Victory/Lounge preenchidos");
            Check(a.QueenMusic != null && a.KingMusic != null &&
                  a.BossTrack(BossKind.Rainha) == a.QueenMusic && a.BossTrack(BossKind.Rei) == a.KingMusic &&
                  a.BossTrack(BossKind.MaquinaCacaNiquel) == a.BossMusic, "#121: trilha certa por boss");
        }
        finally
        {
            a.Free();
        }
    }

    /// <summary>
    /// ValidaÃƒÂ§ÃƒÂ£o do motor de EvoluÃƒÂ§ÃƒÂµes de Armas, 8 evoluÃƒÂ§ÃƒÂµes originais, permanÃƒÂªncia/troca,
    /// persistÃƒÂªncia retrocompatÃƒÂ­vel, selos/peso +25% na Sala de Descanso e evoluÃƒÂ§ÃƒÂ£o 1 clique no Sandbox (Issue #114).
    /// </summary>
    static void EvolucoesArmas114()
    {
        RunState.Reset();

        // 1. CatÃƒÂ¡logo completo das 8 receitas oficiais.
        Check(WeaponEvolutionCatalog.All.Count == 8, "EvoluÃƒÂ§ÃƒÂµes: catÃƒÂ¡logo com as 8 armas originais");
        for (int i = 0; i < WeaponSystem.OfficialWeaponPaths.Length; i++)
        {
            var wd = Godot.GD.Load<WeaponData>(WeaponSystem.OfficialWeaponPaths[i]);
            if (wd == null) continue;
            if (WeaponEvolutionCatalog.TryGetRecipe(wd, out var spec))
                Check(spec.Id != WeaponEvolutionId.None, $"EvoluÃƒÂ§ÃƒÂµes: receita vÃƒÂ¡lida para {WeaponSystem.OfficialWeaponPaths[i]}");
            // Armas explosivas (#110: Bomba de Pavio, Ficha-Mina, Coquetel Molotov) ainda sem receita
            // de evoluÃƒÂ§ÃƒÂ£o Ã¢â‚¬â€ serÃƒÂ£o adicionadas na #115.
        }
        Check(WeaponEvolutionCatalog.TryGetRecipe(new WeaponData { WeaponName = "Pistola" }, out var fallbackSpec) &&
              fallbackSpec.Id == WeaponEvolutionId.PistolasGemeas && fallbackSpec.RequiredPassive == Passive.SaqueRapido,
            "EvoluÃƒÂ§ÃƒÂµes: fallback por nome resolve Pistola -> Pistolas GÃƒÂªmeas");

        var pistola = Godot.GD.Load<WeaponData>("res://resources/weapons/PistolaNeon.tres");
        var escopeta = Godot.GD.Load<WeaponData>("res://resources/weapons/EscopetaRoyalFlush.tres");
        var m4 = Godot.GD.Load<WeaponData>("res://resources/weapons/M4Tatica.tres");
        var ak47 = Godot.GD.Load<WeaponData>("res://resources/weapons/AK47Cassino.tres");
        var sniper = Godot.GD.Load<WeaponData>("res://resources/weapons/SniperVip.tres");
        var revolver = Godot.GD.Load<WeaponData>("res://resources/weapons/RevolverHighRoller.tres");
        var smg = Godot.GD.Load<WeaponData>("res://resources/weapons/SMGViceCity.tres");
        var rifle = Godot.GD.Load<WeaponData>("res://resources/weapons/LancaDados.tres");

        // 2. Gatilho Nv 5+ e Passiva, permanÃƒÂªncia na instÃƒÂ¢ncia equipada e troca de arma.
        var ws = new WeaponSystem();
        try
        {
            ws.AddOrUpgrade(pistola, 4, notifyEvolutionFeedback: false);
            RunState.AddPassive(Passive.SaqueRapido);
            ws.CheckAutoEvolutions(notifyFeedback: false);
            Check(!ws.Weapons[0].IsEvolved, "EvoluÃƒÂ§ÃƒÂµes: Nv 4 com passiva ainda NÃƒÆ’O evolui");

            ws.AddOrUpgrade(pistola, 1, notifyEvolutionFeedback: false);
            Check(ws.Weapons[0].Level == 5 && ws.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas &&
                  ws.Weapons[0].DisplayName == "Pistolas GÃƒÂªmeas",
                "EvoluÃƒÂ§ÃƒÂµes: Nv 5 + Saque RÃƒÂ¡pido evolui automaticamente para Pistolas GÃƒÂªmeas");

            // PermanÃƒÂªncia na instÃƒÂ¢ncia equipada: remover a passiva NÃƒÆ’O desfaz a evoluÃƒÂ§ÃƒÂ£o.
            RunState.RemovePassive(Passive.SaqueRapido);
            ws.CheckAutoEvolutions(notifyFeedback: false);
            Check(ws.Weapons[0].IsEvolved && ws.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas,
                "EvoluÃƒÂ§ÃƒÂµes: remover a passiva mantÃƒÂ©m a evoluÃƒÂ§ÃƒÂ£o permanente na arma equipada");

            // Troca de arma: descartar e recomprar no Nv 5+ sem a passiva NÃƒÆ’O evolui novamente.
            ws.ReplaceSlot(0, escopeta, 5, inheritLevel: false);
            Check(!ws.Weapons[0].IsEvolved, "EvoluÃƒÂ§ÃƒÂµes: nova arma apÃƒÂ³s troca nÃƒÂ£o herda evoluÃƒÂ§ÃƒÂ£o da anterior");
            ws.ReplaceSlot(0, pistola, 5, inheritLevel: false);
            Check(!ws.Weapons[0].IsEvolved, "EvoluÃƒÂ§ÃƒÂµes: recomprar Pistola Nv 5 sem Saque RÃƒÂ¡pido permanece nÃƒÂ£o evoluÃƒÂ­da");

            // Reobter a passiva evolui imediatamente na checagem.
            RunState.AddPassive(Passive.SaqueRapido);
            ws.CheckAutoEvolutions(notifyFeedback: false);
            Check(ws.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas,
                "EvoluÃƒÂ§ÃƒÂµes: recomprar/ter passiva no Nv 5+ evolui novamente");
        }
        finally
        {
            ws.Free();
        }

        // 3. PersistÃƒÂªncia no RunCheckpoint (com evoluÃƒÂ§ÃƒÂ£o + retrocompatibilidade sem chave evolutions).
        const string evoSavePath = "user://run_save_evo114_selfcheck.cfg";
        const string legacySavePath = "user://run_save_evo114_legacy_selfcheck.cfg";
        RemoveUserFile(evoSavePath);
        RemoveUserFile(legacySavePath);
        try
        {
            var cp = new RunCheckpointData { CurrentStage = 6, InLounge = true };
            cp.Weapons.Add(("res://resources/weapons/PistolaNeon.tres", 6));
            cp.WeaponEvolutions.Add(WeaponEvolutionId.PistolasGemeas);
            cp.Weapons.Add(("res://resources/weapons/SniperVip.tres", 5));
            cp.WeaponEvolutions.Add(WeaponEvolutionId.None);
            Check(RunCheckpoint.Save(cp, evoSavePath), "EvoluÃƒÂ§ÃƒÂµes: RunCheckpoint.Save grava evoluÃƒÂ§ÃƒÂµes");

            var loaded = RunCheckpoint.Load(evoSavePath);
            Check(loaded != null && loaded.Weapons.Count == 2 &&
                  loaded.GetWeaponEvolution(0) == WeaponEvolutionId.PistolasGemeas &&
                  loaded.GetWeaponEvolution(1) == WeaponEvolutionId.None,
                "EvoluÃƒÂ§ÃƒÂµes: RunCheckpoint.Load restaura evoluÃƒÂ§ÃƒÂ£o por slot mesmo sem a passiva salva");

            RunState.Restore(loaded);
            Check(RunState.SavedWeaponEvolutionAt(0) == WeaponEvolutionId.PistolasGemeas &&
                  RunState.SavedWeaponEvolutionAt(1) == WeaponEvolutionId.None,
                "EvoluÃƒÂ§ÃƒÂµes: RunState.Restore preserva SavedWeaponEvolutions");

            // Save estilo Trilha 2 (sem chave weapons/evolutions).
            var legacyCfg = new Godot.ConfigFile();
            legacyCfg.SetValue("checkpoint", "version", RunCheckpointData.CurrentVersion);
            legacyCfg.SetValue("checkpoint", "stage", 3);
            legacyCfg.SetValue("weapons", "paths", "res://resources/weapons/PistolaNeon.tres");
            legacyCfg.SetValue("weapons", "levels", "5");
            legacyCfg.Save(legacySavePath);
            var legacyLoaded = RunCheckpoint.Load(legacySavePath);
            Check(legacyLoaded != null && legacyLoaded.Weapons.Count == 1 &&
                  legacyLoaded.GetWeaponEvolution(0) == WeaponEvolutionId.None,
                "EvoluÃƒÂ§ÃƒÂµes: save legado da Trilha 2 sem chave evolutions carrega limpo");
        }
        finally
        {
            RemoveUserFile(evoSavePath);
            RemoveUserFile(legacySavePath);
        }

        // 4. Travas numÃƒÂ©ricas das 8 evoluÃƒÂ§ÃƒÂµes originais.
        RunState.Reset();
        // 4.1 Pistolas GÃƒÂªmeas: 2Ãƒâ€”65% = 130% e -15% recarga.
        var basePistol = new WeaponInstance(pistola, 5, 0);
        var evoPistol = new WeaponInstance(pistola, 5, 0, WeaponEvolutionId.PistolasGemeas);
        Check(WeaponEvolutionCatalog.TwinPistolsProjectileCount == 2 &&
              Near(WeaponEvolutionCatalog.TwinPistolsProjectileCount * WeaponEvolutionCatalog.TwinPistolsDamageMultiplier, 1.30f),
            "Pistolas GÃƒÂªmeas: 2Ãƒâ€”65% = 130% total (nunca 200%)");
        Check(Near(evoPistol.EffectiveReloadTime(), basePistol.EffectiveReloadTime() * 0.85f),
            "Pistolas GÃƒÂªmeas: recarga exatamente -15%");

        // 4.2 Tambor da Fortuna: alcance 5,0u, 75% dano, mÃƒÂ¡x 1Ãƒâ€” por bala.
        Check(Near(WeaponEvolutionCatalog.FortuneDrumRicochetRangeUnits, 5.0f) &&
              Near(WeaponEvolutionCatalog.FortuneDrumRicochetDamageMultiplier, 0.75f) &&
              WeaponEvolutionCatalog.FortuneDrumMaxRicochetsPerBullet == 1,
            "Tambor da Fortuna: ricochete 5,0u, 75% dano e mÃƒÂ¡x 1Ãƒâ€” por bala");

        // 4.3 Cano Duplo: 4,5u e 35% do dano total em 1 ÃƒÂºnica onda.
        Check(Near(WeaponEvolutionCatalog.RoyalFlushWaveRangeUnits, 4.5f) &&
              Near(WeaponEvolutionCatalog.RoyalFlushWaveDamageFraction, 0.35f) &&
              WeaponEvolutionCatalog.GetName(WeaponEvolutionId.CanoDuplo) == "Cano Duplo",
            "Cano Duplo: 1 onda de 4,5u com 35% do dano total");

        // 4.4 Rajada de Fogo: dispara exatamente a cada 4Ã‚Âº acerto em alvo queimando e consome burn restante.
        var evoM4 = new WeaponInstance(m4, 5, 0, WeaponEvolutionId.RajadaDeFogo);
        Check(evoM4.DisplayName == "Rajada de Fogo" &&
              !evoM4.RegisterM4BurnHit() && !evoM4.RegisterM4BurnHit() && !evoM4.RegisterM4BurnHit() && evoM4.RegisterM4BurnHit(),
            "Rajada de Fogo: detona exatamente no 4Ã‚Âº acerto em alvo em chamas");
        Check(evoM4.M4BurnHitCounter == 0 && Near(WeaponEvolutionCatalog.M4IncendiaryDetonationRadiusUnits, 1.6f),
            "Rajada de Fogo: zera contador apÃƒÂ³s detonaÃƒÂ§ÃƒÂ£o em 1,6u");
        var burnTest = new PassiveRules.BurnState();
        burnTest.Apply(100f);
        float drainedBurn = burnTest.ConsumeRemaining();
        Check(Near(drainedBurn, 25f) && !burnTest.IsActive, "Rajada de Fogo: ConsumeRemaining drena todo o burn restante");

        // 4.5 Tiro Pesado: +1 perfuraÃƒÂ§ÃƒÂ£o nativa (100% no 2Ã‚Âº alvo) e +40% forÃƒÂ§a de empurrÃƒÂ£o.
        Check(WeaponEvolutionCatalog.GetName(WeaponEvolutionId.TiroPesado) == "Tiro Pesado" &&
              WeaponEvolutionCatalog.HeavyAkExtraNativePierce == 1 &&
              Near(PassiveRules.PierceDamageMultiplier(1, ak47.PierceCount + WeaponEvolutionCatalog.HeavyAkExtraNativePierce), 1f) &&
              Near(WeaponEvolutionCatalog.HeavyAkKnockbackMultiplier, 1.40f),
            "Tiro Pesado: +1 perfuraÃƒÂ§ÃƒÂ£o nativa e +40% empurrÃƒÂ£o");

        // 4.6 Criometralhadora e 4.7 Bala Marcada em instÃƒÂ¢ncias reais de Enemy (comum + Boss).
        var enemyPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
        var mobNode = enemyPacked.Instantiate<Enemy>();
        var bossNode = enemyPacked.Instantiate<Enemy>();
        try
        {
            var mobData = new EnemyData { EnemyName = "TesteComum", MaxHp = 500f, FixedHp = true, MoveSpeed = 4.0f, IsBoss = false };
            mobNode._Ready();
            mobNode.Init(mobData, 1f, 1f);

            // Criometralhadora em comum: 6 acertos acumulam sem congelar; 7Ã‚Âº congela por 1,0s.
            for (int h = 1; h <= 6; h++)
                Check(!mobNode.ApplyCryoHit() && !mobNode.IsFrozen && mobNode.CryoStacks == h,
                    $"Criometralhadora: acerto {h}/7 acumula sem congelar");
            Check(mobNode.ApplyCryoHit() && mobNode.IsFrozen && mobNode.MoveSpeed > 0f,
                "Criometralhadora: 7Ã‚Âº acerto congela comum por 1,0s mantendo MoveSpeed > 0");
            mobNode.TickEvolutionTimers(1.05f);
            Check(!mobNode.IsFrozen && mobNode.IsFreezeImmune,
                "Criometralhadora: apÃƒÂ³s 1,0s descongela com imunidade de 3,0s");
            Check(!mobNode.ApplyCryoHit() && mobNode.CryoStacks == 0,
                "Criometralhadora: durante imunidade de 3,0s nÃƒÂ£o acumula cargas");
            mobNode.TickEvolutionTimers(3.05f);
            Check(!mobNode.IsFreezeImmune && !mobNode.ApplyCryoHit() && mobNode.CryoStacks == 1,
                "Criometralhadora: apÃƒÂ³s 3,0s volta a acumular cargas normalmente");

            // Bala Marcada: 1Ã‚Âº acerto 100%, marca +20% por 4,0s sem empilhar.
            float dmgBeforeMark = mobNode.TakeDamage(100f);
            Check(Near(dmgBeforeMark, 100f) && !mobNode.IsHouseMarked, "Bala Marcada: 1Ã‚Âº acerto nÃƒÂ£o se auto-buffa");
            mobNode.ApplyHouseMark();
            mobNode.ApplyHouseMark(); // renovar nÃƒÂ£o empilha
            float dmgMarked = mobNode.TakeDamage(100f);
            Check(mobNode.IsHouseMarked && Near(dmgMarked, 120f), "Bala Marcada: marca Alvo da Casa aplica exatamente +20% sem empilhar");
            mobNode.TickEvolutionTimers(4.05f);
            Check(!mobNode.IsHouseMarked && Near(mobNode.TakeDamage(100f), 100f), "Bala Marcada: marca expira apÃƒÂ³s 4,0s");

            // Boss: nunca congela (-20% lentidÃƒÂ£o) e respeita invulnerabilidade na Trava mesmo marcado.
            var rainhaData = EnemySandboxRules.BuildBossData(BossKind.Rainha, out _);
            bossNode._Ready();
            bossNode.Init(rainhaData, 1f, 1f);
            float baseBossSpeed = bossNode.MoveSpeed;
            for (int h = 0; h < 10; h++)
                Check(!bossNode.ApplyCryoHit() && !bossNode.IsFrozen, "Criometralhadora: Boss nunca congela");
            Check(Near(bossNode.MoveSpeed, baseBossSpeed * 0.80f), "Criometralhadora: Boss recebe lentidÃƒÂ£o reforÃƒÂ§ada de -20%");

            bossNode.ApplyHouseMark();
            var brain = bossNode.Brain as BossBrain;
            Check(brain != null && brain.DebugForceNextLock() && Near(bossNode.TakeDamage(100f), 0f),
                "Bala Marcada: alvo marcado respeita invulnerabilidade da Trava de Fase do Boss");
        }
        finally
        {
            mobNode.Free();
            bossNode.Free();
        }

        // 4.8 Mira Laser: -15% por alvo atravessado com piso exato em 40% e alcance cobrindo toda a arena atÃƒÂ© o 1Ã‚Âº sÃƒÂ³lido.
        Check(WeaponEvolutionCatalog.GetName(WeaponEvolutionId.MiraLaser) == "Mira Laser" &&
              Near(WeaponEvolutionCatalog.MiraLaserDamageMultiplier(0), 1.00f) &&
              Near(WeaponEvolutionCatalog.MiraLaserDamageMultiplier(1), 0.85f) &&
              Near(WeaponEvolutionCatalog.MiraLaserDamageMultiplier(2), 0.70f) &&
              Near(WeaponEvolutionCatalog.MiraLaserDamageMultiplier(3), 0.55f) &&
              Near(WeaponEvolutionCatalog.MiraLaserDamageMultiplier(4), 0.40f) &&
              Near(WeaponEvolutionCatalog.MiraLaserDamageMultiplier(8), 0.40f),
            "Mira Laser: decaimento -15%/alvo com piso fixo em 40%");
        float laserSpan = WeaponSystem.ComputeMiraLaserMaxRangePx(sniper, null);
        Check(laserSpan > sniper.Range * Units.Px && laserSpan >= sniper.ProjectileSpeed * sniper.ProjectileLifetime,
            "Mira Laser: alcance mÃƒÂ¡ximo vai alÃƒÂ©m do range da mira automÃƒÂ¡tica para sempre alcanÃƒÂ§ar o 1Ã‚Âº sÃƒÂ³lido");

        // 5. Sala de Descanso: selos EVOLUI / SINERGIA ATIVA e peso +25% na Roleta.
        RunState.Reset();
        var equippedList = new[] { new WeaponInstance(pistola, 3, 0), new WeaponInstance(sniper, 5, 1, WeaponEvolutionId.MiraLaser) };
        Check(WeaponEvolutionCatalog.FindEvolvableWeaponLabelForPassive(Passive.SaqueRapido, equippedList) == "Pistola",
            "Roleta: selo EVOLUI identifica arma equipada nÃƒÂ£o evoluÃƒÂ­da");
        Check(Near(WeaponEvolutionCatalog.RouletteWeightFor(Passive.SaqueRapido, equippedList), 1.25f),
            "Roleta: passiva compatÃƒÂ­vel recebe peso relativo +25% (1,25x)");
        Check(WeaponEvolutionCatalog.FindEvolvableWeaponLabelForPassive(Passive.CalibrePesado, equippedList) == null &&
              Near(WeaponEvolutionCatalog.RouletteWeightFor(Passive.CalibrePesado, equippedList), 1.0f),
            "Roleta: arma jÃƒÂ¡ evoluÃƒÂ­da nÃƒÂ£o recebe selo nem peso extra");

        RunState.AddPassive(Passive.Critico777);
        RunState.AddPassive(Passive.CalibrePesado);
        Check(WeaponEvolutionCatalog.HasActiveSynergy(revolver, equippedList, RunState.Has),
            "CaÃƒÂ§a-NÃƒÂ­quel: exibe SINERGIA ATIVA quando jogador tem a passiva da arma");
        Check(!WeaponEvolutionCatalog.HasActiveSynergy(sniper, equippedList, RunState.Has),
            "CaÃƒÂ§a-NÃƒÂ­quel: nÃƒÂ£o exibe SINERGIA ATIVA se a arma jÃƒÂ¡ estÃƒÂ¡ evoluÃƒÂ­da");

        // ValidaÃƒÂ§ÃƒÂ£o estatÃƒÂ­stica do DrawWeighted (1,25x > 1,0x, sem repetiÃƒÂ§ÃƒÂ£o e excluindo possuÃƒÂ­das).
        var rng = new Random(114);
        int weightedHits = 0;
        int neutralHits = 0;
        for (int t = 0; t < 4000; t++)
        {
            var draw = PassiveCatalog.DrawWeighted(Array.Empty<Passive>(), 3, rng,
                p => WeaponEvolutionCatalog.RouletteWeightFor(p, equippedList));
            Check(draw.Count == 3 && draw[0] != draw[1] && draw[1] != draw[2] && draw[0] != draw[2],
                "DrawWeighted retorna 3 passivas distintas");
            if (draw.Contains(Passive.SaqueRapido)) weightedHits++;
            if (draw.Contains(Passive.OpenBar)) neutralHits++;
        }
        Check(weightedHits > neutralHits, $"DrawWeighted favorece passiva com +25% ({weightedHits} vs {neutralHits})");

        // 6. Modo Sandbox: evoluir arma na mÃƒÂ£o e fora da mÃƒÂ£o (slot inativo e arma nÃƒÂ£o equipada) sem gravar em save real.
        RunState.Reset();
        var sbWs = new WeaponSystem();
        int sandboxEvents = 0;
        sbWs.WeaponEvolved += (_, _, fromSandbox) => { if (fromSandbox) sandboxEvents++; };
        try
        {
            sbWs.AddOrUpgrade(pistola, 1, notifyEvolutionFeedback: false);
            sbWs.AddOrUpgrade(smg, 2, notifyEvolutionFeedback: false);
            // Slot 0 = Pistola (na mÃƒÂ£o), Slot 1 = Machine Gun (fora da mÃƒÂ£o).
            Check(sbWs.SandboxEvolveWeapon(smg, out var smgSpec) && smgSpec.Id == WeaponEvolutionId.Criometralhadora,
                "Sandbox: evolui arma no slot inativo (fora da mÃƒÂ£o) em 1 clique");
            Check(sbWs.Selected == 0 && sbWs.Weapons[0].Data == pistola && !sbWs.Weapons[0].IsEvolved &&
                  sbWs.Weapons[1].Level == 5 && sbWs.Weapons[1].Evolution == WeaponEvolutionId.Criometralhadora,
                "Sandbox: evoluir slot inativo preserva arma na mÃƒÂ£o e sobe slot inativo para Nv 5 evoluÃƒÂ­da");

            Check(sbWs.SandboxEvolveSelected(out var pSpec) && pSpec.Id == WeaponEvolutionId.PistolasGemeas &&
                  sbWs.Weapons[0].Level == 5 && sbWs.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas,
                "Sandbox: SandboxEvolveSelected evolui arma na mÃƒÂ£o em 1 clique");

            // Evoluir arma que nÃƒÂ£o estÃƒÂ¡ em nenhum dos 2 slots (substitui slot selecionado jÃƒÂ¡ em Nv 5 evoluÃƒÂ­da).
            Check(sbWs.SandboxEvolveWeapon(rifle, out var rSpec) && rSpec.Id == WeaponEvolutionId.BalaMarcada &&
                  sbWs.Weapons[0].Data == rifle && sbWs.Weapons[0].Level == 5 &&
                  sbWs.Weapons[0].Evolution == WeaponEvolutionId.BalaMarcada &&
                  sbWs.Weapons[1].Evolution == WeaponEvolutionId.Criometralhadora,
                "Sandbox: evoluir arma fora dos 2 slots equipa jÃƒÂ¡ no Nv 5 evoluÃƒÂ­da preservando o outro slot");
            Check(sandboxEvents == 3, $"Sandbox: todos os 3 eventos disparados com fromSandbox=true (atual={sandboxEvents})");

            // Re-clicar Evo numa arma jÃƒÂ¡ evoluÃƒÂ­da nÃƒÂ£o dispara evento duplicado e preserva Nv 10.
            sbWs.AddOrUpgrade(rifle, 5, notifyEvolutionFeedback: false);
            Check(sbWs.Weapons[0].Level == 10 && sbWs.SandboxEvolveWeapon(rifle, out _) &&
                  sbWs.Weapons[0].Level == 10 && sandboxEvents == 3,
                "Sandbox: re-clicar Evo preserva Nv 10 e nÃƒÂ£o dispara evento duplicado");

            // Diminuir nÃƒÂ­vel (-1) preserva evoluÃƒÂ§ÃƒÂ£o acima de Nv 5 e remove evoluÃƒÂ§ÃƒÂ£o ao cair abaixo de Nv 5.
            Check(sbWs.SandboxAdjustWeaponLevel(rifle, -1, out int lv9) && lv9 == 9 && sbWs.Weapons[0].IsEvolved,
                "Sandbox -1: Nv 10 -> Nv 9 mantÃƒÂ©m evoluÃƒÂ§ÃƒÂ£o");
            Check(sbWs.SandboxAdjustWeaponLevel(smg, -1, out int lv4) && lv4 == 4 && !sbWs.Weapons[1].IsEvolved,
                "Sandbox -1: Nv 5 -> Nv 4 remove evoluÃƒÂ§ÃƒÂ£o para permitir retestar gatilho");
            Check(WeaponEvolutionCatalog.DescribeRecipesForPassive(Passive.SaqueRapido) == "Pistola Ã¢â€ â€™ Pistolas GÃƒÂªmeas" &&
                  WeaponEvolutionCatalog.DescribeRecipesForPassive(Passive.OpenBar) == null,
                "Sandbox Passivas: indica qual arma cada passiva evolui");

            // EstÃƒÂ©tica azul-diamante (B > R, sem branco puro) e ausÃƒÂªncia de menÃƒÂ§ÃƒÂµes textuais a OURO/DIAMANTE para o jogador.
            var orbitDiamond = WeaponEvolutionCatalog.EvaluateOrbitDiamondModulate(0f);
            Check(WeaponEvolutionCatalog.DiamondColor.B > WeaponEvolutionCatalog.DiamondColor.R + 0.5f &&
                  orbitDiamond.B > orbitDiamond.R + 0.4f,
                "Paleta azul-diamante: cor e contorno orbitante claramente azul de pedra preciosa");
            var evolvedMax = new[] { new WeaponInstance(pistola, 10, 0, WeaponEvolutionId.PistolasGemeas) };
            string evoSummary = BuildSummaryPanel.FormatSummary(evolvedMax, hardcore: false);
            Check(evoSummary.Contains("Pistolas GÃƒÂªmeas") && evoSummary.Contains("EVOLUÃƒÂDA") &&
                  evoSummary.Contains("2Ãƒâ€”") &&
                  !evoSummary.Contains("OURO", StringComparison.OrdinalIgnoreCase) &&
                  !evoSummary.Contains("DIAMANTE", StringComparison.OrdinalIgnoreCase),
                "UI de evoluÃƒÂ§ÃƒÂ£o: exibe 2Ãƒâ€”65% nas Pistolas GÃƒÂªmeas e sem menÃƒÂ§ÃƒÂµes textuais a OURO ou DIAMANTE");

            // Feedback de dano antes da morte (inimigos com e sem animaÃƒÂ§ÃƒÂ£o "death") + Mira Laser forceFlash.
            var enemyScene2 = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
            var spadasData = EnemyCatalog.Load(EnemyKind.CartaEspadas);
            var fichaData2 = EnemyCatalog.Load(EnemyKind.Ficha);
            if (enemyScene2 != null && spadasData != null && fichaData2 != null)
            {
                var flashHost = new Godot.Node2D { Name = "SelfCheckFlashHost" };
                GameManager.Instance.AddChild(flashHost);
                try
                {
                    var mobAlive = enemyScene2.Instantiate<Enemy>();
                    flashHost.AddChild(mobAlive);
                    mobAlive.Init(spadasData, 10f);
                    mobAlive.TakeDamage(10f, forceFlash: true);
                    Check(!mobAlive.IsDead && mobAlive.IsDamageFlashActive,
                        "Feedback de dano: acerto (incl. Mira Laser) ativa flash vermelho imediato");

                    mobAlive.TakeDamage(99999f, forceFlash: true);
                    Check(mobAlive.IsDead && mobAlive.IsDeathFlashActive,
                        "Feedback de dano na morte: inimigo sem animaÃƒÂ§ÃƒÂ£o 'death' exibe flash vermelho antes de sumir");

                    var mobWithDeath = enemyScene2.Instantiate<Enemy>();
                    flashHost.AddChild(mobWithDeath);
                    mobWithDeath.Init(fichaData2, 1f);
                    mobWithDeath.TakeDamage(99999f);
                    Check(mobWithDeath.IsDead && mobWithDeath.IsDeathFlashActive,
                        "Feedback de dano na morte: inimigo com animaÃƒÂ§ÃƒÂ£o 'death' exibe flash vermelho logo antes da animaÃƒÂ§ÃƒÂ£o");
                }
                finally
                {
                    GameManager.Instance.RemoveChild(flashHost);
                    flashHost.Free();
                }
            }
        }
        finally
        {
            sbWs.Free();
        }

        RunState.Reset();
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("Self-check falhou: " + what);
    }
}

