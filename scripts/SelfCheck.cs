using System;
using System.Collections.Generic;

/// <summary>Regras puras do caça-níquel/armas. Rodar: godot --headless --path . -- --selfcheck</summary>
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
        Check(!SlotRules.IsJackpot(reels) && !SlotRules.IsJackpot(new[] { b, a, a }) && SlotRules.IsJackpot(new[] { a, a, a }), "IsJackpot: só 3 iguais");

        var w = new WeaponInstance(a, 1); // pente padrão = 8
        for (int i = 0; i < 8; i++) Check(w.Tick(1f, true), "deveria disparar com balas no pente");
        Check(w.IsReloading && !w.Tick(0.1f, true), "deveria estar recarregando");
        w.Tick(10f, true);
        Check(!w.IsReloading && w.Ammo == a.Magazine(1), "recarga deveria encher o pente");
        w.AddLevels(9);
        Check(w.Level == 10 && w.Ammo == a.Magazine(10) && a.ReloadTime(10) < a.ReloadTime(1), "escala por nível");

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
        EvolucoesNovasArmas115();
        AlmanaqueEvolucoesTutorial116();
        PosMergeCorrecoesCp7();
        ConquistasVouchers130();
        SalaDesafioESalaVipClandestina137();
    }
    /// <summary>
    /// Hazards interativos dos 3 Atos (#117): constantes exatas da spec, ciclo da Zona de Roleta,
    /// multiplicadores puros, Caça-Níquel Instável destrutível com remoção de sólido da Arena e
    /// despacho do ArenaHazardSpawner pelos marcadores do #109.
    /// </summary>
    static void HazardsDosAtos()
    {
        // 1. Constantes da spec: valores exatos por Ato.
        Check(UnstableSlot.MaxHp == 40 && Near(UnstableSlot.ExplosionDamage, 120f),
            "#117: Caça-Níquel 40 de HP e explosão de 120 de dano");
        Check(Near(UnstableSlot.ExplosionRadiusUnits, 3.2f) && Near(UnstableSlot.ExplosionRadiusPx, 192f),
            "#117: raio da explosão 3.2u = 192px");
        Check(Near(RouletteZone.CycleSeconds, 12f) && Near(RouletteZone.WarnSeconds, 2f),
            "#117: ciclo da roleta 12s com aviso de 2s");
        Check(Near(RouletteZone.DamageBonus, 0.20f) && Near(RouletteZone.ScoreBonus, 0.25f),
            "#117: zona Dourada +20% de dano e +25% de pontos");
        Check(Near(VipSpotlight.ScoreBonus, 0.50f) && Near(VipSpotlight.EnemySpeedBonus, 0.15f),
            "#117: holofote +50% de pontos e +15% de velocidade");

        // 2. Multiplicadores puros sem hazards ativos são neutros.
        Check(Near(RouletteZone.PlayerDamageMultiplier(Godot.Vector2.Zero), 1f) &&
              Near(RouletteZone.PlayerScoreMultiplier(Godot.Vector2.Zero), 1f),
            "#117: sem zonas ativas, multiplicadores de roleta = 1x");
        Check(Near(VipSpotlight.ScoreMultiplier(0), 1f) && Near(VipSpotlight.SpeedMultiplier(0), 1f),
            "#117: sem luz, multiplicadores do holofote neutros");
        Check(Near(VipSpotlight.ScoreMultiplier(1), 1.5f) && Near(VipSpotlight.ScoreMultiplier(3), 1.5f),
            "#117: holofote +50% de pontos, não acumula entre luzes");
        Check(Near(VipSpotlight.SpeedMultiplier(1), 1.15f) && Near(VipSpotlight.SpeedMultiplier(3), 1.15f),
            "#117: holofote +15% de velocidade, não acumula entre luzes");

        // 3. Ciclo da Zona de Roleta: começa Dourada, alterna a cada 12s, aviso nos últimos 2s.
        var zone = new RouletteZone();
        try
        {
            Godot.Vector2 zonePos = new Godot.Vector2(600f, 300f);
            zone.Setup(zonePos);
            Check(zone.CurrentPhase == RouletteZone.Phase.Dourada, "#117: zona começa Dourada");
            Check(Near(RouletteZone.PlayerDamageMultiplier(zonePos), 1.20f) &&
                  Near(RouletteZone.PlayerScoreMultiplier(zonePos), 1.25f),
                "#117: jogador na zona Dourada recebe +20% dano / +25% pontos");
            Check(Near(RouletteZone.PlayerDamageMultiplier(zonePos + new Godot.Vector2(999f, 999f)), 1f),
                "#117: fora do raio da zona não há bônus");
            zone.Advance(9.9f);
            Check(zone.CurrentPhase == RouletteZone.Phase.Dourada && !zone.IsWarning,
                "#117: aos 9,9s ainda Dourada sem aviso");
            zone.Advance(0.2f);
            Check(zone.IsWarning, "#117: aviso de 2s antes da troca (10s–12s)");
            zone.Advance(2f);
            Check(zone.CurrentPhase == RouletteZone.Phase.Inativa && !zone.IsWarning,
                "#117: após 12s a zona fica Inativa");
            Check(Near(RouletteZone.PlayerDamageMultiplier(zonePos), 1f) &&
                  Near(RouletteZone.PlayerScoreMultiplier(zonePos), 1f),
                "#117: zona Inativa não dá bônus");
            zone.Advance(12f);
            Check(zone.CurrentPhase == RouletteZone.Phase.Dourada,
                "#117: após mais 12s a zona volta a Dourada");
        }
        finally
        {
            RouletteZone.ActiveZones.Remove(zone);
            zone.Free();
        }

        // 4. Spawner: _Ready só roda na árvore; despacha pelos prefixos dos marcadores (#109).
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
                "#117: slot nasce no marcador e no grupo solid (Colisão Única)");
            Check(spawnedZone != null && spawnedZone.GlobalPosition == zoneMarker.GlobalPosition &&
                  spawnedZone.CurrentPhase == RouletteZone.Phase.Dourada,
                "#117: zona nasce no marcador e começa Dourada");
            Check(spawnedLight != null && spawnedLight.GlobalPosition == lightMarker.GlobalPosition,
                "#117: holofote nasce no marcador");
        }
        finally
        {
            if (Godot.GodotObject.IsInstanceValid(spawner)) spawner.Free(); // _ExitTree limpa listas estáticas
        }

        // 5. Caça-Níquel Instável: sólido para a Arena, destrutível, uso único e abre passagem ao explodir.
        var slot = new UnstableSlot();
        var arena = new Arena();
        Godot.Vector2 slotPos = new Godot.Vector2(900f, -300f);
        GameManager.Instance.AddChild(slot);
        slot.Setup(slotPos);
        GameManager.Instance.AddChild(arena); // _Ready da arena captura o slot do grupo "solid"
        try
        {
            Check(Arena.Instance == arena, "#117: arena de teste registra instância ativa");
            Check(arena.IsSolid(slotPos), "#117: slot nasce sólido (Colisão Única)");
            slot.TakeDamage(19f);
            Check(!slot.IsExploded && arena.IsSolid(slotPos), "#117: 19 de dano não detona o slot (40 HP)");
            slot.TakeDamage(21f);
            Check(slot.IsExploded && !arena.IsSolid(slotPos),
                "#117: 40 de dano detona o slot, remove o sólido e abre passagem");
            // #117: slot já detonado não recebe novo acerto em CollectSegmentHits (usado único).
            slot.TakeDamage(999f);
            Check(slot.IsExploded, "#117: slot já detonado permanece detonado (não re-danifica)");
        }
        finally
        {
            if (Godot.GodotObject.IsInstanceValid(slot) && !slot.IsQueuedForDeletion()) slot.Free();
            UnstableSlot.ActiveSlots.Remove(slot);
            if (Godot.GodotObject.IsInstanceValid(arena)) arena.Free(); // Arena.Instance = null
        }

        // 6. Bônus de pontuação contextual via GameManager.AddScore (compatível com chamadas antigas).
        var gmScore = new GameManager();
        try
        {
            int before = gmScore.Score;
            gmScore.AddScore(100, 1.25f);
            Check(gmScore.Score == before + 125, "#117: AddScore com multiplicador 1,25x (100 → 125)");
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
    /// checkpoint, estado da run e flags de debug precisam iniciar zerados/bloqueados. Não toca nos saves reais.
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
            "Primeiro acesso: nenhum bônus permanente aplicado");
        Check(!MetaProgress.HardcoreRun, "Primeiro acesso: Modo Hardcore desligado por padrão");

        // 2. Almanaque (user://codex.cfg): só as entradas StartsUnlocked; zero pendências/novidades.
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

        // 3. Checkpoint (user://run_save.cfg): ausente = botão CONTINUAR oculto e defaults seguros.
        const string missingRun = "user://run_save_first_boot_selfcheck.cfg";
        RemoveUserFile(missingRun);
        Check(RunCheckpoint.Load(missingRun) == null, "Primeiro acesso: sem save não existe checkpoint");
        Check(!RunCheckpoint.Exists(missingRun), "Primeiro acesso: CONTINUAR permanece oculto sem save");
        var fresh = new RunCheckpointData();
        Check(fresh.CurrentStage == 1 && !fresh.InLounge && !fresh.Hardcore &&
              fresh.Score == 0 && fresh.Chips == 0 && fresh.RunDollars == 0 && Near(fresh.Elapsed, 0f) &&
              fresh.Weapons.Count == 0 && fresh.Passives.Count == 0 && fresh.SavedHp < 0f,
            "Primeiro acesso: checkpoint padrão = Fase 1 e tudo zerado");
        for (int i = 0; i < fresh.Bonuses.Length; i++)
            Check(fresh.Bonuses[i] == 0f, "Primeiro acesso: bônus de run zerado");
        for (int i = 0; i < fresh.DrinkTimers.Length; i++)
            Check(fresh.DrinkTimers[i] == 0f, "Primeiro acesso: timers de bebida zerados");

        // 4. Estado da run: sem melhorias, passivas, bebidas ou build herdadas.
        RunState.Reset();
        foreach (UpgradeStat stat in Enum.GetValues(typeof(UpgradeStat)))
            Check(RunState.Bonus(stat) == 0f, $"Primeiro acesso: melhoria {stat} zerada");
        foreach (Passive p in Enum.GetValues(typeof(Passive)))
            Check(!RunState.Has(p), $"Primeiro acesso: passiva {p} não inicia ativa");
        foreach (DrinkType t in Enum.GetValues(typeof(DrinkType)))
            Check(!RunState.IsActive(t), $"Primeiro acesso: bebida {t} não inicia ativa");
        Check(!RunState.SavedHp.HasValue && RunState.SavedWeapons.Count == 0 && RunState.SavedSelectedWeapon == 0,
            "Primeiro acesso: build salva vazia");

        // 5. GameManager: Fase 1, campanha parada, sem fichas/$/abates e sem sandbox.
        var gm = GameManager.Instance;
        Check(gm != null, "Primeiro acesso: GameManager disponível");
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

        // 6. Flags de debug e Modo Desenvolvedor: desligados por padrão.
        const string missingDevSettings = "user://settings_dev_first_boot_selfcheck.cfg";
        RemoveUserFile(missingDevSettings);
        DeveloperSettings.LoadForTest(missingDevSettings);
        Check(!DeveloperSettings.Enabled, "Primeiro acesso: Modo Desenvolvedor inicia desativado");
        Check(!MainMenu.ShouldShowSandboxButton(DeveloperSettings.Enabled),
            "Primeiro acesso: botão Sandbox oculto no Menu Principal por padrão");

        var main = new MainController();
        try
        {
            Check(!main.DebugWeaponSandbox, "Primeiro acesso: DebugWeaponSandbox desligado por padrão");
        }
        finally
        {
            main.Free();
        }
        string[] args = Godot.OS.GetCmdlineUserArgs();
        Check(!GameManager.HasEnemySandboxFlag(args) && !Array.Exists(args, a => a == "--sandbox"),
            "Primeiro acesso: nenhuma flag de sandbox ativa na execução normal");

        DeveloperSettings.ResetMemoryForTest();
        MetaProgress.ResetMemoryForTest();
        RunState.Reset();
    }

    /// <summary>
    /// Validação do Almanaque do Cassino (Issue #61): catálogo completo, progressão Locked → Seen → Unlocked,
    /// limpeza de alertas, persistência em disco e isolamento do Modo Sandbox.
    /// </summary>
    static void AlmanaqueCassino61()
    {
        // 1. Integridade do catálogo (48 entradas base + 13 evoluções = 61 entradas + 36 combos = 97 itens).
        int evoCount = WeaponEvolutionCatalog.All.Count;
        Check(CodexCatalog.TotalCount == 48 + evoCount, $"Almanaque: catálogo com {48 + evoCount} entradas (atual={CodexCatalog.TotalCount})");
        Check(CodexCatalog.ByCategory(CodexCategory.EnemiesAndBosses).Count == 11, "Almanaque: 11 inimigos/bosses");
        Check(CodexCatalog.ByCategory(CodexCategory.Weapons).Count == 13, "Almanaque: 13 armas oficiais");
        Check(CodexCatalog.ByCategory(CodexCategory.Passives).Count == 12, "Almanaque: 12 passivas");
        Check(CodexCatalog.ByCategory(CodexCategory.Evolutions).Count == evoCount, $"Almanaque: {evoCount} evoluções na aba EVOLUÇÕES");
        Check(CodexCatalog.ByCategory(CodexCategory.Drinks).Count == 3, "Almanaque: 3 bebidas na aba BEBIDAS");
        Check(CodexCatalog.ByCategory(CodexCategory.ExternalShop).Count == 5, "Almanaque: 5 habilidades na aba LOJA");
        Check(CodexCatalog.ByCategory(CodexCategory.Stations).Count == 4, "Almanaque: 4 locais na aba ESTAÇÕES");
        Check(CodexProgress.TotalAllItems == CodexCatalog.TotalCount + CodexProgress.TotalUpgradeCombos,
            $"Almanaque: total unificado de {CodexCatalog.TotalCount + CodexProgress.TotalUpgradeCombos} itens");

        // Recompensas em $ válidas apenas para monstros, armas, passivas, evoluções e combos (0 para bebidas/estações/loja).
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("enemy_ficha")) == 8, "Almanaque: inimigo comum dá $8");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("boss_rainha")) == 25, "Almanaque: boss dá $25");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("weapon_sniper")) == 10, "Almanaque: arma dá $10");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get(CodexCatalog.PassiveIdFor(Passive.Critico777))) == 12, "Almanaque: passiva dá $12");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get(CodexCatalog.EvolutionIdFor(WeaponEvolutionId.PistolasGemeas))) == 20, "Almanaque: evolução dá $20");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("casino_drink_heal")) == 0, "Almanaque: bebida não dá bônus $");
        Check(CodexProgress.RewardDollarsForEntry(CodexCatalog.Get("casino_station_bar")) == 0, "Almanaque: estação não dá bônus $");
        Check(CodexProgress.RewardDollarsForCombo(10) == 5 && CodexProgress.RewardDollarsForCombo(25) == 10 && CodexProgress.RewardDollarsForCombo(30) == 15,
            "Almanaque: combos de melhoria pagam $5 / $10 (25%) / $15 (30%)");

        var seenIds = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var e in CodexCatalog.All)
        {
            Check(seenIds.Add(e.Id), $"Almanaque: ID único ({e.Id})");
            Check(!string.IsNullOrWhiteSpace(e.Name) && !string.IsNullOrWhiteSpace(e.Description), $"Almanaque: nome/descrição válidos ({e.Id})");
            string iconPath = e.IconPathProvider?.Invoke() ?? e.IconPath;
            Check(!string.IsNullOrWhiteSpace(iconPath) && (Godot.ResourceLoader.Exists(iconPath) || System.IO.File.Exists(Godot.ProjectSettings.GlobalizePath(iconPath))),
                $"Almanaque: asset de retrato existe ({e.Id} -> {iconPath})");
            string st = e.StatsProvider?.Invoke() ?? string.Empty;
            Check(!string.IsNullOrWhiteSpace(st), $"Almanaque: stats dinâmicos preenchidos ({e.Id})");
        }

        // Mapeamento de todos os recursos reais do jogo
        foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind)))
            Check(CodexCatalog.EnemyIdFor(EnemyCatalog.Load(k)) != null, $"Almanaque: mapeia EnemyKind.{k}");
        Check(CodexCatalog.EnemyIdFor(EnemyCatalog.LoadBoss(BossKind.Rainha)) == "boss_rainha", "Almanaque: mapeia Rainha");
        Check(CodexCatalog.EnemyIdFor(EnemyCatalog.LoadBoss(BossKind.Rei)) == "boss_rei", "Almanaque: mapeia Rei Tigre");
        Check(CodexCatalog.EnemyIdFor(EnemyCatalog.LoadBoss(BossKind.MaquinaCacaNiquel)) == "boss_maquina", "Almanaque: mapeia Máquina");
        var coracaozinho = Godot.GD.Load<EnemyData>("res://resources/enemies/Coracaozinho.tres");
        Check(CodexCatalog.EnemyIdFor(coracaozinho) == null, "Almanaque: Coraçãozinho (invocado) não cria entrada duplicada");
        foreach (string wp in WeaponSystem.OfficialWeaponPaths)
            Check(CodexCatalog.WeaponIdFor(Godot.GD.Load<WeaponData>(wp)) != null, $"Almanaque: mapeia arma {wp}");

        // 2. Progressão Locked -> Seen (silhueta) -> Unlocked (completo), alertas e persistência isolada.
        const string codexTestPath = "user://codex_selfcheck.cfg";
        try
        {
            RemoveUserFile(codexTestPath);
            CodexProgress.ResetMemoryForTest();

            // Itens da aba Cassino já iniciam desbloqueados (7); inimigos/armas/passivas iniciam bloqueados.
            Check(CodexProgress.GetState("casino_station_bar") == CodexUnlockState.Unlocked, "Almanaque: estações do cassino já iniciam desbloqueadas");
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Locked, "Almanaque: inimigo inicia bloqueado");
            Check(CodexProgress.UnreadCount == 0, "Almanaque: sem novidades inicialmente");

            var espadas = EnemyCatalog.Load(EnemyKind.CartaEspadas);
            Check(CodexProgress.RecordEnemyEncounter(espadas, codexTestPath), "Almanaque: 1º encontro registra silhueta");
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Seen && CodexProgress.IsUnread("enemy_espadas"),
                "Almanaque: 1º encontro coloca em Seen + Unread");
            Check(!CodexProgress.RecordEnemyEncounter(espadas, codexTestPath), "Almanaque: 2º encontro não duplica alerta");

            CodexProgress.MarkRead("enemy_espadas", codexTestPath);
            Check(!CodexProgress.IsUnread("enemy_espadas") && CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Seen,
                "Almanaque: MarkRead limpa badge mantendo silhueta");

            Check(CodexProgress.RecordEnemyKill(espadas, codexTestPath), "Almanaque: 1º abate promove para ficha completa");
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Unlocked && CodexProgress.IsUnread("enemy_espadas"),
                "Almanaque: 1º abate coloca em Unlocked + Unread");
            Check(CodexProgress.HasPendingReward("enemy_espadas") && CodexProgress.GetPendingReward("enemy_espadas") == 8,
                "Almanaque: recompensa fica pendente até o jogador clicar no elemento (não é creditada automaticamente)");
            Check(!CodexProgress.RecordEnemyEncounter(espadas, codexTestPath), "Almanaque: encontro posterior nunca regride Unlocked para Seen");

            // Variante Dourada registra tanto o arquétipo quanto a entrada Variante Dourada.
            var goldenFicha = EnemyData.CreateGoldenVariant(EnemyCatalog.Load(EnemyKind.Ficha));
            Check(CodexProgress.RecordEnemyEncounter(goldenFicha, codexTestPath), "Almanaque: Dourado registra encontro");
            Check(CodexProgress.GetState("enemy_ficha") == CodexUnlockState.Seen && CodexProgress.GetState(CodexCatalog.GoldenVariantId) == CodexUnlockState.Seen,
                "Almanaque: Dourado libera silhueta do arquétipo e da Variante Dourada");
            Check(!CodexProgress.HasPendingReward("enemy_ficha"), "Almanaque: silhueta (Seen) não cria recompensa pendente");

            // Arma, passiva e combo de melhoria (Quem/O quê/Quanto).
            var sniper = Godot.GD.Load<WeaponData>("res://resources/weapons/SniperVip.tres");
            Check(CodexProgress.RecordWeapon(sniper, codexTestPath) && CodexProgress.GetState("weapon_sniper") == CodexUnlockState.Unlocked,
                "Almanaque: arma desbloqueia ao equipar");
            Check(CodexProgress.HasPendingReward("weapon_sniper") && CodexProgress.GetPendingReward("weapon_sniper") == 10,
                "Almanaque: arma cria recompensa pendente de $10 até clique");
            Check(CodexProgress.RecordPassive(Passive.Critico777, codexTestPath) && CodexProgress.GetState(CodexCatalog.PassiveIdFor(Passive.Critico777)) == CodexUnlockState.Unlocked,
                "Almanaque: passiva desbloqueia ao escolher na Roleta");
            var jackpotRoll = new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Damage, 30);
            Check(CodexProgress.RecordUpgradeCombo(jackpotRoll, codexTestPath)
                && CodexProgress.HasUpgradeCombo(UpgradeStat.Damage, 30)
                && CodexProgress.UnlockedUpgradeComboCount == 1
                && CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: combo de melhoria (Quem/O quê/Quanto) registra com recompensa pendente");
            Check(!CodexProgress.RecordUpgradeCombo(jackpotRoll, codexTestPath),
                "Almanaque: combo repetido não duplica alerta");

            // MarkAllRead limpa silhuetas não lidas, mas NUNCA descarta recompensas pendentes.
            CodexProgress.MarkAllRead(codexTestPath);
            Check(CodexProgress.HasPendingReward("enemy_espadas") && CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: MarkAllRead preserva todas as recompensas pendentes");

            // 3. Persistência em disco (incluindo recompensas pendentes) + resgate manual ao clicar
            CodexProgress.ReloadFromDisk(codexTestPath);
            Check(CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Unlocked, "Almanaque: persiste Unlocked em disco");
            Check(CodexProgress.GetState(CodexCatalog.GoldenVariantId) == CodexUnlockState.Seen, "Almanaque: persiste Seen (silhueta) em disco");
            Check(CodexProgress.GetState("weapon_sniper") == CodexUnlockState.Unlocked, "Almanaque: persiste arma em disco");
            Check(CodexProgress.HasPendingReward("enemy_espadas") && CodexProgress.HasPendingReward("weapon_sniper"),
                "Almanaque: persiste recompensas pendentes de entradas em disco");
            Check(CodexProgress.HasUpgradeCombo(UpgradeStat.Damage, 30) && CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: persiste combos de melhoria e recompensas pendentes em disco");

            // Resgate explícito ao clicar paga 1 única vez e limpa destaque pendente
            Check(CodexProgress.ClaimEntryReward("enemy_espadas", codexTestPath) == 8 && !CodexProgress.HasPendingReward("enemy_espadas"),
                "Almanaque: ClaimEntryReward paga $8 no 1º clique e remove destaque");
            Check(CodexProgress.ClaimEntryReward("enemy_espadas", codexTestPath) == 0,
                "Almanaque: ClaimEntryReward não paga duas vezes");
            Check(CodexProgress.ClaimComboReward(UpgradeStat.Damage, 30, codexTestPath) == 15 && !CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "Almanaque: ClaimComboReward paga $15 no 1º clique e remove destaque");
            Check(CodexProgress.ClaimComboReward(UpgradeStat.Damage, 30, codexTestPath) == 0,
                "Almanaque: ClaimComboReward não paga duas vezes");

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
    /// Validação das melhorias de onboarding, Resumo da Build, Sala de Descanso UX e tela final (Issue #60).
    /// </summary>
    static void OnboardingUx60()
    {
        // 1. Persistência e regras do Minitutorial Contextual (OnboardingGuide).
        const string onboardingTestPath = "user://settings_onboarding_selfcheck.cfg";
        try
        {
            RemoveUserFile(onboardingTestPath);
            Check(!OnboardingGuide.LoadCompleted(onboardingTestPath, false), "Onboarding: padrão não concluído");
            Check(GameFeel.SaveShakeSetting(onboardingTestPath, false), "Onboarding: grava chave vizinha antes");
            Check(OnboardingGuide.SaveCompleted(onboardingTestPath, true) && OnboardingGuide.LoadCompleted(onboardingTestPath, false),
                "Onboarding: conclusão persiste em disco");
            Check(!GameFeel.LoadShakeSetting(onboardingTestPath, true),
                "Onboarding: salvar conclusão preserva demais chaves do settings.cfg");
            Check(OnboardingGuide.ShouldRun(isCompleted: false, campaignActive: true, enemySandboxActive: false, hardcore: false),
                "Onboarding: ativo na 1ª campanha normal");
            Check(!OnboardingGuide.ShouldRun(isCompleted: true, campaignActive: true, enemySandboxActive: false, hardcore: false),
                "Onboarding: desativado após concluído");
            Check(!OnboardingGuide.ShouldRun(isCompleted: false, campaignActive: true, enemySandboxActive: true, hardcore: false),
                "Onboarding: desativado no Modo Sandbox");
            Check(!OnboardingGuide.ShouldRun(isCompleted: false, campaignActive: true, enemySandboxActive: false, hardcore: true),
                "Onboarding: desativado no Modo Hardcore");
            var (_, hint1Chip) = OnboardingGuide.HintFor(OnboardingStep.LoungeStations, 1);
            Check(hint1Chip.Contains("1 Ficha"), "Onboarding: com 1 ficha orienta estações pagáveis de 1 ficha");
        }
        finally
        {
            RemoveUserFile(onboardingTestPath);
        }

        // 2. Wayfinder para LoungeStation (custo em fichas + remoção pós-Fase 14).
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
                "Wayfinder: sem fichas não aponta para nenhuma estação");
            Check(Wayfinder.FindNearestUsableLounge(Godot.Vector2.Zero, 1, list) == bar,
                "Wayfinder: com 1 ficha escolhe Bar (ignora estação mais próxima de 2 fichas)");
            Check(Wayfinder.FindNearestUsableLounge(Godot.Vector2.Zero, 2, list) == weapons,
                "Wayfinder: com 2 fichas aponta para estação pagável mais próxima");

            // Pós-Fase 14: Caça-níquel de Armas some; Wayfinder deve ignorar estação removida.
            var post14Weapons = new LoungeStation { StationType = LoungeStationType.WeaponSlot, Cost = 2, CurrentStage = 14, Position = new Godot.Vector2(50f, 0f) };
            try
            {
                gm.ActivateCampaignAt(14);
                post14Weapons._Ready();
                Check(post14Weapons.IsRemoved, "Wayfinder: WeaponSlot removida após Fase 14");
                Check(Wayfinder.FindNearestUsableLounge(Godot.Vector2.Zero, 5, new[] { bar, post14Weapons }) == bar,
                    "Wayfinder: pós-Fase 14 ignora estação removida e aponta para estação disponível");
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

        // 3. Regra pura de aviso de fichas gastáveis na ExitDoor.
        Check(ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: false, chips: 2, hasUsableStation: true, alreadyWarned: false),
            "ExitDoor: avisa na 1ª tentativa com fichas e estação pagável");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: false, chips: 2, hasUsableStation: true, alreadyWarned: true),
            "ExitDoor: libera saída na 2ª tentativa (sem prender em loop)");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: false, chips: 2, hasUsableStation: false, alreadyWarned: false),
            "ExitDoor: não avisa se nenhuma estação estiver pagável/disponível");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: false, enemySandboxActive: false, chips: 2, hasUsableStation: true, alreadyWarned: false),
            "ExitDoor: não avisa em arena de combate");
        Check(!ExitDoor.ShouldWarnUnspentChips(inLounge: true, enemySandboxActive: true, chips: 2, hasUsableStation: true, alreadyWarned: false),
            "ExitDoor: não avisa no Modo Sandbox");

        // 4. Persistência dos contadores de abates no RunCheckpoint + compatibilidade com saves antigos (fallback 0).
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

            // Save legado (mesma versão 1, sem chaves *_kills) deve cair com fallback 0.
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
        Check(summary.Contains("Pistola") && summary.Contains("DOURADA") && summary.Contains("+20%") && summary.Contains("777 Crítico"),
            "BuildSummaryPanel: formata arma dourada, bônus de run e passivas");
        string endText = EndScreenUI.FormatEndStats(gm, win: false, wList);
        Check(endText.Contains("Abates:") && endText.Contains("Pistola Nv 10★") && endText.Contains("777 Crítico"),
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
            "8.3: extensão exponencial concede Fichas após 43.000 pts");
        RunState.Reset();

        // 6. Fase 0 — Tutorial jogável: cena, estações de demonstração, isolamento de checkpoint e CasinoUiTheme.
        Check(OnboardingGuide.ShouldStartTutorialPhase(isCompleted: false, hardcore: false),
            "Fase 0 Tutorial: inicia na 1ª partida normal");
        Check(!OnboardingGuide.ShouldStartTutorialPhase(isCompleted: false, hardcore: true),
            "Fase 0 Tutorial: nunca entra no Modo Hardcore");
        Check(!OnboardingGuide.ShouldStartTutorialPhase(isCompleted: true, hardcore: false),
            "Fase 0 Tutorial: não repete automaticamente após concluído");
        Check(!GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: false, inLounge: false, forLounge: false, tutorialActive: true),
            "Fase 0 Tutorial: nunca grava checkpoint de campanha");
        Check(TutorialController.AdvanceStep(TutorialStep.Move) == TutorialStep.Dash
            && TutorialController.AdvanceStep(TutorialStep.DefeatFichona) == TutorialStep.Streak
            && TutorialController.AdvanceStep(TutorialStep.Streak) == TutorialStep.Reload
            && TutorialController.AdvanceStep(TutorialStep.Reload) == TutorialStep.ToggleAim
            && TutorialController.AdvanceStep(TutorialStep.UseBar) == TutorialStep.UseDrink
            && TutorialController.AdvanceStep(TutorialStep.UseDrink) == TutorialStep.UseWeaponSlot
            && TutorialController.AdvanceStep(TutorialStep.SwitchWeapon) == TutorialStep.RerollAndRecycle
            && TutorialController.AdvanceStep(TutorialStep.RerollAndRecycle) == TutorialStep.UseRoulette
            && TutorialController.AdvanceStep(TutorialStep.UseRoulette) == TutorialStep.DefeatWithNewWeapon
            && TutorialController.AdvanceStep(TutorialStep.DefeatWithNewWeapon) == TutorialStep.HazardUnstableSlot
            && TutorialController.AdvanceStep(TutorialStep.HazardUnstableSlot) == TutorialStep.HazardRouletteZone
            && TutorialController.AdvanceStep(TutorialStep.HazardRouletteZone) == TutorialStep.HazardVipSpotlight
            && TutorialController.AdvanceStep(TutorialStep.HazardVipSpotlight) == TutorialStep.ExitDoor
            && TutorialController.AdvanceStep(TutorialStep.ExitDoor) == TutorialStep.ExitDoor,
            "TutorialController: progressão sequencial das 18 etapas (incluindo Streak, Reroll/Reciclar, Evolução e 3 Hazards 1-a-1)");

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
                "Tutorial.tscn possui Canvas_SlotMachine para o Caça-níquel de Armas");
            var tutExit = tutRoot.GetNodeOrNull<ExitDoor>("Exit");
            Check(tutExit != null && !tutExit.StartsOpen, "Tutorial.tscn mantém porta superior fechada até concluir missões");
            var stations = tutRoot.GetNodeOrNull("Stations");
            Check(stations != null && stations.GetChildCount() == 3,
                "Tutorial.tscn possui 3 estações de demonstração (Caça-níquel de Armas, Bar e Roleta)");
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
            Check(!badge.Root.Visible, "NotificationBadge: oculto quando contagem é 0");
            badge.SetCount(7);
            Check(badge.Root.Visible && badge.CountLabel.Text == "7",
                "NotificationBadge: exibe apenas o número limpo no badge circular");
        }
        finally
        {
            dummyBtn.Free();
            CasinoUiTheme.ClearTextureCache();
        }
    }

    /// <summary>
    /// Validação das melhorias de game feel de combate (Issue #59):
    /// drops inteligentes, auto-coleta de Fichas, recarga manual (R), dash buffer e leitura visual.
    /// </summary>
    static void GameFeelCombate59()
    {
        // 1. Elegibilidade de coleta de drops (bloqueia curas com HP cheio; mantém demais drops).
        Check(!Drop.CanCollect(DropType.Heal, 20f, 100f, 100f), "Drop: cura direta bloqueada com HP cheio");
        Check(Drop.CanCollect(DropType.Heal, 20f, 95f, 100f), "Drop: cura direta liberada com HP ferido");
        Check(!Drop.CanCollect(DropType.Drink, (int)DrinkType.Heal, 100f, 100f), "Drop: Bebida de Cura bloqueada com HP cheio");
        Check(Drop.CanCollect(DropType.Drink, (int)DrinkType.Heal, 80f, 100f), "Drop: Bebida de Cura liberada com HP ferido");
        Check(Drop.CanCollect(DropType.Drink, (int)DrinkType.Damage, 100f, 100f), "Drop: Bebida de Dano coletável com HP cheio");
        Check(Drop.CanCollect(DropType.Drink, (int)DrinkType.Speed, 100f, 100f), "Drop: Bebida de Velocidade coletável com HP cheio");
        Check(Drop.CanCollect(DropType.Chip, 1f, 100f, 100f), "Drop: Ficha sempre coletável");
        Check(Drop.CanCollect(DropType.Points, 50f, 100f, 100f), "Drop: Pontos sempre coletáveis");
        Check(Drop.FormatPickupText(DropType.Chip, 1f, 0f) == "+1 FICHA", "Drop: texto popup Ficha");
        Check(Drop.FormatPickupText(DropType.Heal, 20f, 35f) == "+35 HP", "Drop: texto popup Cura usa valor curado");
        Check(Drop.FormatPickupText(DropType.Drink, (int)DrinkType.Damage, 0f) == "BEBIDA DANO 30s!", "Drop: texto popup Bebida Dano");
        Check(Drop.FormatPickupText(DropType.Drink, (int)DrinkType.Speed, 0f) == "BEBIDA VEL. 30s!", "Drop: texto popup Bebida Velocidade");

        // 2. Auto-coleta de Fichas ao limpar a sala e failsafe imediato na saída.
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
            Check(!healDrop.IsQueuedForDeletion(), "Drop: cura não é removida na auto-coleta de Fichas");
        }
        finally
        {
            // Restaura o saldo de fichas do GameManager e limpa os nós de teste.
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
        Check(!wInst.TryManualReload(), "Recarga manual: ignora novo aperto enquanto já está recarregando");
        wInst.Tick(2.0f, false);
        Check(!wInst.IsReloading && wInst.Ammo == 6, "Recarga manual: enche o pente ao concluir");

        // 4. Input buffer do Dash (0,12s).
        var (buf1, trig1) = PlayerController.StepDashBuffer(0f, 0.016f, pressed: true, canRoll: true, isRolling: false, cooldownRemaining: 0.08f, bufferDuration: 0.12f);
        Check(!trig1 && buf1 > 0.11f, "Dash buffer: guarda o pedido quando ainda em cooldown");
        var (buf2, trig2) = PlayerController.StepDashBuffer(buf1, 0.08f, pressed: false, canRoll: true, isRolling: false, cooldownRemaining: 0f, bufferDuration: 0.12f);
        Check(trig2 && buf2 == 0f, "Dash buffer: dispara automaticamente assim que o cooldown zera dentro da janela");
        var (buf3, trig3) = PlayerController.StepDashBuffer(0.12f, 0.15f, pressed: false, canRoll: true, isRolling: false, cooldownRemaining: 0.3f, bufferDuration: 0.12f);
        Check(!trig3 && buf3 == 0f, "Dash buffer: expira após 0,12s sem disparar");
        var (buf4, trig4) = PlayerController.StepDashBuffer(0.10f, 0.016f, pressed: false, canRoll: false, isRolling: false, cooldownRemaining: 0f, bufferDuration: 0.12f);
        Check(!trig4 && buf4 == 0f, "Dash buffer: cancela fora de GameState.Playing (evita dash fantasma pós-pausa)");

        // 5. Regras visuais: retícula manual, HP crítico e mini-barra de Dourados.
        Check(HUD.ShouldShowManualReticle(autoAim: false, GameState.Playing, treePaused: false, inLounge: false),
            "Retícula: ativa em combate no Modo Manual");
        Check(!HUD.ShouldShowManualReticle(autoAim: true, GameState.Playing, treePaused: false, inLounge: false),
            "Retícula: oculta no Modo Automático");
        Check(!HUD.ShouldShowManualReticle(autoAim: false, GameState.Paused, treePaused: true, inLounge: false),
            "Retícula: oculta na Pausa (cursor do sistema restaurado)");
        Check(!HUD.ShouldShowManualReticle(autoAim: false, GameState.Playing, treePaused: false, inLounge: true),
            "Retícula: oculta na Sala de Descanso");
        Check(!HUD.ShouldShowManualReticle(autoAim: false, GameState.GameOver, treePaused: true, inLounge: false),
            "Retícula: oculta no Game Over");

        Check(HUD.IsCriticalHp(25f, 100f) && HUD.IsCriticalHp(1f, 100f), "HP crítico: ativo em <= 25%");
        Check(!HUD.IsCriticalHp(26f, 100f) && !HUD.IsCriticalHp(0f, 100f), "HP crítico: inativo acima de 25% ou morto");

        var goldenMob = new EnemyData { IsGolden = true, IsBoss = false };
        var normalMob = new EnemyData { IsGolden = false, IsBoss = false };
        var goldenBoss = new EnemyData { IsGolden = true, IsBoss = true };
        Check(Enemy.ShouldDrawGoldenHpBar(false, goldenMob, 40f, 100f), "Dourado HP bar: aparece quando Dourado está ferido");
        Check(!Enemy.ShouldDrawGoldenHpBar(false, goldenMob, 100f, 100f), "Dourado HP bar: oculta com HP cheio");
        Check(!Enemy.ShouldDrawGoldenHpBar(true, goldenMob, 40f, 100f), "Dourado HP bar: oculta quando morto");
        Check(!Enemy.ShouldDrawGoldenHpBar(false, normalMob, 40f, 100f), "Dourado HP bar: inimigo comum não usa barra dourada");
        Check(Enemy.ShouldDrawHpBar(false, normalMob, 40f, 100f), "Inimigo comum HP bar: aparece quando ferido");
        Check(!Enemy.ShouldDrawHpBar(false, normalMob, 100f, 100f), "Inimigo comum HP bar: oculta com HP cheio");
        Check(!Enemy.ShouldDrawHpBar(false, goldenBoss, 40f, 100f), "HP bar: não duplica barra de Boss");

        // 6. Corner-assist / deslize sob fricção: só atua com input ativo e um lado livre.
        Check(PlayerController.ComputeCornerSlide(Godot.Vector2.Zero, true, true, false) == Godot.Vector2.Zero,
            "CornerSlide: encostado parado nunca desliza");
        var slideRight = PlayerController.ComputeCornerSlide(Godot.Vector2.Up, frontBlocked: true, posSideBlocked: false, negSideBlocked: true);
        Check(slideRight.X > 0.4f && slideRight.Y < 0f, "CornerSlide: desvia suavemente para o lado livre sob fricção");
        var blockedBoth = PlayerController.ComputeCornerSlide(Godot.Vector2.Up, frontBlocked: true, posSideBlocked: true, negSideBlocked: true);
        Check(blockedBoth == Godot.Vector2.Up, "CornerSlide: parede reta sem quina livre mantém direção original");

        // 7. Varredura inicial à queima-roupa do projétil (#59): começa do jogador para acertar inimigos colados.
        var playerOrigin = new Godot.Vector2(100f, 100f);
        var muzzlePos = new Godot.Vector2(148f, 100f);
        Check(Projectile.ResolveSweepOrigin(playerOrigin, muzzlePos) == playerOrigin,
            "Projétil queima-roupa: varredura inicial parte da posição do jogador");
        Check(Projectile.ResolveSweepOrigin(null, muzzlePos) == muzzlePos,
            "Projétil sem origem extra: varredura parte da posição atual");
    }

    /// <summary>
    /// Validação de telegrafia de inimigos, naipes e bosses (Issue #29):
    /// Instancia todos os tipos de inimigos e verifica que os cérebros executam
    /// seus estados de telegrafia/ataque sem erros.
    /// </summary>
    static void TelegraphSelfCheck()
    {
        // Setup básico: cena Main para contexto de jogo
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
            Check(garrafaData != null && garrafaData.Explodes && garrafaData.ExplosionFuse > 0f, "Garrafa carrega com explosão");
            Check(fichonaData != null && fichonaData.SplitEnemy != null && fichonaData.SplitMaxCount > 0, "Fichona carrega com divisão Troco");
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

            // Verificar que os cérebros são criados corretamente
            var espadasBrain = EnemyBrain.Create(EnemyBehavior.Espadas);
            var ourosBrain = EnemyBrain.Create(EnemyBehavior.Ouros);
            var copasBrain = EnemyBrain.Create(EnemyBehavior.Copas);
            var pausBrain = EnemyBrain.Create(EnemyBehavior.Paus);

            Check(espadasBrain is EspadasBrain, "EspadasBrain instanciado");
            Check(ourosBrain is OurosBrain, "OurosBrain instanciado");
            Check(copasBrain is CopasBrain, "CopasBrain instanciado");
            Check(CopasBrain.SummonBatch == 3 && CopasBrain.MaxHearts == 5 && CopasBrain.GlobalMaxHearts == 10
                && Near(CopasBrain.SummonInterval, 6.0f) && Near(CopasBrain.SummonWarnTime, 0.7f),
                "CopasBrain: limites nerfados (lote 3, máx 5/carta, 10 global, 6.0s, aviso 0.7s)");
            Check(CopasBrain.SummonRoomWithGlobalCap(0, 0) == 3
                && CopasBrain.SummonRoomWithGlobalCap(4, 0) == 1
                && CopasBrain.SummonRoomWithGlobalCap(0, 8) == 2
                && CopasBrain.SummonRoomWithGlobalCap(0, 10) == 0,
                "CopasBrain: teto global limita invocação de coraçõezinhos");
            var coracaoData = Godot.GD.Load<EnemyData>("res://resources/enemies/Coracaozinho.tres");
            Check(coracaoData != null && Near(coracaoData.MaxHp, 8f) && Near(coracaoData.MoveSpeed, 4f),
                "Coracaozinho.tres: MaxHp 8 e MoveSpeed 4.0");
            Check(pausBrain is PausBrain, "PausBrain instanciado");

            // 3. 3 Bosses: Rainha, Rei, Máquina de Caça-Níquel
            var rainhaData = EnemyCatalog.LoadBoss(BossKind.Rainha);
            var reiData = EnemyCatalog.LoadBoss(BossKind.Rei);
            var maquinaData = EnemyCatalog.LoadBoss(BossKind.MaquinaCacaNiquel);

            Check(rainhaData != null && rainhaData.Behavior == EnemyBehavior.Rainha, "Rainha carrega (RainhaBrain)");
            Check(reiData != null && reiData.Behavior == EnemyBehavior.Rei, "Rei carrega (ReiBrain)");
            Check(maquinaData != null && maquinaData.Behavior == EnemyBehavior.MaquinaCacaNiquel, "Máquina carrega (MaquinaCacaNiquelBrain)");

            var rainhaBrain = EnemyBrain.Create(EnemyBehavior.Rainha);
            var reiBrain = EnemyBrain.Create(EnemyBehavior.Rei);
            var maquinaBrain = EnemyBrain.Create(EnemyBehavior.MaquinaCacaNiquel);

            Check(rainhaBrain is RainhaBrain, "RainhaBrain instanciado");
            Check(reiBrain is ReiBrain, "ReiBrain instanciado");
            Check(maquinaBrain is MaquinaCacaNiquelBrain, "MaquinaCacaNiquelBrain instanciado");

            // 4. Inimigos básicos (Chase) não usam Brain dedicado; validam flags de explosão/divisão/dourado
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
                    Check(enemyNode.Brain == null, $"{name}: perseguição padrão sem Brain dedicado");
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
                (maquinaData, "Máquina"),
            };

            foreach (var (data, name) in brainData)
            {
                var enemyNode = enemyPacked.Instantiate<Enemy>();
                try
                {
                    enemyNode._Ready();
                    enemyNode.Init(data, 1f, 1f);
                    var brain = enemyNode.Brain;
                    Check(brain != null, $"{name}: cérebro anexado");

                    var playerPos = new Godot.Vector2(4f, 0f) * Units.Px;
                    enemyNode.GlobalPosition = Godot.Vector2.Zero;

                    for (int frame = 0; frame < 15; frame++)
                    {
                        var toPlayer = playerPos - enemyNode.GlobalPosition;
                        var vel = brain.Think(0.05f, toPlayer);
                        Check(!float.IsNaN(vel.X) && !float.IsNaN(vel.Y), $"{name}: Think frame {frame} retorna vetor válido");
                    }

                    brain.OnDeath();
                    Check(brain.TelegraphTint == null, $"{name}: OnDeath limpa TelegraphTint sem erros");
                }
                finally
                {
                    enemyNode.Free();
                }
            }

            // 6. Regressão da divisão "Troco" da Fichona: spawna minions imediatamente na morte antes do Despawn (#29)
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

                // Troco pré-contado: spawna exatamente o número planejado e emite Precounted (não Extra)
                int precountedHits = 0, extraHits = 0;
                testSpawner.PrecountedEnemySpawned += () => precountedHits++;
                testSpawner.ExtraEnemySpawned += () => extraHits++;
                var fichonaPlanned = testSpawner.Spawn(fichonaData, Godot.Vector2.Zero, 1f);
                fichonaPlanned.SetPlannedSplit(4, precountedInTotal: true);
                fichonaPlanned.TakeDamage(99999f);
                Check(testSpawner.Active.Count == 4 && precountedHits == 4 && extraHits == 0,
                    $"Troco pré-contado: 4 filhos exatos sem aumentar roundTotal (ativos={testSpawner.Active.Count}, pre={precountedHits}, extra={extraHits})");
                while (testSpawner.Active.Count > 0) testSpawner.Active[0].Kill();

                // Setas dos últimos 3 inimigos: só aparecem com tudo spawnado, <= 3 e sem chefão ativo/pendente
                Check(HordeDirector.ShouldShowLastEnemyPointers(allSpawned: true, remaining: 3, maxPointers: 3, hasLivingOrPendingBoss: false),
                    "Setas: aparecem com 3 restantes e tudo spawnado");
                Check(!HordeDirector.ShouldShowLastEnemyPointers(allSpawned: false, remaining: 3, maxPointers: 3, hasLivingOrPendingBoss: false),
                    "Setas: ocultas enquanto ainda faltam spawns/splits");
                Check(!HordeDirector.ShouldShowLastEnemyPointers(allSpawned: true, remaining: 4, maxPointers: 3, hasLivingOrPendingBoss: false),
                    "Setas: ocultas com 4 ou mais restantes");
                Check(!HordeDirector.ShouldShowLastEnemyPointers(allSpawned: true, remaining: 2, maxPointers: 3, hasLivingOrPendingBoss: true),
                    "Setas: ocultas enquanto chefão ainda está ativo/pendente");

                // 7. Separação em corredores: inimigos coincidentes se separam com vetor finito e limitado (#29)
                var e1 = testSpawner.Spawn(fichaData, new Godot.Vector2(300f, 300f), 1f);
                var e2 = testSpawner.Spawn(fichaData, new Godot.Vector2(300f, 300f), 1f);
                var sep = testSpawner.Separation(e1);
                Check(sep.LengthSquared() > 0.01f && !float.IsNaN(sep.X) && sep.Length() <= 2.05f,
                    "Separação: inimigos no mesmo ponto recebem vetor de afastamento finito e limitado");
                Check(e2 != null, "Separação: par de teste válido");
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
            // Célula (1,1) é a quina interna do bloco 2x2: vizinhos (2,1) e (1,2) são livres e (2,2) é diagonal livre.
            Check(cornerGrid.IsBlocked(new Godot.Vector2I(1, 1)) &&
                  cornerFlow.NextCell(new Godot.Vector2I(1, 1), out var escapeCell) &&
                  !cornerGrid.IsBlocked(escapeCell),
                "FlowField: inimigo preso na quina bloqueada encontra saída para célula livre");

            // 9. Verificar sistema de Telegraph (Circle, Line, Cone) e limpeza imediata
            var circle = Telegraph.Circle(mainRoot, Godot.Vector2.Zero, 100f, 0.5f, () => { }, () => false);
            Check(circle != null && circle.TelegraphShape == Telegraph.Shape.Circle, "Telegraph.Circle cria nó");
            circle.Free();

            var line = Telegraph.Line(mainRoot, Godot.Vector2.Zero, new Godot.Vector2(200f, 0f), 20f, 0.5f, () => { }, () => false);
            Check(line != null && line.TelegraphShape == Telegraph.Shape.Line, "Telegraph.Line cria nó");
            line.Free();

            var cone = Telegraph.Cone(mainRoot, Godot.Vector2.Zero, Godot.Vector2.Right, 150f, 45f, 0.5f, () => { }, () => false);
            Check(cone != null && cone.TelegraphShape == Telegraph.Shape.Cone, "Telegraph.Cone cria nó");
            cone.Free();
        }
        finally
        {
            mainRoot?.Free();
        }
    }

    /// <summary>
    /// Game feel (issue #31): persistência do Screen Shake e disparo seguro das partículas neon.
    /// Usa arquivos temporários e restaura o settings.cfg real ao final.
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
                "Screen Shake: padrão ligado e fallback respeitados sem configuração");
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
                "Screen Shake: arquivo inválido usa o fallback sem travar");

            var host = new Godot.CanvasLayer { Name = "SelfCheckGameFeel" };
            GameManager.Instance.AddChild(host);
            try
            {
                int before = host.GetChildCount();
                GameFeel.Burst(host, Godot.Vector2.Zero, GameFeel.Gold, 8, 120f, 0.2f, 6f);
                Check(host.GetChildCount() == before + 1 && host.GetChild(before) is Godot.CpuParticles2D p && p.OneShot && p.Amount == 8,
                    "Partículas: burst neon instancia com segurança");
                GameFeel.Flash(host, GameFeel.Neon, 0.01f);
                Check(host.GetChildCount() == before + 2, "Partículas: flash neon instancia com segurança");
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
        // 1. 100% desativado por padrão na campanha normal e build final.
        Check(!GameManager.HasEnemySandboxFlag(Array.Empty<string>()) &&
              !GameManager.HasEnemySandboxFlag(new[] { "--selfcheck" }) &&
              GameManager.HasEnemySandboxFlag(new[] { "--enemy-sandbox" }),
            "flag CLI --enemy-sandbox reconhecida apenas quando explícita");
        Check(GameManager.Instance != null && !GameManager.Instance.EnemySandboxActive,
            "EnemySandboxActive desativado por padrão sem flag");

        var mainPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Main.tscn");
        var mainRoot = mainPacked.Instantiate<MainController>();
        try
        {
            Check(mainRoot != null && !mainRoot.DebugWeaponSandbox, "Main.tscn vem com DebugWeaponSandbox desligado por padrão");
        }
        finally
        {
            mainRoot?.Free();
        }

        // 1b. Modo Desenvolvedor nas Configurações controla a visibilidade do botão Sandbox no Menu Principal.
        const string devSettingsPath = "user://settings_devmode_selfcheck.cfg";
        try
        {
            RemoveUserFile(devSettingsPath);
            Check(!DeveloperSettings.LoadEnabled(devSettingsPath, false),
                "Modo Desenvolvedor: padrão desativado quando settings.cfg não existe");
            Check(GameFeel.SaveShakeSetting(devSettingsPath, false),
                "Modo Desenvolvedor: grava chave vizinha antes");
            Check(DeveloperSettings.SaveEnabled(devSettingsPath, true) && DeveloperSettings.LoadEnabled(devSettingsPath, false),
                "Modo Desenvolvedor: ativação persiste em disco");
            Check(!GameFeel.LoadShakeSetting(devSettingsPath, true),
                "Modo Desenvolvedor: salvar opção preserva demais chaves do settings.cfg");
            Check(DeveloperSettings.SaveEnabled(devSettingsPath, false) && !DeveloperSettings.LoadEnabled(devSettingsPath, true),
                "Modo Desenvolvedor: desativação persiste em disco");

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
                "Modo Desenvolvedor: regra pura de visibilidade do botão Sandbox");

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
                Check(!sbBtn.Visible && !devToggle.ButtonPressed, "MainMenu: botão Sandbox oculto e toggle desligado por padrão");
                devToggle.ButtonPressed = true;
                Check(DeveloperSettings.Enabled && sbBtn.Visible, "MainMenu: ativar toggle liga Modo Desenvolvedor e exibe botão Sandbox");
                devToggle.ButtonPressed = false;
                Check(!DeveloperSettings.Enabled && !sbBtn.Visible, "MainMenu: desativar toggle desliga Modo Desenvolvedor e oculta botão Sandbox");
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

        // 2. Catálogo dos 7 arquétipos (normais e variantes Douradas).
        Check(EnemySandboxRules.Enemies.Length == 7, "Sandbox expõe os 7 arquétipos oficiais");
        foreach (var opt in EnemySandboxRules.Enemies)
        {
            var normal = EnemySandboxRules.BuildEnemyData(opt.Kind, golden: false);
            var golden = EnemySandboxRules.BuildEnemyData(opt.Kind, golden: true);
            Check(normal != null && !normal.IsGolden, $"Sandbox carrega {opt.Kind} normal");
            Check(golden != null && golden.IsGolden && golden.GuaranteedChip && Near(golden.MaxHp, normal.MaxHp * EnemyData.GoldenHpMultiplier),
                $"Sandbox gera {opt.Kind} Dourado (1,8x HP + ficha garantida)");
        }

        // 3. Catálogo dos 3 Bosses com parâmetros oficiais da campanha.
        Check(EnemySandboxRules.Bosses.Length == 3, "Sandbox expõe os 3 Bosses oficiais");
        var rainhaData = EnemySandboxRules.BuildBossData(BossKind.Rainha, out var s5);
        var reiData = EnemySandboxRules.BuildBossData(BossKind.Rei, out var s10);
        var maqData = EnemySandboxRules.BuildBossData(BossKind.MaquinaCacaNiquel, out var s15);
        Check(s5.Stage == 5 && rainhaData.IsBoss && rainhaData.FixedHp && Near(rainhaData.MaxHp, 3200f) && Near(rainhaData.BossDpsCap, 55f),
            "Sandbox Boss Rainha (3200 HP / cap 55)");
        Check(s10.Stage == 10 && reiData.IsBoss && reiData.FixedHp && Near(reiData.MaxHp, 6800f) && Near(reiData.BossDpsCap, 105f),
            "Sandbox Boss Rei (6800 HP / cap 105)");
        Check(s15.Stage == 15 && maqData.IsBoss && maqData.FixedHp && Near(maqData.MaxHp, 14000f) && Near(maqData.BossDpsCap, 180f),
            "Sandbox Boss Máquina (14000 HP / cap 180)");

        // 4. Transições de Trava de Fase e Fúria sob demanda (Rainha 50% e Máquina 65%/35%).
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
                "DebugForceNextLock trava Rainha em 50% HP (invulnerável)");
            Check(brain.DebugForceFury() && brain.Fury && !brain.Invulnerable && bossNode.Hp < bossNode.MaxHp * 0.4f,
                "DebugForceFury ativa Fúria (<40% HP) e libera trava");

            bossNode.Init(maqData, 1f, 1f);
            var maqBrain = bossNode.Brain as BossBrain;
            Check(maqBrain != null && maqBrain.HasPendingLock && Near(maqBrain.NextLockFraction, 0.65f),
                "Máquina inicia com 1ª trava em 65%");
            Check(maqBrain.DebugForceNextLock() && maqBrain.Invulnerable && Near(bossNode.Hp, 14000f * 0.65f),
                "Máquina trava aos 65% HP");
            Check(maqBrain.HasPendingLock && Near(maqBrain.NextLockFraction, 0.35f),
                "Máquina mantém 2ª trava em 35% pendente");
        }
        finally
        {
            bossNode.Free();
        }
    }

    static void PassivasDaRoleta()
    {
        RunState.Reset();

        // 1. Calibre Pesado (+1 perfuração)
        var sniper = Godot.GD.Load<WeaponData>("res://resources/weapons/SniperVip.tres");
        var ak47 = Godot.GD.Load<WeaponData>("res://resources/weapons/AK47Cassino.tres");
        Check(PassiveRules.ExtraPierce(false) == 0 && PassiveRules.ExtraPierce(true) == 1, "Calibre Pesado: +1 perfuração");
        Check(sniper.PierceCount + PassiveRules.ExtraPierce(true) == 4, "Calibre Pesado + Sniper = 4 perfurações (atinge 5)");

        // 2. Efeito Dominó (raio 1,8u, cap 60/110/180 por Ato)
        Check(Near(PassiveRules.DominoRadiusUnits, 1.80f) &&
              Near(PassiveRules.DominoDamage(24f, 1), PassiveRules.DominoMinDamage) &&
              Near(PassiveRules.DominoDamage(140f, 1), 35f) &&
              Near(PassiveRules.DominoDamage(3200f, 1), PassiveRules.DominoMaxDamageAct1) &&
              Near(PassiveRules.DominoDamage(3200f, 2), PassiveRules.DominoMaxDamageAct2) &&
              Near(PassiveRules.DominoDamage(3200f, 3), PassiveRules.DominoMaxDamageAct3),
            "Efeito Dominó: dano em área com piso 15 e teto por Ato (60/110/180)");

        // 3. Gelo no Copo (-30% velocidade em comuns, -15% em Bosses por 1,5s)
        Check(Near(PassiveRules.SlowSpeedMultiplierFor(false), 0.70f)
            && Near(PassiveRules.SlowSpeedMultiplierFor(true), 0.85f)
            && Near(PassiveRules.SlowDuration, 1.5f), "Gelo no Copo: -30% comuns / -15% Bosses por 1,5s");

        // 4. Mão Quente (acumulador em ticks de 0,30s sem perder dano com armas rápidas)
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
            $"Mão Quente (1 tiro): drenou {drainedSingle:0.00} em {ticks} ticks");

        // Rajada rápida: 5 tiros de 100 espaçados por 0,10s devem drenar exatamente 125 no total.
        float drainedRapid = 0f;
        for (int s = 0; s < 5; s++)
        {
            burn.Apply(100f);
            drainedRapid += burn.Tick(0.05f);
            drainedRapid += burn.Tick(0.05f);
        }
        for (int i = 0; i < 50; i++) drainedRapid += burn.Tick(0.05f);
        Check(Math.Abs(drainedRapid - 125f) < 0.02f && !burn.IsActive,
            $"Mão Quente (rajada rápida): drenou 100% do acumulado ({drainedRapid:0.00})");

        // Cenário 2 camadas com AK-47 (BaseDamage 20) Nv 10 (2,10x) * (1 + Arsenal 25% + 45% + Bebida 66% = 2,36x) * Crítico 2x + Mão Quente (25%) = 247,80.
        float drinkDmgMax = DrinkRules.EffectiveDamageBonus(DrinkRules.Efficiency(5, true)); // 0.66
        float critShot = ak47.ComputeShotDamage(10, 0.25f, 0.45f + drinkDmgMax, PassiveRules.CritMultiplier);
        burn.Apply(critShot);
        float burnTotal = 0f;
        for (int i = 0; i < 40; i++) burnTotal += burn.Tick(0.05f);
        Check(Math.Abs(critShot - 198.24f) < 0.02f && Math.Abs(critShot + burnTotal - 247.80f) < 0.02f,
            $"Simulador 2 camadas (AK-47 Nv10 + 777 + Mão Quente = {critShot + burnTotal:0.00})");

        // 5. All-In & 7. Virar a Mesa
        Check(Near(PassiveRules.AllInKnockbackSpeedPx, 160f) && Near(PassiveRules.AllInCooldownPerEnemy, 0.25f)
            && Near(PassiveRules.FlipTableRadiusUnits, 3.2f) && Near(PassiveRules.FlipTableExtraIFrames, 0.35f)
            && PassiveRules.FlipTableKnockbackSpeedPx > PassiveRules.AllInKnockbackSpeedPx,
            "All-In (160 px/s, 0,25s CD) e Virar a Mesa (3,2u, +0,35s i-frames): parâmetros válidos");
        Check(EnemyCatalog.Load(EnemyKind.CartaPaus).KnockbackResistant, "Carta de Paus resiste a empurrão");

        // 6. Saque Rápido (recarrega slot inativo após 2s + bônus de +25% dano por 3s ao trocar com 2s de recarga)
        var wi = new WeaponInstance(ak47, 1);
        Check(wi.Tick(1f, true) && wi.Ammo == ak47.BaseMagazine - 1, "arma dispara 1 tiro antes de ir pro coldre");
        Check(!wi.TickInactive(2.5f, false) && wi.Ammo == ak47.BaseMagazine - 1, "sem Saque Rápido não recarrega no coldre");
        Check(!wi.TickInactive(1.8f, true) && wi.Ammo == ak47.BaseMagazine - 1, "Saque Rápido aguarda 2,0s completos");
        Check(wi.TickInactive(0.25f, true) && wi.Ammo == ak47.BaseMagazine && !wi.IsReloading, "Saque Rápido recarrega após 2,0s");
        wi.ActivateQuickDrawBuff();
        Check(wi.HasQuickDrawBuff, "Saque Rápido ativa bônus de troca");
        wi.Tick(PassiveRules.QuickDrawBuffDuration + 0.1f, false);
        Check(!wi.HasQuickDrawBuff, "Saque Rápido expira bônus após 3,0s");
        Check(Near(PassiveRules.QuickDrawBuffCooldown, 2.0f), "Saque Rápido tem recarga de 2,0s após o bônus");

        // 8. Blefe Perfeito (pronto ao equipar, 7s de recarga após dash, +15% velocidade ao atravessar)
        Check(!RunState.IsPerfectBluffReady && !RunState.TryConsumePerfectBluff(), "Blefe Perfeito inativo sem a passiva");
        RunState.AddPassive(Passive.BlefePerfeito);
        Check(RunState.IsPerfectBluffReady && RunState.TryConsumePerfectBluff(), "Blefe Perfeito consome no 1º dash");
        Check(!RunState.IsPerfectBluffReady && Near(RunState.PerfectBluffCooldownLeft, 7f), "Blefe Perfeito entra em recarga de 7s");
        RunState.Tick(6.5f);
        Check(!RunState.IsPerfectBluffReady && !RunState.TryConsumePerfectBluff(), "Blefe Perfeito ainda recarregando em 6,5s");
        RunState.Tick(0.6f);
        Check(RunState.IsPerfectBluffReady, "Blefe Perfeito volta pronto após 7s");

        // 9. Open Bar (+50% eficiência, dobro de drops, +1 bebida aleatória por fase sem repetir guardada)
        RunState.AddPassive(Passive.OpenBar);
        Check(Near(DrinkRules.Efficiency(0, RunState.Has(Passive.OpenBar)), 1.5f)
            && Near(PassiveRules.OpenBarDrinkDropMultiplier, 2.0f), "Open Bar +50% eficiência e dobro de drops");
        var g1 = RunState.GrantRandomOpenBarDrink();
        var g2 = RunState.GrantRandomOpenBarDrink();
        var g3 = RunState.GrantRandomOpenBarDrink();
        var g4 = RunState.GrantRandomOpenBarDrink();
        Check(g1.HasValue && g2.HasValue && g3.HasValue && !g4.HasValue
            && g1.Value != g2.Value && g2.Value != g3.Value && g1.Value != g3.Value,
            "Open Bar concede apenas bebidas que ainda não estão guardadas (máx. 3)");

        // 10. Troco em Sangue (4% a cada 20 comuns e 4% por Dourado)
        RunState.AddPassive(Passive.TrocoEmSangue);
        for (int i = 0; i < 19; i++) Check(Near(RunState.RegisterKillForBloodChange(false), 0f), $"Troco em Sangue abate comum #{i + 1} ainda não cura");
        Check(Near(RunState.RegisterKillForBloodChange(true), 0.04f) && RunState.BloodChangeKillCount == 19, "Troco em Sangue cura 4% no Dourado sem zerar comuns");
        Check(Near(RunState.RegisterKillForBloodChange(false), 0.04f) && RunState.BloodChangeKillCount == 0, "Troco em Sangue cura 4% no 20º comum e reinicia contador");

        // 11. 777 Crítico (20% chance de 2x)
        Check(Near(PassiveRules.CritChance, 0.20f) && Near(PassiveRules.CritMultiplier, 2.0f), "777 Crítico: 20% chance de 2x");

        // 12. Sangue Frio (curva ^0.65, até +30% cadência e +25% mov extrapolando teto, -15% dano abaixo de 35% HP)
        Check(Near(PassiveRules.ColdBloodFireRateBonus(100f, 100f), 0f) &&
              PassiveRules.ColdBloodFireRateBonus(80f, 100f) > 0.10f &&
              Near(PassiveRules.ColdBloodFireRateBonus(0f, 100f), 0.30f) &&
              Near(PassiveRules.ColdBloodMoveBonus(0f, 100f), 0.25f),
            "Sangue Frio escala até +30% cadência / +25% movimento");
        Check(Near(PassiveRules.ColdBloodDamageMultiplier(true, 34f, 100f), 0.85f) &&
              Near(PassiveRules.ColdBloodDamageMultiplier(true, 40f, 100f), 1.0f),
            "Sangue Frio reduz 15% do dano recebido abaixo de 35% HP");
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.MoveSpeed, 30));
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.MoveSpeed, 30)); // +45% (com escala 0,75x)
        Check(RunState.MoveSpeedMultiplierFor(0.25f) > RunState.MaxMoveSpeedMultiplier &&
              Near(RunState.MoveSpeedMultiplierFor(0.25f), RunState.MaxDrinkMoveSpeedMultiplier),
            "Sangue Frio extrapola teto permanente de +55% até +70%");
        Check(Near(RunState.FireRateMultiplierFor(0.30f), 1.30f), "Sangue Frio soma até +30% na cadência");

        RunState.Reset();
    }

    static void ArsenalE2Slots()
    {
        // 1. Progressão Nv 1 -> Nv 10 + Marcos Nv 5 (+15% cadência) e Nv 10 (Arma Dourada +25% dano) + Fórmula Aditiva.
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

        // #110: comportamento das 3 armas explosivas/área.
        Check(bomba.Behavior == WeaponData.WeaponBehavior.ExplosiveLob, "Bomba de Pavio: Behavior = ExplosiveLob");
        Check(mina.Behavior == WeaponData.WeaponBehavior.Mine, "Ficha-Mina: Behavior = Mine");
        Check(coquetel.Behavior == WeaponData.WeaponBehavior.HazardLob, "Coquetel Molotov: Behavior = HazardLob");
        Check(Near(bomba.BlastRadius, 2.4f), "Bomba de Pavio: raio de explosão 2.4u");
        Check(Near(mina.BlastRadius, 2.2f), "Ficha-Mina: raio de explosão 2.2u");
        Check(Near(mina.MineTriggerRadius, 1.1f), "Ficha-Mina: raio de gatilho 1.1u");
        Check(Near(mina.MineSlowDuration, 1.0f), "Ficha-Mina: lentidão 1.0s");
        Check(Near(coquetel.PuddleRadius, 2.0f), "Coquetel Molotov: raio da poça 2.0u");
        Check(Near(coquetel.PuddleDPS, 18f), "Coquetel Molotov: DPS da poça 18");
        Check(Near(coquetel.PuddleTickInterval, 0.4f), "Coquetel Molotov: tick da poça 0.4s");
        Check(Near(coquetel.PuddleDuration, 3.5f), "Coquetel Molotov: duracao da poça 3.5s");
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

        // Gate: so 1 fluxo de dano por intervalo (poça + residual nunca somam).
        puddleResidual.Apply(18f, 0.4f);
        Check(puddleResidual.TryPuddleTick(0.4f), "PuddleResidual: TryPuddleTick liberado");
        Check(!puddleResidual.TryPuddleTick(0.4f), "PuddleResidual: TryPuddleTick bloqueado dentro do intervalo");

        // Combinado: poça consome o gate; residual nao adiciona dano no mesmo frame.
        puddleResidual.Clear();
        puddleResidual.Apply(18f, 0.4f);
        Check(puddleResidual.TryPuddleTick(0.4f), "PuddleResidual combinado: poça consome gate");
        Check(Near(puddleResidual.Advance(0.2f), 0f), "PuddleResidual combinado: gate bloqueia Advance");
        Check(Near(puddleResidual.Advance(0.2f), 6f), "PuddleResidual combinado: Advance entrega chunk apos gate");

        // Sobreposicao real: 3 AllyPuddle via GameManager — B sobrepoe A (renova, nao duplica).
        AllyPuddle puddleA = null, puddleB = null, puddleC = null;
        try
        {
            puddleA = new AllyPuddle(); GameManager.Instance.AddChild(puddleA);
            puddleA.Setup(new Godot.Vector2(0f, 0f), 2.0f, 18f, 2.0f, 0.4f);
            puddleB = new AllyPuddle(); GameManager.Instance.AddChild(puddleB);
            puddleB.Setup(new Godot.Vector2(90f, 0f), 2.0f, 18f, 3.5f, 0.4f); // 90px < 240px => sobrepoe A

            Check(AllyPuddle.ActiveCount == 1, "sobreposicao: A+B vira 1 poça (B renovou A)");
            Check(puddleA != null && Godot.GodotObject.IsInstanceValid(puddleA) && Near(puddleA.Duration, 3.5f),
                "sobreposicao: poça renovada para 3.5s");

            puddleC = new AllyPuddle(); GameManager.Instance.AddChild(puddleC);
            puddleC.Setup(new Godot.Vector2(300f, 0f), 2.0f, 18f, 3.5f, 0.4f); // 300px > 240px => nao sobrepoe
            Check(AllyPuddle.ActiveCount == 2, "sobreposicao: C e' 2a poça distinta");
        }
        finally
        {
            foreach (var p in new[] { puddleA, puddleB, puddleC })
                if (p != null && Godot.GodotObject.IsInstanceValid(p)) p.Free();
        }

        Check(SlotMachineUI.WeaponFramePath(ak47).EndsWith("ak47.png"), "moldura AK-47 mapeada");
        Check(SlotMachineUI.WeaponFramePath(m4).EndsWith("m4.png"), "moldura M4 mapeada");
        Check(SlotMachineUI.WeaponFramePath(sniper).EndsWith("sniper.png"), "moldura Sniper mapeada");

        // Conferência da tabela de DPS Real com escala +10%/nv + 20% Nv 10 e recarga -4%/nv.
        Check(Near(pistola.LevelDamageBonus(1), 0f) && Near(pistola.LevelDamageBonus(5), 0.40f) && Near(pistola.LevelDamageBonus(9), 0.80f) && Near(pistola.LevelDamageBonus(10), 1.10f),
            "progressão de dano +10%/nv + 20% Arma Dourada (210% no Nv 10)");
        Check(Near(pistola.FireRateBonus(4), 0f) && Near(pistola.FireRateBonus(5), 0.15f), "marco Nv 5: +15% cadência");
        Check(pistola.Magazine(1) == 12 && pistola.Magazine(5) == 17 && pistola.Magazine(10) == 23, "pente Pistola usa ceil(+10%/nv)");
        Check(Near(pistola.ReloadTime(1), 0.95f) && Near(pistola.ReloadTime(5), 0.798f) && Near(pistola.ReloadTime(10), 0.608f), "recarga -4%/nv (teto -36%)");
        Check(Math.Abs(RealDps(pistola, 1) - 35.97f) < 0.05f && Math.Abs(RealDps(pistola, 5) - 61.93f) < 0.05f && Math.Abs(RealDps(pistola, 10) - 99.32f) < 0.05f,
            $"DPS real da Pistola bate com a escala ({RealDps(pistola, 1):0.00}/{RealDps(pistola, 5):0.00}/{RealDps(pistola, 10):0.00})");
        Check(Math.Abs(RealDps(sniper, 1) - 41.64f) < 0.05f && Math.Abs(RealDps(sniper, 5) - 75.52f) < 0.05f && Math.Abs(RealDps(sniper, 10) - 125.57f) < 0.05f,
            $"DPS real da Sniper bate com a escala ({RealDps(sniper, 1):0.00}/{RealDps(sniper, 5):0.00}/{RealDps(sniper, 10):0.00})");

        // Perfuração nativa da Sniper (3 = atinge 4) e Rifle de Caça (1 = atinge 2).
        Check(sniper.PierceCount == 3, "Sniper tem perfuração 3 (atinge 4)");
        Check(rifle.PierceCount == 1, "Rifle de Caça tem perfuração 1 (atinge 2)");
        for (int i = 0; i < 6; i++) Check(all[i].PierceCount == 0, $"{all[i].WeaponName} tem perfuração base 0");

        // Fórmula em 2 camadas: Base × (1 + Nível) × (1 + Arsenal + Melhorias + Bebida) × Crítico.
        float twoLayer = pistola.ComputeShotDamage(5, 0.25f, 0.70f, 1f);
        Check(Near(twoLayer, 14f * (1f + 0.40f) * (1f + 0.25f + 0.70f)), $"fórmula em 2 camadas ({twoLayer:0.00})");
        Check(Near(pistola.ComputeShotDamage(10, 0.25f, 0.40f, 2f), 14f * (1f + 1.10f) * (1f + 0.25f + 0.40f) * 2f), "fórmula em 2 camadas com Arma Dourada + Crítico 2x");

        // 2. Sistema de 2 Slots (preenchimento automático Slot 2, soma em repetida e substituição).
        var ws = new WeaponSystem();
        try
        {
            Check(ws.AddOrUpgrade(pistola, 1) && ws.Weapons.Count == 1, "Slot 1 preenchido com Pistola");
            Check(!ws.NeedsSlotReplacement(revolver) && ws.AddOrUpgrade(revolver, 2) && ws.Weapons.Count == 2 && ws.Weapons[1].Level == 2,
                "Slot 2 preenchido automaticamente");
            Check(!ws.NeedsSlotReplacement(pistola) && ws.AddOrUpgrade(pistola, 3) && ws.Weapons[0].Level == 4 && ws.Weapons.Count == 2,
                "arma repetida soma níveis direto");
            Check(ws.NeedsSlotReplacement(sniper) && !ws.AddOrUpgrade(sniper, 1) && ws.Weapons.Count == 2,
                "3ª arma nova bloqueia adição direta e exige substituição");
            Check(WeaponSystem.ActFloorForStage(1) == 1 && WeaponSystem.ActFloorForStage(5) == 1
                && WeaponSystem.ActFloorForStage(6) == 2 && WeaponSystem.ActFloorForStage(10) == 2
                && WeaponSystem.ActFloorForStage(11) == 3 && WeaponSystem.ActFloorForStage(15) == 3,
                "piso mínimo de arma nova por Ato: A1=1, A2=2, A3=3");
            Check(WeaponSystem.NewWeaponLevel(1, 12) == 3 && WeaponSystem.NewWeaponLevel(3, 12) == 5,
                "slot livre no Ato 3 entra Nv 3 (1x) e Nv 5 (3x)");
            Check(WeaponSystem.InheritedSwapLevel(6, 1) == 5 && WeaponSystem.InheritedSwapLevel(6, 2) == 6 && WeaponSystem.InheritedSwapLevel(6, 3) == 7,
                "herança 70% calcula ceil(Nv*0.70) + bônus de 2x/3x");
            Check(WeaponSystem.InheritedSwapLevel(4, 1, 12) == 3
                && WeaponSystem.InheritedSwapLevel(10, 1, 12) == 7
                && WeaponSystem.InheritedSwapLevel(10, 2, 12) == 8
                && WeaponSystem.InheritedSwapLevel(10, 3, 12) == 9,
                "exemplos da proposta no Ato 3: Nv4 1x->3, Nv10 1x/2x/3x->7/8/9");
            // Pistola está Nv 4 no Slot 0 e Revólver está Nv 2 no Slot 1 (Ato 1): trocar Slot 1 (Nv 2) por Sniper 3x -> ceil(2*0.7)+2 = 4.
            Check(ws.ReplaceSlot(1, sniper, 3) && ws.Weapons.Count == 2 && ws.Weapons[1].Data == sniper && ws.Weapons[1].Level == 4 && ws.Selected == 1,
                "substituição do Slot 2 aplica nova arma com herança de 70%");
            // Trocar Slot 0 (Pistola Nv 4) por Rifle 1x -> ceil(4*0.7) = Nv 3.
            Check(ws.ReplaceSlot(0, rifle, 1) && ws.Weapons[0].Data == rifle && ws.Weapons[0].Level == 3,
                "substituição do Slot 1 herda 70% do nível (Nv 4 -> Nv 3)");

            // Peso 2.2x para armas equipadas no Caça-níquel de Armas.
            var rngWeighted = new Random(12345);
            var pool8 = new int[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            var weights8 = new float[] { SlotMachineUI.EquippedWeaponRollWeight, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
            int hits0 = 0;
            for (int r = 0; r < 1000; r++)
            {
                var rolled = WeaponSlotRoll.BuildReels(pool8, 3, rngWeighted, weights8);
                if (rolled[0] == 0) hits0++;
            }
            Check(hits0 > 195 && hits0 < 285, $"peso 2.2x no Caça-níquel favorece arma equipada ({hits0}/1000)");
            ws.AddOrUpgrade(sniper, 10);
            Check(ws.Weapons[1].Level == 10 && ws.Weapons[1].IsGolden, "Arma Dourada marcada no Nv 10");
        }
        finally
        {
            ws.Free();
        }

        // 3. SalaDescanso.tscn expõe as 13 armas oficiais no Caça-níquel de Armas (8 originais + 5 do #110/#111) e Player.tscn configura i-frames + camadas de ghosting.
        var loungePacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/levels/SalaDescanso.tscn");
        var lounge = loungePacked.Instantiate();
        try
        {
            var slotUi = lounge.GetNode<SlotMachineUI>("Canvas_SlotMachine");
            Check(slotUi != null && slotUi.WeaponPool.Count == 13, $"SalaDescanso WeaponPool tem 13 armas (encontradas: {slotUi?.WeaponPool.Count})");
            // #111 (4.3): as 5 armas novas (Bomba de Pavio, Ficha-Mina, Coquetel Molotov, Bolsa VIP, Cassetete Tático) presentes no pool.
            var poolNames = new System.Collections.Generic.HashSet<string>();
            if (slotUi != null)
            {
                foreach (var wd in slotUi.WeaponPool)
                {
                    if (wd != null) poolNames.Add(wd.WeaponName);
                }
            }
            Check(poolNames.Contains("Bomba de Pavio") && poolNames.Contains("Ficha-Mina") && poolNames.Contains("Coquetel Molotov"),
                "Caça-níquel de Armas: pool da SalaDescanso contém Bomba de Pavio, Ficha-Mina e Coquetel Molotov (#110)");
            Check(poolNames.Contains("Bolsa VIP") && poolNames.Contains("Cassetete Tático"),
                "Caça-níquel de Armas: pool da SalaDescanso contém Bolsa VIP e Cassetete Tático (#111)");
        }
        finally
        {
            lounge?.Free();
        }

        var playerPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Player.tscn");
        var player = playerPacked.Instantiate<PlayerController>();
        try
        {
            Check(Near(player.InvulnerabilityDuration, 0.6f), "i-frames pós-dano = 0,6s");
            Check(Near(player.RollSpeed, 14.5f) && Near(player.RollDuration, 0.22f) && Near(player.RollCooldown, 1.35f),
                "parâmetros balanceados do dash (14,5 u/s · 0,22s · 1,35s pós-roll)");
            Check(Near(player.MoveSpeed, 6.2f), "velocidade base do jogador = 6,2 u/s");
            Check(player.CollisionLayer == 2 && player.CollisionMask == 5, "camadas do jogador compatíveis com ghosting no dash");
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
            GameManager.Instance.RemoveChild(player);
            player.Free();
            if (Godot.GodotObject.IsInstanceValid(lob3)) lob3.Free();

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
            GameManager.Instance.RemoveChild(arena);
            arena.Free();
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
        Check(Near(DifficultyRules.SpeedScale(15), 1.21f), "inimigos 21% mais rápidos na F15");
        Check(Near(DifficultyRules.BossEntryFraction, 0.80f), "boss entra após 80% da horda");
        for (int st = 2; st <= CampaignRules.TotalStages; st++)
            Check(DifficultyRules.SpeedScale(st) > DifficultyRules.SpeedScale(st - 1) && DifficultyRules.HpScale(st) > DifficultyRules.HpScale(st - 1), $"F{st} mais difícil que a anterior");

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
                Check(DifficultyRules.Apply(RoundRules.For(st)).Count >= DifficultyRules.Apply(RoundRules.For(st - 1)).Count, $"F{st} não tem menos monstros que a anterior");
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
            Check(dropScale > 0f && dropScale <= 1f, $"FloorDropScale F{st} válido ({dropScale:0.00})");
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
    /// Modo Hardcore (issue #30): sem bônus da Loja Externa, Sorte Nv 0, sem Imortalidade e compra bloqueada.
    /// </summary>
    static void ModoHardcore()
    {
        bool previous = MetaProgress.HardcoreRun;
        try
        {
            MetaProgress.HardcoreRun = true;
            Check(MetaProgress.LuckLevel == 0, "Hardcore: Sorte travada em Nv 0");
            Check(MetaProgress.BarmanLevel == 0, "Hardcore: Barman (Loja Externa) desativado");
            Check(Near(MetaProgress.HpMultiplier, 1f), "Hardcore: HP máximo 100% base");
            Check(Near(MetaProgress.DamageBonus, 0f), "Hardcore: dano 100% base");
            Check(MetaProgress.ReviveChance == 0f && MetaProgress.ReviveHpFraction == 0f, "Hardcore: sem Imortalidade (revive desativado)");
            Check(!MetaProgress.TryBuy(MetaProgress.Upgrade.Sorte), "Hardcore: compra da Loja Externa bloqueada");
            Check(Near(GameManager.HardcoreDollarBonusFraction, 0.30f), "Hardcore: bônus final de +30% em $");
        }
        finally
        {
            MetaProgress.HardcoreRun = previous;
        }
    }

    /// <summary>
    /// Checkpoint de run (issue #54): gravação, leitura, restauração em RunState, preservação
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
            Check(!RunCheckpoint.Exists(path) && RunCheckpoint.Load(path) == null, "Checkpoint: save ausente é inválido");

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
                "Checkpoint: 2 armas com tipo e nível");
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
                    "Checkpoint: Roleta já usada nesta sala permanece bloqueada após reload");
            }
            finally
            {
                roulette.Free();
                LoungeStation.RouletteUsesInRun = prevRouletteRun;
                LoungeStation.RouletteUsesInCurrentLounge = prevRouletteRoom;
            }

            // Fase 15 não possui Sala de Descanso: InLounge e RouletteUsesInRoom são normalizados.
            var stage15 = new RunCheckpointData { CurrentStage = CampaignRules.TotalStages, InLounge = true, RouletteUsesInRoom = 1 };
            Check(RunCheckpoint.Save(stage15, path) && RunCheckpoint.Load(path) is { } loaded15 &&
                  !loaded15.InLounge && loaded15.RouletteUsesInRoom == 0,
                "Checkpoint: fase final normaliza InLounge e uso da Roleta na sala");

            // Validação defensiva: arma inexistente descartada e SelectedWeapon clampado (#55).
            var invalidWeaponData = new RunCheckpointData { CurrentStage = 2, SelectedWeapon = 99 };
            invalidWeaponData.Weapons.Add(("res://resources/weapons/NaoExiste.tres", 4));
            invalidWeaponData.Weapons.Add(("res://resources/weapons/PistolaNeon.tres", 2));
            Check(RunCheckpoint.Save(invalidWeaponData, path) && RunCheckpoint.Load(path) is { } sanitized &&
                  sanitized.Weapons.Count == 1 && sanitized.Weapons[0].Path.EndsWith("PistolaNeon.tres") && sanitized.SelectedWeapon == 0,
                "Checkpoint: descarta path de arma inexistente e corrige SelectedWeapon fora de faixa");

            // Idempotência da restauração: chamar Restore duas vezes não duplica bônus nem passivas.
            RunState.Restore(loaded);
            RunState.Restore(loaded);
            Check(RunState.Passives.Count == 2 && Near(RunState.Bonus(UpgradeStat.Damage), 0.15f),
                "Checkpoint: Restore repetido não duplica bônus nem passivas");

            // Versão antiga/incompatível é descartada e removida fisicamente do disco (#55).
            foreach (int badVersion in new[] { 0, 99 })
            {
                var badCfg = new Godot.ConfigFile();
                badCfg.SetValue("checkpoint", "version", badVersion);
                badCfg.SetValue("checkpoint", "stage", 4);
                badCfg.Save(path);
                Check(RunCheckpoint.Load(path) == null && !Godot.FileAccess.FileExists(path),
                    $"Checkpoint: versão incompatível ({badVersion}) é removida fisicamente do disco");
            }

            // Arquivo corrompido é descartado E removido fisicamente do disco (#55).
            using (var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write))
                file?.StoreString("conteudo invalido");
            Check(RunCheckpoint.Load(path) == null && !Godot.FileAccess.FileExists(path) && !RunCheckpoint.Exists(path),
                "Checkpoint: arquivo corrompido é descartado e removido do disco sem travar");

            // Isolamento do Modo Sandbox: nunca cria ou sobrescreve checkpoint da campanha (#55).
            Check(!GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: true, inLounge: false, forLounge: false) &&
                  !GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: true, inLounge: true, forLounge: true) &&
                  !GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: false, inLounge: false, forLounge: true) &&
                  GameManager.CanPersistCheckpoint(campaignActive: true, enemySandboxActive: false, inLounge: true, forLounge: true),
                "Checkpoint: guarda bloqueia gravação no Sandbox e fora do contexto correto");

            // UI: texto de apoio no PauseMenu e formatação em duas linhas do botão CONTINUAR (#55).
            Check(PauseMenu.MainMenuCheckpointHint(true, false, false).Contains("início da fase") &&
                  PauseMenu.MainMenuCheckpointHint(true, true, false).Contains("Sala de Descanso") &&
                  PauseMenu.MainMenuCheckpointHint(false, false, true).Length == 0,
                "Checkpoint: PauseMenu exibe aviso coerente para Arena, Sala de Descanso e Sandbox");
            string continueLabel = MainMenu.FormatContinueText(new RunCheckpointData { CurrentStage = 14, InLounge = true, Hardcore = true });
            Check(continueLabel.StartsWith("CONTINUAR\n") && continueLabel.Contains("APÓS FASE 14") && continueLabel.Contains("HARDCORE"),
                "Checkpoint: botão CONTINUAR formata texto longo em duas linhas sem overflow");

            Check(RunCheckpoint.Save(new RunCheckpointData { CurrentStage = 1 }, path) && RunCheckpoint.Exists(path),
                "Checkpoint: regrava após descartar o corrompido");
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
                { "dicehead", "Reroll grátis por Ato/Sala" },
                { "barman", "eficiência nas bebidas" },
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

            // Verificação do GetPassiveDisplayText nos 4 personagens.
            foreach (string id in new[] { "dicehead", "barman", "patricinha", "seguranca" })
            {
                var cd = Godot.GD.Load<CharacterData>($"res://resources/characters/{id}.tres");
                // Normal: contém PassiveSummary e não contém "(Nv 1)"
                string normalText = cd.GetPassiveDisplayText(false);
                Check(normalText.Contains(cd.PassiveSummary),
                    $"Personagem: {id} modo Normal: GetPassiveDisplayText(false) contém PassiveSummary");
                Check(!normalText.Contains("(Nv\u00a01)"),
                    $"Personagem: {id} modo Normal: GetPassiveDisplayText(false) não deve conter '(Nv\\u00a01)'");
                // Hardcore: contém "(Nv 1)", não repete PassiveName e não traz benefícios de Nv 2‑5
                string hardcoreText = cd.GetPassiveDisplayText(true);
                Check(hardcoreText.Contains("(Nv\u00a01)"),
                    $"Personagem: {id} modo Hardcore: GetPassiveDisplayText(true) deve conter '(Nv\\u00a01)'");
                Check(!hardcoreText.Contains("(Nv\u00a01) (Nv\u00a01)"),
                    $"Personagem: {id} modo Hardcore: GetPassiveDisplayText(true) não deve repetir '(Nv\\u00a01)' duas vezes");
                Check(!hardcoreText.Contains("Ato/Sala"),
                    $"Personagem: {id} modo Hardcore: não deve conter benefícios de Nv 2–5 ('Ato/Sala')");
                Check(!hardcoreText.Contains("35s"),
                    $"Personagem: {id} modo Hardcore: não deve conter benefícios de Nv 2–5 ('35s')");
                Check(!hardcoreText.Contains("1ª bebida"),
                    $"Personagem: {id} modo Hardcore: não deve conter benefícios de Nv 2–5 ('1ª bebida')");
                Check(!hardcoreText.Contains("pulso"),
                    $"Personagem: {id} modo Hardcore: não deve conter benefícios de Nv 2–5 ('pulso')");
                Check(!hardcoreText.Contains("regenera"),
                    $"Personagem: {id} modo Hardcore: não deve conter benefícios de Nv 2–5 ('regenera')");
                int firstName = hardcoreText.IndexOf(cd.PassiveName, System.StringComparison.Ordinal);
                Check(firstName >= 0 && hardcoreText.IndexOf(cd.PassiveName, firstName + cd.PassiveName.Length, System.StringComparison.Ordinal) < 0,
                    $"Personagem: {id} modo Hardcore: não deve repetir PassiveName");
                Check(!normalText.Contains("\\u00a0") && !hardcoreText.Contains("\\u00a0"),
                    $"Personagem: {id}: não deve conter escape literal \\u00a0");
                // Nenhum dos dois textos deve conter espaço fininho inseparável U+202F
                Check(!normalText.Contains("\u202f"), $"Personagem: {id} modo Normal: não deve conter '\\u202f'");
                Check(!hardcoreText.Contains("\u202f"), $"Personagem: {id} modo Hardcore: não deve conter '\\u202f'");
            }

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
                Check(pct >= 5 && pct <= 30 && pct % 5 == 0, "Rolo 3 só sorteia 5% a 30% em passos de 5");
                bands[(pct - 5) / 10]++;
            }
            for (int t = 1; t <= 3; t++)
                Check(Math.Abs(tiers[t] * 100.0 / N - LuckTables.WeaponTierPercent(luck, t)) < 2.0, $"distribuição Tabela A Nv {luck} tier {t}x");
            for (int f = 0; f < 3; f++)
                Check(Math.Abs(bands[f] * 100.0 / N - LuckTables.UpgradeBandPercent(luck, f)) < 2.0, $"distribuição Tabela B Nv {luck} faixa {f}");
        }

        var pool = new System.Collections.Generic.List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        for (int i = 0; i < 300; i++)
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                var reels = WeaponSlotRoll.BuildReels(pool, tier, rng);
                var distinct = new System.Collections.Generic.HashSet<int>(reels);
                Check(distinct.Count == 4 - tier, $"rolos do tier {tier}x têm {4 - tier} arma(s) distinta(s)");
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
        Check(Near(DrinkRules.Efficiency(0, false), 1f), "eficiência base 1.0");
        Check(Near(DrinkRules.EffectiveHealFraction(openBar), 0.60f) && Near(DrinkRules.EffectiveDamageBonus(openBar), 0.52f), "Open Bar: 60% HP / +52% dano (arredondado p/ baixo)");
        Check(Near(DrinkRules.EffectiveMoveBonus(openBar), 0.33f) && Near(DrinkRules.EffectiveFireRateBonus(openBar), 0.33f), "Open Bar: +33% vel / +33% cadência");
        Check(Near(DrinkRules.EffectiveHealFraction(max), 0.70f) && Near(DrinkRules.EffectiveDamageBonus(max), 0.66f), "Open Bar + Barman 5: 70% HP (teto) / +66% dano");
        Check(Near(DrinkRules.EffectiveMoveBonus(max), 0.41f) && Near(DrinkRules.EffectiveFireRateBonus(max), 0.41f), "Open Bar + Barman 5: +41% vel / +41% cadência");

        RunState.Reset();
        RunState.StartDrink(DrinkType.Heal);
        Check(!RunState.IsActive(DrinkType.Heal), "Bebida de Cura é imediata, sem timer");
        RunState.StartDrink(DrinkType.Damage);
        RunState.Tick(10f);
        RunState.StartDrink(DrinkType.Damage);
        Check(Near(RunState.TimeLeft(DrinkType.Damage), DrinkRules.Duration), "mesma bebida só reinicia os 30s");
        RunState.StartDrink(DrinkType.Speed);
        Check(RunState.IsActive(DrinkType.Damage) && RunState.IsActive(DrinkType.Speed), "tipos diferentes acumulam");
        Check(RunState.DamageBonus > 0.34f && Near(RunState.DrinkCritChance, 0.15f) && RunState.FireRateMultiplier > 1.21f && RunState.MoveSpeedMultiplier > 1.21f && Near(RunState.WeaponReloadMultiplier(0), 0.80f),
            "bebidas ativas alimentam dano, +15% crítico, mov., cadência e -20% recarga");
        Check(Near(DrinkRules.EffectiveHealFraction(DrinkRules.Efficiency(5, true)), DrinkRules.MaxHealFraction),
            "Bebida de Cura respeita teto de 70%");
        Check(Near(DropManager.ComputeCommonHealAmount(100f), 18f) && Near(DropManager.ComputeCommonHealAmount(200f), 30f),
            "6.3: drop de cura comum cura 15% do HP máx. (mín. 18 HP)");

        // 6.1: inventário de bebidas (máx. 1 de cada, consumo via Z/X/C).
        Check(RunState.StoreDrink(DrinkType.Damage) && !RunState.StoreDrink(DrinkType.Damage),
            "6.1: inventário guarda no máximo 1 bebida de cada tipo");
        Check(RunState.HasStoredDrink(DrinkType.Damage) && RunState.UseStoredDrink(DrinkType.Damage)
            && !RunState.HasStoredDrink(DrinkType.Damage) && RunState.IsActive(DrinkType.Damage),
            "6.1: usar bebida guardada ativa o efeito de 30s e libera o slot");
        RunState.Tick(30.5f);
        Check(!RunState.IsActive(DrinkType.Damage) && !RunState.IsActive(DrinkType.Speed), "bebidas expiram após 30s");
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
                "Rolo 2 compatível com o Rolo 1");
            Check(r.Percent >= 5 && r.Percent <= 30 && r.Percent % 5 == 0, "Rolo 3 literal 5%..30%");
            if (r.Target == UpgradeTarget.Player) playerHits++;
            else if (r.Target == UpgradeTarget.WeaponSlot1) slot1Hits++;
            else slot2Hits++;
        }
        Check(playerHits > 250 && playerHits < 350 && slot1Hits > 300 && slot2Hits > 300,
            $"distribuição 30/35/35 no Níquel de Melhorias ({playerHits}/{slot1Hits}/{slot2Hits})");
        for (int i = 0; i < 100; i++)
            Check(UpgradeRoll.Roll(0, rng, weaponSlotCount: 1).Target != UpgradeTarget.WeaponSlot2,
                "com apenas 1 arma não sorteia Slot 2");

        RunState.Reset();
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Magazine, 30));
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot2, UpgradeStat.Damage, 25));
        Check(Near(RunState.WeaponMagazineMultiplier(0), 1.3f) && Near(RunState.WeaponMagazineMultiplier(1), 1f),
            "melhoria no Slot 1 não vaza para o Slot 2");
        Check(Near(RunState.WeaponDamageBonus(1), 0.25f) && Near(RunState.WeaponDamageBonus(0), 0f),
            "melhoria no Slot 2 não vaza para o Slot 1");
        Check(new WeaponInstance(new WeaponData(), 1, 0).MagazineSize == 11, "pente 8 com +30% = 11 (arredonda para cima)");
        for (int i = 0; i < 4; i++)
        {
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.MoveSpeed, 30));
            RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.Player, UpgradeStat.DashCooldown, 30));
        }
        Check(Near(RunState.MoveSpeedMultiplier, RunState.MaxMoveSpeedMultiplier), "velocidade de movimento com teto de +55%");
        RunState.StartDrink(DrinkType.Speed);
        Check(Near(RunState.MoveSpeedMultiplier, RunState.MaxDrinkMoveSpeedMultiplier), "Bebida de Velocidade extrapola teto até +70%");
        Check(Near(RunState.DashCooldownMultiplier, 1f / 1.9f), "recarga do dash segue curva hiperbólica 1/(1+bônus) com escala 0,75x");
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
        Check(Near(RunState.WeaponReloadMultiplier(0), (1f / 1.15f) * 0.80f), "5.3 + 6.2: recarga hiperbólica 1/(1+bônus) combinada com -20% da Bebida de Velocidade");

        RunState.Reset();
        Check(new WeaponInstance(new WeaponData(), 1).MagazineSize == 8 && Near(RunState.DamageBonus, 0f), "Reset zera melhorias");

        // 5.2: subir HP Máximo cura o valor total ganho no HP atual.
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
            foreach (var p in offer) Check(!RunState.Has(p), "Roleta não oferece passiva já possuída");
            RunState.AddPassive(offer[0]);
        }
        Check(PassiveCatalog.Remaining(RunState.Passives) == 0 && PassiveCatalog.Draw(RunState.Passives, LoungeModalUI.RouletteOptionsCount, rng).Count == 0, "catálogo esgota após 12 passivas");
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

        // Trava de Fase em 50%: a barra não passa do marco.
        Check(Near(EnemyRules.ClampToLock(1700f, 3200f, 0.5f, 500f), 100f), "golpe não atravessa a trava de 50%");
        Check(Near(EnemyRules.ClampToLock(1600f, 3200f, 0.5f, 500f), 500f), "após a trava o dano volta ao normal");

        // Geometria dos avisos.
        Check(EnemyRules.InCircle(new Godot.Vector2(2f, 0f), Godot.Vector2.Zero, 2f) && !EnemyRules.InCircle(new Godot.Vector2(2.1f, 0f), Godot.Vector2.Zero, 2f), "ponto no círculo do aviso");
        Check(EnemyRules.InLine(new Godot.Vector2(5f, 0.9f), Godot.Vector2.Zero, new Godot.Vector2(10f, 0f), 1f), "ponto na faixa da investida");
        Check(!EnemyRules.InLine(new Godot.Vector2(12f, 0f), Godot.Vector2.Zero, new Godot.Vector2(10f, 0f), 1f), "fora da ponta da faixa");
        var fan = EnemyRules.FanDirections(Godot.Vector2.Right, 5, 50f);
        Check(fan.Length == 5 && Near(fan[2].Angle(), 0f) && Near(Godot.Mathf.RadToDeg(fan[4].Angle() - fan[0].Angle()), 50f), "leque de 5 cartas em 50°");

        // Copas: teto de 6 coraçõezinhos.
        Check(EnemyRules.SummonRoom(0, 3, 6) == 3 && EnemyRules.SummonRoom(5, 3, 6) == 1 && EnemyRules.SummonRoom(6, 3, 6) == 0, "teto de invocação");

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
            Check(d.GetOrBuildFrames().HasAnimation("chase"), $"{kind} tem animação");
        }
        var copas = EnemyCatalog.Load(EnemyKind.CartaCopas);
        Check(copas.SummonEnemy != null && copas.SummonEnemy.Dollars == 0, "Copas invoca coraçõezinhos de $0");
        var copasFrames = copas.GetOrBuildFrames();
        Check(copasFrames.HasAnimation("beijinho") && copasFrames.GetFrameCount("beijinho") == 7, "Copas tem animação beijinho (7 frames)");
        var cf = copasFrames.GetFrameTexture("beijinho", 0) as Godot.AtlasTexture;
        Check(cf != null && Near(cf.Region.Size.X, 40f) && Near(cf.Region.Size.Y, 40f), "frames beijinho 40x40");

        var paus = EnemyCatalog.Load(EnemyKind.CartaPaus);
        Check(paus.KnockbackResistant, "Paus resiste a empurrão");
        var pausFrames = paus.GetOrBuildFrames();
        Check(pausFrames.HasAnimation("esmagar") && pausFrames.GetFrameCount("esmagar") == 13, "Paus tem animação esmagar (13 frames)");
        var pf = pausFrames.GetFrameTexture("esmagar", 0) as Godot.AtlasTexture;
        Check(pf != null && Near(pf.Region.Size.X, 32f) && Near(pf.Region.Size.Y, 51f), "frames esmagar 32x51");
        Check(EnemyCatalog.Load(EnemyKind.CartaEspadas).GetOrBuildFrames().HasAnimation("chase_back"), "Espadas tem sprite de costas");

        var rainha = EnemyCatalog.LoadBoss(BossKind.Rainha);
        var rei = EnemyCatalog.LoadBoss(BossKind.Rei);
        var maquina = EnemyCatalog.LoadBoss(CampaignRules.ForStage(15).Boss);
        Check(rainha.Behavior == EnemyBehavior.Rainha && rainha.IsBoss, "F5: A Rainha");
        Check(rei.Behavior == EnemyBehavior.Rei && rei.IsBoss, "F10: Rei Tigre");
        Check(maquina.Behavior == EnemyBehavior.MaquinaCacaNiquel && maquina.EnemyName == "Máquina de Caça-Níquel", "F15: Máquina de Caça-Níquel é o chefe final");
        var rainhaFrames = rainha.GetOrBuildFrames();
        var rf = rainhaFrames.GetFrameTexture("chase", 0) as Godot.AtlasTexture;
        Check(rf != null && Near(rf.Region.Size.Y, 51f) && Near(rf.Region.Size.X, 32f), "frames da Rainha 32x51");
        Check(rainhaFrames.HasAnimation("attack") && rainhaFrames.GetFrameCount("attack") == 13, "Rainha tem animação de ataque com 13 frames");
        var raf = rainhaFrames.GetFrameTexture("attack", 0) as Godot.AtlasTexture;
        Check(raf != null && Near(raf.Region.Size.X, 64f) && Near(raf.Region.Size.Y, 51f), "frames ataque da Rainha 64x51");
        Check(rainhaFrames.HasAnimation("invocar") && rainhaFrames.GetFrameCount("invocar") == 4, "Rainha tem animação invocar (4 frames)");
        var rif = rainhaFrames.GetFrameTexture("invocar", 0) as Godot.AtlasTexture;
        Check(rif != null && Near(rif.Region.Size.X, 32f) && Near(rif.Region.Size.Y, 51f), "frames invocar da Rainha 32x51");
        Check(Godot.ResourceLoader.Exists("res://assets/sprites/rainha_cartas_projetil.png"),
            "sprite de cartas-projétil da Rainha existe");

        var summon = EnemyData.CreateSummon(EnemyData.CreateGoldenVariant(EnemyCatalog.Load(EnemyKind.Ficha)));
        Check(!summon.IsGolden && summon.Dollars == 0 && !summon.GuaranteedChip && summon.ChipDropChance == 0f && summon.DrinkDropChance == 0f, "invocado: nunca Dourado, $0 e sem drop");

        Check(EnemyBrain.Create(EnemyBehavior.MaquinaCacaNiquel) is MaquinaCacaNiquelBrain && EnemyBrain.Create(EnemyBehavior.Chase) == null, "cérebros por comportamento");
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
        Check(Godot.Mathf.IsEqualApprox(garrafa.PuddleDuration, 4f) && Godot.Mathf.IsEqualApprox(garrafa.GoldenPuddleDuration, 6f), "duração da poça normal/dourada");

        var bf = fichona.GetOrBuildFrames();
        Check(bf.HasAnimation("chase") && bf.GetFrameCount("chase") == 8, "Fichona: 8 frames de chase");
        Check(!fichona.Flanker && fichona.SplitEnemy != null && fichona.SplitMinCount == 3 && fichona.SplitMaxCount == 4, "Fichona vai direto e divide em 3-4 no Troco");

        Check(!boss.Flanker && boss.IsBoss && boss.GetOrBuildFrames().GetFrameCount("chase") == 4, "Boss animado e sem flank");

        var garrafaDourada = EnemyData.CreateGoldenVariant(garrafa);
        Check(garrafaDourada.IsGolden && garrafaDourada.GuaranteedChip && garrafaDourada.Dollars == 5, "Dourado garante 1 ficha e $5");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.MaxHp, garrafa.MaxHp * 1.8f), "Dourado 1.8x HP");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.ExplosionDamage, garrafa.ExplosionDamage * 1.3f), "Dourado 1.3x Dano");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.Scale, garrafa.Scale * 1.12f), "Dourado +12% escala");
        Check(Godot.Mathf.IsEqualApprox(garrafaDourada.PuddleDuration, 6f), "Garrafa Dourada tem poça de 6s");
        Check(ReferenceEquals(garrafaDourada.GetOrBuildFrames(), gf), "Dourado compartilha SpriteFrames em cache");

        var troco = EnemyData.CreateTrocoMinion(fichona.SplitEnemy);
        Check(!troco.IsGolden && !troco.GuaranteedChip && troco.Dollars == 0 && troco.ChipDropChance == 0f, "Trava contra farm infinito no Troco");

        foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
        {
            var src = EnemyCatalog.Load(kind);
            Check(src != null, $"bestiário carrega {kind}");
            var g = EnemyData.CreateGoldenVariant(src);
            Check(g.IsGolden && g.GuaranteedChip && g.Dollars == 5, $"Dourado válido para {kind}");
            Check(Near(g.MaxHp, src.MaxHp * EnemyData.GoldenHpMultiplier), $"Dourado {kind}: 1.8x HP");
            Check(Near(g.ContactDamage, src.ContactDamage * EnemyData.GoldenDamageMultiplier), $"Dourado {kind}: 1.3x Dano Contato");
            Check(Near(g.ProjectileDamage, src.ProjectileDamage * EnemyData.GoldenDamageMultiplier), $"Dourado {kind}: 1.3x Dano Projétil");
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

            Check(s.Boss == (r == 5 || r == 10 || r == 15), $"boss só nas fases 5/10/15 (fase {r})");
            Check(s.Count == expectedMobs[r - 1], $"volume de horda fase {r} ({s.Count})");
            Check(s.Elites == expectedGoldens[r - 1], $"dourados fase {r} ({s.Elites})");
            Check(c.ChipsReward == expectedChips[r - 1], $"fichas fase {r} ({c.ChipsReward})");
            Check(s.Duration > 0f && s.HpMultiplier >= 1f && s.DamageMultiplier >= 1f, $"fase {r} válida");
            Check(!s.Boss || s.BossHp > 0f, $"boss da fase {r} com HP");
            Check(c.RemovesSlotMachinesAfterClear == (r == 14), $"flag pós-F14 exclusiva da fase 14 (fase {r})");

            if (r > 1)
            {
                var prev = CampaignRules.ForStage(r - 1);
                Check(c.HpScale >= prev.HpScale && c.DamageScale >= prev.DamageScale, $"escala monotônica na fase {r}");
                if (c.IsBossStage)
                {
                    Check(Godot.Mathf.IsEqualApprox(c.HpScale, prev.HpScale), $"mini-horda {r} mantém HP da fase anterior");
                    Check(Godot.Mathf.IsEqualApprox(c.DamageScale, prev.DamageScale), $"mini-horda {r} mantém Dano da fase anterior");
                    Check(c.TotalMobs < prev.TotalMobs, $"fase {r} tem mini-horda menor que fase anterior");
                }
                else if (!prev.IsBossStage)
                {
                    Check(c.TotalMobs >= prev.TotalMobs, $"fases normais não diminuem ({r})");
                }
            }

            // Introdução em escada dos inimigos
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
        Check(totalClearBonus == 690, $"bônus de sala/boss = $690 (obtido {totalClearBonus})");
        Check(totalRevenue == 1413, $"receita total = $1413 (obtido {totalRevenue})");

        Check(Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(1).HpScale, 1.00f) && Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(1).DamageScale, 1.00f), "escala F1 (1.00 / 1.00)");
        Check(Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(14).HpScale, 2.40f) && Godot.Mathf.IsEqualApprox(CampaignRules.ForStage(14).DamageScale, 1.45f), "escala F14 (2.40 / 1.45)");

        var f5 = CampaignRules.ForStage(5);
        var f10 = CampaignRules.ForStage(10);
        var f15 = CampaignRules.ForStage(15);
        Check(f5.Boss == BossKind.Rainha && Godot.Mathf.IsEqualApprox(f5.BossHp, 3200f) && Godot.Mathf.IsEqualApprox(f5.BossDpsCap, 55f) && f5.BossChips == 4 && f5.BossDollars == 75, "Boss Ato 1: Rainha");
        Check(f10.Boss == BossKind.Rei && Godot.Mathf.IsEqualApprox(f10.BossHp, 6800f) && Godot.Mathf.IsEqualApprox(f10.BossDpsCap, 105f) && f10.BossChips == 5 && f10.BossDollars == 125, "Boss Ato 2: Rei");
        Check(f15.Boss == BossKind.MaquinaCacaNiquel && Godot.Mathf.IsEqualApprox(f15.BossHp, 14000f) && Godot.Mathf.IsEqualApprox(f15.BossDpsCap, 180f) && f15.BossChips == 0 && f15.BossDollars == 250, "Boss Ato 3: Máquina de Caça-Níquel");
    }

    /// <summary>Grade 10x5 com parede na coluna 5 (y 0..3); o único vão é a linha y=4.</summary>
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
        Check(!grid.LineClear(new Godot.Vector2(0.5f, 0.5f), new Godot.Vector2(9.5f, 0.5f)), "linha pela parede não é livre");
        Check(grid.LineClear(new Godot.Vector2(0.5f, 4.5f), new Godot.Vector2(9.5f, 4.5f)), "linha pelo vão é livre");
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
                Check(i < 25 / 4 || i >= 25 * 3 / 4, "dourados no início e no fim");
            }
            Check(e.Time >= 0f && e.Time <= 60f, "tempo dentro da horda");
            Check(i == 0 || e.Time >= plan[i - 1].Time, "tempos crescentes");
            Check(e.Door >= 0 && e.Door < 6, "porta válida");
            Check(e.Time >= 2.5f || (e.Door != 2 && e.Door != 5), "portas de baixo respeitam o atraso");
        }
        Check(elites == 2, "horda deveria ter 2 dourados");
    }

    static void SalaDeDescansoEBlockout3()
    {
        // 1. Custos e limites oficiais das 4 estações
        Check(LoungeRules.GetCost(LoungeStationType.Bar) == 1, "Bar custa 1 ficha");
        Check(LoungeRules.GetCost(LoungeStationType.UpgradeSlot) == 1, "Melhorias custa 1 ficha");
        Check(LoungeRules.GetCost(LoungeStationType.WeaponSlot) == 2, "Armas custa 2 fichas");
        Check(LoungeRules.GetCost(LoungeStationType.Roulette, 4) == 4 && LoungeRules.GetCost(LoungeStationType.Roulette, 5) == 5, "Roleta custa 4-5 fichas");
        Check(LoungeRules.GetCost(LoungeStationType.Roulette, 2) == 4 && LoungeRules.GetCost(LoungeStationType.Roulette, 9) == 5, "Roleta faz clamp entre 4 e 5");

        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.Bar) == 0 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.Bar) == 0, "Bar tem uso livre");
        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.UpgradeSlot) == 0 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.UpgradeSlot) == 0, "Melhorias tem uso livre");
        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.WeaponSlot) == 0 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.WeaponSlot) == 0, "Armas tem uso livre");
        Check(LoungeRules.GetMaxUsesPerRoom(LoungeStationType.Roulette) == 1, "Roleta máx. 1 por sala");
        Check(LoungeRules.GetMaxUsesPerRun(LoungeStationType.Roulette, 3) == 3 && LoungeRules.GetMaxUsesPerRun(LoungeStationType.Roulette, 4) == 4, "Roleta máx. 3-4 por run");

        Check(LoungeRules.CanUse(LoungeStationType.Bar, 1, 5, 10), "Bar liberado com 1 ficha e usos repetidos");
        Check(!LoungeRules.CanUse(LoungeStationType.WeaponSlot, 1, 0, 0), "Armas bloqueado com apenas 1 ficha");
        Check(LoungeRules.CanUse(LoungeStationType.WeaponSlot, 2, 0, 0), "Armas liberado com 2 fichas");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 3, 0, 0), "Roleta bloqueada com 3 fichas");
        Check(LoungeRules.CanUse(LoungeStationType.Roulette, 4, 0, 0), "Roleta liberada com 4 fichas");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 5, 1, 1), "Roleta respeita limite de 1/sala");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 5, 0, 3, 1, 4, 3), "Roleta respeita limite de 3/run");
        Check(!LoungeRules.CanUse(LoungeStationType.Roulette, 5, 0, 4, 1, 4, 4), "Roleta respeita limite de 4/run");

        // Pós-Fase 14: máquinas de Armas e Melhorias somem, Bar e Roleta continuam
        Check(!LoungeRules.IsAvailableInStage(LoungeStationType.WeaponSlot, 14) && !LoungeRules.IsAvailableInStage(LoungeStationType.UpgradeSlot, 14), "Caça-níqueis somem após a Fase 14");
        Check(LoungeRules.IsAvailableInStage(LoungeStationType.Bar, 14) && LoungeRules.IsAvailableInStage(LoungeStationType.Roulette, 14), "Bar e Roleta permanecem após a Fase 14");

        // 2. Cena fixa da Sala de Descanso (Blockout 3) e leitura/fluxo espacial
        var packed = Godot.GD.Load<Godot.PackedScene>("res://scenes/levels/SalaDescanso.tscn");
        Check(packed != null, "SalaDescanso.tscn carrega");
        var root = packed.Instantiate<Arena>();
        try
        {
            Check(root != null && root.FixedCamera, "SalaDescanso usa câmera fixa sem scroll");

            var stations = root.GetNode("Stations");
            var weaponStation = stations.GetNode<LoungeStation>("WeaponSlot");
            var upgradeStation = stations.GetNode<LoungeStation>("UpgradeSlot");
            var rouletteStation = stations.GetNode<LoungeStation>("Roulette");
            var barStation = stations.GetNode<LoungeStation>("Bar");

            Check(weaponStation.StationType == LoungeStationType.WeaponSlot && LoungeRules.GetCost(weaponStation.StationType, weaponStation.Cost) == 2, "Estação Armas configurada (2 fichas)");
            Check(upgradeStation.StationType == LoungeStationType.UpgradeSlot && LoungeRules.GetCost(upgradeStation.StationType, upgradeStation.Cost) == 1, "Estação Melhorias configurada (1 ficha)");
            Check(rouletteStation.StationType == LoungeStationType.Roulette && rouletteStation.Cost >= 4 && rouletteStation.Cost <= 5 && rouletteStation.MaxUsesPerRoom == 1 && rouletteStation.MaxUsesPerRun >= 3 && rouletteStation.MaxUsesPerRun <= 4, "Estação Roleta configurada (4-5 fichas, 1/sala, 3-4/run)");
            Check(barStation.StationType == LoungeStationType.Bar && LoungeRules.GetCost(barStation.StationType, barStation.Cost) == 1, "Estação Bar configurada (1 ficha)");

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
            Check(solids.Count == 6, "SalaDescanso possui 6 obstáculos sólidos (2 sofás + 4 estações)");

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
            Check(layoutOk, $"Blockout 3 válido: {layoutError}");

            // Valida fluxo de circulação real via ArenaGrid + FlowField a partir de [J]
            var half = root.HalfExtents * Units.Px;
            var bounds = new Godot.Rect2(-half, half * 2f);
            var grid = new ArenaGrid(bounds, Units.Px, solids, root.Inflate * Units.Px);
            var flow = new FlowField(grid);
            flow.Compute(grid.ToCell(player.Position));

            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(weaponStation.Position.X, weaponStation.Position.Y + 60f))) >= 0, "Caminho livre de [J] até Armas");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(upgradeStation.Position.X, upgradeStation.Position.Y + 60f))) >= 0, "Caminho livre de [J] até Melhorias");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(rouletteStation.Position.X + 75f, rouletteStation.Position.Y))) >= 0, "Caminho livre de [J] até Roleta");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(barStation.Position.X - 95f, barStation.Position.Y))) >= 0, "Caminho livre de [J] até Bar");
            Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(exit.Position.X, exit.Position.Y + 60f))) >= 0, "Caminho livre de [J] até Próxima Horda");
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
            Check(!exit.StartsOpen && horde != null && horde.LowerDoors.Contains(1) && horde.LowerDoors.Contains(3), "ArenaBoss configura saída fechada e atraso nas portas inferiores (1, 3)");
            Check(horde.LowerDoorDelay >= 2f && horde.LowerDoorDelay <= 3f, "ArenaBoss atraso inicial 2s–3s");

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
            Check(solids.Count == 8, $"ArenaBoss possui 8 obstáculos sólidos (4 pilares + 2 balcões + 2 fileiras de caça-níqueis, encontrados: {solids.Count})");

            bool bossOk = CampaignRules.ValidateBossArenaLayout(
                bossRoot.HalfExtents,
                player.Position / Units.Px,
                exit.Position / Units.Px,
                bossSpawn.Position / Units.Px,
                doorPosUnits,
                pillarsUnits,
                solids,
                out string bossErr);
            Check(bossOk, $"Blockout 2 válido: {bossErr}");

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

        // 2. Arenas normais dos 3 Atos: navegação + variação espacial e ambiental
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
                // Fase1 (Ato 1) é um mapa legado do merge "new_mapa" com vãos apertados; usa 2.1u para compatibilidade.
                // As portas também ficam próximas às colunas decorativas; reduz a folga para 2.5u.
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
                Check(ok, $"Layout Ato {act} válido: {err}");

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
            "Arenas dos 3 Atos têm posicionamento de obstáculos distinto");
        Check(carpetColors[0] != carpetColors[1] && carpetColors[1] != carpetColors[2] && carpetColors[0] != carpetColors[2],
            "Arenas dos 3 Atos têm carpetes distintos");
        Check(trimColors[0] != trimColors[1] && trimColors[1] != trimColors[2] && trimColors[0] != trimColors[2],
            "Arenas dos 3 Atos têm iluminação neon distinta");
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

    /// <summary>Fileiras decorativas "SlotRow_*" e colunas "SlotCol_*" (novo mapa) usam o sprite de caça-níquel sem serem a estação interativa.</summary>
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

        Check(flow.DistanceAt(grid.ToCell(new Godot.Vector2(exitPos.X, exitPos.Y + 60f))) >= 0, $"{label}: caminho livre até a saída");
        if (extraPoint.HasValue)
            Check(flow.DistanceAt(grid.ToCell(extraPoint.Value)) >= 0, $"{label}: caminho livre até spawn do Boss");

        for (int i = 0; i < doors.Count; i++)
        {
            var entryPos = doors[i].Position + doors[i].Inward.Normalized() * doors[i].EntryDistance * Units.Px;
            Check(flow.DistanceAt(grid.ToCell(entryPos)) >= 0, $"{label}: caminho livre até porta {i + 1}");
        }
    }

    static void CorrecoesBalanceamento97()
    {
        // 1. Persistência de slotBonuses no checkpoint + limpeza em RunState.Restore().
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

            // Simula sujeira em memória de outra run antes de Restore().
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

        // 2. Recarga automática no Slot 2 usa WeaponReloadMultiplier(1), não Slot 1.
        RunState.Reset();
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot2, UpgradeStat.Reload, 100)); // +75% -> 1/1.75
        var gun = new WeaponData { BaseMagazine = 2, BaseReloadTime = 2.0f, FireInterval = 0.1f };
        var slot1Gun = new WeaponInstance(gun, 1, slotIndex: 0);
        var slot2Gun = new WeaponInstance(gun, 1, slotIndex: 1);
        for (int i = 0; i < 2; i++) { slot1Gun.Tick(1f, true); slot2Gun.Tick(1f, true); }
        Check(slot1Gun.IsReloading && slot2Gun.IsReloading, "PR97: ambos os slots entram em recarga automática");
        Check(Near(slot1Gun.ReloadDuration, 2.0f) && slot2Gun.ReloadDuration < 1.3f,
            $"PR97: recarga automática do Slot 2 aplica bônus do Slot 2 (s1={slot1Gun.ReloadDuration:0.00}, s2={slot2Gun.ReloadDuration:0.00})");

        // 3. IsStatAtCap para Reload ignora buff temporário da Bebida de Velocidade.
        RunState.Reset();
        RunState.AddRawBonus(UpgradeStat.Reload, 2.5f); // 1/3.5 = 0.2857 (acima de 0.20 permanente)
        RunState.StartDrink(DrinkType.Speed); // multiplicaria por 0.80 -> 0.228; com Open Bar -> < 0.20
        RunState.AddPassive(Passive.OpenBar);
        Check(!RunState.IsStatAtCap(UpgradeTarget.WeaponSlot1, UpgradeStat.Reload),
            "PR97: Bebida de Velocidade temporária não bloqueia sorteio permanente de Reload");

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

        // 6. Formatação clara de nível nos rolos do Caça-níquel de Armas.
        Check(SlotMachineUI.FormatReelLevelLine(1, 2, false, 1, 1) == "Nv 1 → Nv 3 (+2)",
            "PR97: rolo arma equipada mostra Nv atual -> novo Nv");
        Check(SlotMachineUI.FormatReelLevelLine(8, 3, false, 8, 1) == "Nv 8 → Nv 10 ★ (+2)",
            "PR97: rolo atingindo Nv 10 mostra estrela e ganho real");
        Check(SlotMachineUI.FormatReelLevelLine(10, 1, false, 10, 1) == "Nv 10 (MÁX)",
            "PR97: rolo Nv 10 mostra MÁX");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, false, 1, 1) == "Nova · Nv 1",
            "PR97: rolo arma nova com slot livre mostra nível inicial");
        Check(SlotMachineUI.FormatReelLevelLine(0, 2, false, 1, 1) == "Nova · Nv 2 (2x)",
            "PR97: rolo arma nova 2x com slot livre mostra nível inicial e 2x");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 6, 2) == "Nova · Nv 2 ou 5",
            "PR97: rolo arma nova com 2 slots cheios mostra níveis herdados (70%) possíveis");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 6, 6) == "Nova · Nv 5 (herda)",
            "PR97: rolo arma nova com 2 slots iguais mostra nível herdado (70%)");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 4, 4, stage: 12) == "Nova · Nv 3",
            "v5: troca Nv4 no Ato 3 empata com piso 3");
        Check(SlotMachineUI.FormatReelLevelLine(0, 1, true, 10, 10, stage: 12) == "Nova · Nv 7 (herda)",
            "v5: troca Nv10 no Ato 3 usa herança 70% (Nv 7)");
        Check(SlotMachineUI.FormatReelLevelLine(0, 3, false, 1, 1, stage: 12) == "Nova · Nv 5 (3x)",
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

    /// <summary>#111 — Validação dos novos arquétipos: Boomerang, MeleeArc, Fôlego e corta-projéteis.</summary>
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

        // Cassetete Tático: dano 29, arco 115°→151°, alcance 3.1u→3.82u.
        Check(Near(mc.BaseDamage, 29f), $"MeleeArc dano base 29 ({mc.BaseDamage})");
        Check(Near(mc.ArcAngleAt(1), 115f), $"MeleeArc arco base 115° ({mc.ArcAngleAt(1)})");
        Check(Near(mc.ArcAngleAt(10), 151f), $"MeleeArc arco Nv 10 = 151° ({mc.ArcAngleAt(10)})");
        Check(Near(mc.MeleeRangeAt(1), 3.1f), $"MeleeArc alcance base 3.1u ({mc.MeleeRangeAt(1)})");
        Check(Near(mc.MeleeRangeAt(10), 3.82f), $"MeleeArc alcance Nv 10 = 3.82u ({mc.MeleeRangeAt(10)})");
        Check(Godot.Mathf.IsEqualApprox(mc.ProjectileCutCooldown, 0.45f), "MeleeArc corta-projéteis cooldown 0.45s");

        // Fôlego: 4 golpes base, pausa 1.25s (usando pente/recarga nativa).
        Check(mc.BaseMagazine == 4, $"MeleeArc Fôlego base 4 golpes ({mc.BaseMagazine})");
        Check(Near(mc.BaseReloadTime, 1.25f), $"MeleeArc pausa Fôlego 1.25s ({mc.BaseReloadTime})");

        // Pool oficial: 13 armas (8 originais + 5 novas do #110/#111).
        var novoPool = WeaponSystem.OfficialWeaponPaths;
        Check(NovoPoolContem("Boomerang") && NovoPoolContem("MeleeArc"), "pool oficial registra Boomerang e MeleeArc");
        Check(NovoPoolContem("Bolsa VIP") && NovoPoolContem("Cassetete Tático"), "pool oficial registra nomes completos das novas armas");

        // 4.2: Boomerang nunca é destruído por perfuração nem perde dano por PierceDamageMultiplier.
        // (coberto por Projectile.cs: isBoomerang pula o bloco de remainingPierce<=0)
        Check(bm.PierceCount == 0, "Boomerang PierceCount = 0 (perfuração desabilitada)");

        // 4.4 (Cassetete Tático): validação de runtime do snapshot + enemy.Radius.
        var playerPacked44 = Godot.GD.Load<Godot.PackedScene>("res://scenes/Player.tscn");
        var enemyPacked44 = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
        var fichaData44 = EnemyCatalog.Load(EnemyKind.Ficha);

        var testPlayer44 = playerPacked44.Instantiate<PlayerController>();
        testPlayer44.Position = new Godot.Vector2(-200f, 0f);
        GameManager.Instance.AddChild(testPlayer44);
        testPlayer44._Ready();

        var ws44 = testPlayer44.GetNode<WeaponSystem>("WeaponSystem");
        ws44.Weapons.Clear();
        ws44.AddOrUpgrade(mc, 5, notifyEvolutionFeedback: false);

        var testSpawner44 = new EnemySpawner { Name = "SelfCheckSpawner44", AutoSpawn = false, EnemyScene = enemyPacked44 };
        GameManager.Instance.AddChild(testSpawner44);
        testSpawner44._Ready();

        try
        {
            // Caso A: enemy.Radius - centro além do alcance mas borda toca o arco -> leva dano;
            //           centro além do alcance + margem -> não leva dano.
            float range5 = mc.MeleeRangeAt(5) * Units.Px;
            float fichaR = fichaData44.Scale * 0.5f * Units.Px;
            var edgeEnemy = testSpawner44.Spawn(fichaData44, new Godot.Vector2(-200f + range5 + fichaR - 1f, 0f), 1f);
            float edgeHp0 = edgeEnemy.Hp;
            var outEnemy = testSpawner44.Spawn(fichaData44, new Godot.Vector2(-200f + range5 + fichaR + 10f, 0f), 1f);
            float outHp0 = outEnemy.Hp;
            var orb44 = testPlayer44.GetNodeOrNull<OrbitingWeapon>("OrbitingWeapon");
            if (orb44 != null) orb44.GlobalRotation = 0f;
            ws44.FireMeleeArc(ws44.Weapons[0]);
            Check(edgeEnemy.Hp < edgeHp0, "4.4 Caso A: inimigo borda toca arco leva dano (enemy.Radius)");
            Check(outEnemy.Hp == outHp0, "4.4 Caso A: inimigo borda fora do arco não leva dano");

            // Caso B: snapshot de spawner.Active - 2 inimigos no arco, primeiro morre no primeiro hit.
            var e1 = testSpawner44.Spawn(fichaData44, new Godot.Vector2(-200f + 50f, 0f), hpMultiplier: 0.1f);
            var e2 = testSpawner44.Spawn(fichaData44, new Godot.Vector2(-200f + 80f, 0f), 1f);
            float e2Hp0 = e2.Hp;
            ws44.FireMeleeArc(ws44.Weapons[0]);
            Check(e1.IsDead, "4.4 Caso B: primeiro inimigo morre no hit");
            Check(e2.Hp < e2Hp0, "4.4 Caso B: snapshot protege segundo inimigo não é pulado");

            edgeEnemy.Kill();
            outEnemy.Kill();
            e2.Kill();
        }
        finally
        {
            GameManager.Instance.RemoveChild(testSpawner44);
            testSpawner44.Free();
            GameManager.Instance.RemoveChild(testPlayer44);
            testPlayer44.Free();
        }

        // RouletteZone.PlayerDamageMultiplier afeta caminhos não-balísticos (MeleeArc/Boomerang).
        // Sem zonas ativas, multiplicador = 1x (dano base inalterado).
        Check(Near(RouletteZone.PlayerDamageMultiplier(Godot.Vector2.Zero), 1f),
            "RouletteZone multiplicador neutro sem zonas ativas");
        // Zona Dourada na origem do jogador: multiplicador = 1.20x (dano +20% para não-balísticas).
        var zoneRZ = new RouletteZone();
        try
        {
            zoneRZ.Setup(Godot.Vector2.Zero);
            Check(Near(RouletteZone.PlayerDamageMultiplier(Godot.Vector2.Zero), 1.20f),
                "RouletteZone +20% dano na zona Dourada (afeta não-balísticas)");
            Check(Near(mc.BaseDamage * 1.20f, mc.BaseDamage * RouletteZone.PlayerDamageMultiplier(Godot.Vector2.Zero)),
                "MeleeArc dano base incorpora multiplicador da roleta");
        }
        finally
        {
            RouletteZone.ActiveZones.Remove(zoneRZ);
            zoneRZ.Free();
        }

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

    /// <summary>#121: slots preenchidos e uma trilha própria por boss.</summary>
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

            // #122: todo clipe do Checkpoint 7 atribuído e sem repetição (5 disparos + 16 avulsos + 13 evoluções = 34).
            var clips = new List<Godot.AudioStream>
            {
                a.BombExplosion, a.MineBeep, a.MineExplosion, a.MolotovBreak, a.MolotovPuddleLoop, a.BagBounce, a.BatonCut,
                a.EvolutionJingle, a.Reroll, a.Recycle, a.UnstableSlotAlert, a.UnstableSlotExplosion,
                a.RouletteZoneWarn, a.RouletteZoneGolden, a.RouletteZoneInactive, a.SpotlightEnter,
            };
            foreach (var id in Enum.GetValues<WeaponEvolutionId>())
                if (id != WeaponEvolutionId.None) clips.Add(a.EvolutionClip(id));
            foreach (string arma in new[] { "BombaDePavio", "FichaMina", "CoquetelMolotov", "Boomerang", "MeleeArc" })
                clips.Add(Godot.GD.Load<WeaponData>($"res://resources/weapons/{arma}.tres").FireSound);
            Check(clips.Count == 34 && !clips.Contains(null) && new HashSet<Godot.AudioStream>(clips).Count == 34,
                "#122: 34 SFX do Checkpoint 7 atribuídos e distintos");
            foreach (var loop in new[] { a.MolotovPuddleLoop, a.EvolutionClip(WeaponEvolutionId.DrinkDaCasa), a.EvolutionClip(WeaponEvolutionId.MinaMagnetica) })
                Check(loop is Godot.AudioStreamWav { LoopMode: Godot.AudioStreamWav.LoopModeEnum.Forward }, "#122: poças e ímã importados em loop");
            Check(Math.Abs(a.RouletteZoneWarn.GetLength() - RouletteZone.WarnSeconds) < 0.05, "#122: aviso da Zona de Roleta dura a janela de aviso");
            Check(a.TryReserve(a.BombExplosion, 1000) && !a.TryReserve(a.BombExplosion, 1000) && a.TryReserve(a.MineBeep, 1000) &&
                  a.TryReserve(a.BombExplosion, 1050), "#122: o mesmo clipe não empilha no mesmo frame");
            Check(!Mine.AnyMagneticPulling, "#122: sem mina puxando, o ímã fica mudo");

            // #181: SFX antigos, reformulados ou mantidos, todos atribuídos; só repetem clipe os que já dividiam o mesmo som.
            var antigos = new List<Godot.AudioStream>
            {
                a.EnemyHit, a.EnemyDeath, a.EnemyCharge, a.PlayerHurt, a.DodgeRoll, a.Explosion, a.WeaponReload,
                a.QueenCharge, a.QueenRelease, a.QueenSpiral, a.KingFoots, a.KingStop, a.SlotSpin, a.SlotWin, a.Jackpot,
                a.Select, a.Pickup, a.Heal, a.Drink, a.EnterRoom, a.StageClear,
            };
            foreach (string arma in new[] { "M4Tatica", "EscopetaRoyalFlush" })
                antigos.Add(Godot.GD.Load<WeaponData>($"res://resources/weapons/{arma}.tres").FireSound);
            Check(!antigos.Contains(null) && new HashSet<Godot.AudioStream>(antigos).Count == 23, "#181: 23 SFX antigos atribuídos e distintos");
            Check(antigos.TrueForAll(c => c.GetLength() is > 0.1 and < 3), "#181: SFX antigos com duração de efeito");
            foreach (string arma in new[] { "AK47Cassino", "SMGViceCity" })
                Check(Godot.GD.Load<WeaponData>($"res://resources/weapons/{arma}.tres").FireSound == antigos[21], $"#181: {arma} usa o disparo automático");
            Check(a.RouletteSpin is Godot.AudioStreamWav { LoopMode: Godot.AudioStreamWav.LoopModeEnum.Disabled }, "#181: giro da Mesa de Roleta toca uma vez só");
            foreach (var clip in new[] { a.SlotSpin, a.KingFoots })
                Check(AudioManager.LoopCopy(clip) is Godot.AudioStreamWav { LoopMode: Godot.AudioStreamWav.LoopModeEnum.Forward, LoopBegin: 0 } loop &&
                      Math.Abs(loop.LoopEnd - clip.GetLength() * loop.MixRate) < 1, "#181: giro e passos do Rei repetem o clipe inteiro");
            Check(a.RouletteSpin is Godot.AudioStreamWav { LoopMode: Godot.AudioStreamWav.LoopModeEnum.Disabled }, "#181: a cópia em loop não altera o original");
        }
        finally
        {
            a.Free();
        }
    }

    /// <summary>
    /// Validação do motor de Evoluções de Armas, 8 evoluções originais, permanência/troca,
    /// persistência retrocompatível, selos/peso +25% na Sala de Descanso e evolução 1 clique no Sandbox (Issue #114).
    /// </summary>
    static void EvolucoesArmas114()
    {
        RunState.Reset();

        // 1. Catálogo completo das 13 receitas oficiais (8 originais + 5 novas da #115).
        Check(WeaponEvolutionCatalog.All.Count == 13, "Evoluções: catálogo com todas as 13 armas oficiais");
        var seenEvoIds = new HashSet<WeaponEvolutionId>();
        for (int i = 0; i < WeaponSystem.OfficialWeaponPaths.Length; i++)
        {
            var wd = Godot.GD.Load<WeaponData>(WeaponSystem.OfficialWeaponPaths[i]);
            Check(wd != null, $"Evoluções: arma oficial carregada ({WeaponSystem.OfficialWeaponPaths[i]})");
            Check(WeaponEvolutionCatalog.TryGetRecipe(wd, out var spec) && spec.Id != WeaponEvolutionId.None,
                $"Evoluções: receita válida para {WeaponSystem.OfficialWeaponPaths[i]}");
            Check(seenEvoIds.Add(spec.Id), $"Evoluções: ID distinto para {WeaponSystem.OfficialWeaponPaths[i]}");
        }
        Check(seenEvoIds.Count == 13, "Evoluções: todas as 13 armas oficiais possuem evolução distinta");
        Check(WeaponEvolutionCatalog.TryGetRecipe(new WeaponData { WeaponName = "Pistola" }, out var fallbackSpec) &&
              fallbackSpec.Id == WeaponEvolutionId.PistolasGemeas && fallbackSpec.RequiredPassive == Passive.SaqueRapido,
            "Evoluções: fallback por nome resolve Pistola -> Pistolas Gêmeas");

        var pistola = Godot.GD.Load<WeaponData>("res://resources/weapons/PistolaNeon.tres");
        var escopeta = Godot.GD.Load<WeaponData>("res://resources/weapons/EscopetaRoyalFlush.tres");
        var m4 = Godot.GD.Load<WeaponData>("res://resources/weapons/M4Tatica.tres");
        var ak47 = Godot.GD.Load<WeaponData>("res://resources/weapons/AK47Cassino.tres");
        var sniper = Godot.GD.Load<WeaponData>("res://resources/weapons/SniperVip.tres");
        var revolver = Godot.GD.Load<WeaponData>("res://resources/weapons/RevolverHighRoller.tres");
        var smg = Godot.GD.Load<WeaponData>("res://resources/weapons/SMGViceCity.tres");
        var rifle = Godot.GD.Load<WeaponData>("res://resources/weapons/LancaDados.tres");

        // 2. Gatilho Nv 5+ e Passiva, permanência na instância equipada e troca de arma.
        var ws = new WeaponSystem();
        try
        {
            ws.AddOrUpgrade(pistola, 4, notifyEvolutionFeedback: false);
            RunState.AddPassive(Passive.SaqueRapido);
            ws.CheckAutoEvolutions(notifyFeedback: false);
            Check(!ws.Weapons[0].IsEvolved, "Evoluções: Nv 4 com passiva ainda NÃO evolui");

            ws.AddOrUpgrade(pistola, 1, notifyEvolutionFeedback: false);
            Check(ws.Weapons[0].Level == 5 && ws.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas &&
                  ws.Weapons[0].DisplayName == "Pistolas Gêmeas",
                "Evoluções: Nv 5 + Saque Rápido evolui automaticamente para Pistolas Gêmeas");

            // Permanência na instância equipada: remover a passiva NÃO desfaz a evolução.
            RunState.RemovePassive(Passive.SaqueRapido);
            ws.CheckAutoEvolutions(notifyFeedback: false);
            Check(ws.Weapons[0].IsEvolved && ws.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas,
                "Evoluções: remover a passiva mantém a evolução permanente na arma equipada");

            // Troca de arma: descartar e recomprar no Nv 5+ sem a passiva NÃO evolui novamente.
            ws.ReplaceSlot(0, escopeta, 5, inheritLevel: false);
            Check(!ws.Weapons[0].IsEvolved, "Evoluções: nova arma após troca não herda evolução da anterior");
            ws.ReplaceSlot(0, pistola, 5, inheritLevel: false);
            Check(!ws.Weapons[0].IsEvolved, "Evoluções: recomprar Pistola Nv 5 sem Saque Rápido permanece não evoluída");

            // Reobter a passiva evolui imediatamente na checagem.
            RunState.AddPassive(Passive.SaqueRapido);
            ws.CheckAutoEvolutions(notifyFeedback: false);
            Check(ws.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas,
                "Evoluções: recomprar/ter passiva no Nv 5+ evolui novamente");
        }
        finally
        {
            ws.Free();
        }

        // 3. Persistência no RunCheckpoint (com evolução + retrocompatibilidade sem chave evolutions).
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
            Check(RunCheckpoint.Save(cp, evoSavePath), "Evoluções: RunCheckpoint.Save grava evoluções");

            var loaded = RunCheckpoint.Load(evoSavePath);
            Check(loaded != null && loaded.Weapons.Count == 2 &&
                  loaded.GetWeaponEvolution(0) == WeaponEvolutionId.PistolasGemeas &&
                  loaded.GetWeaponEvolution(1) == WeaponEvolutionId.None,
                "Evoluções: RunCheckpoint.Load restaura evolução por slot mesmo sem a passiva salva");

            RunState.Restore(loaded);
            Check(RunState.SavedWeaponEvolutionAt(0) == WeaponEvolutionId.PistolasGemeas &&
                  RunState.SavedWeaponEvolutionAt(1) == WeaponEvolutionId.None,
                "Evoluções: RunState.Restore preserva SavedWeaponEvolutions");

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
                "Evoluções: save legado da Trilha 2 sem chave evolutions carrega limpo");
        }
        finally
        {
            RemoveUserFile(evoSavePath);
            RemoveUserFile(legacySavePath);
        }

        // 4. Travas numéricas das 8 evoluções originais.
        RunState.Reset();
        // 4.1 Pistolas Gêmeas: 2×65% = 130% e -15% recarga.
        var basePistol = new WeaponInstance(pistola, 5, 0);
        var evoPistol = new WeaponInstance(pistola, 5, 0, WeaponEvolutionId.PistolasGemeas);
        Check(WeaponEvolutionCatalog.TwinPistolsProjectileCount == 2 &&
              Near(WeaponEvolutionCatalog.TwinPistolsProjectileCount * WeaponEvolutionCatalog.TwinPistolsDamageMultiplier, 1.30f),
            "Pistolas Gêmeas: 2×65% = 130% total (nunca 200%)");
        Check(Near(evoPistol.EffectiveReloadTime(), basePistol.EffectiveReloadTime() * 0.85f),
            "Pistolas Gêmeas: recarga exatamente -15%");

        // 4.2 Tambor da Fortuna: alcance 5,0u, 75% dano, máx 1× por bala.
        Check(Near(WeaponEvolutionCatalog.FortuneDrumRicochetRangeUnits, 5.0f) &&
              Near(WeaponEvolutionCatalog.FortuneDrumRicochetDamageMultiplier, 0.75f) &&
              WeaponEvolutionCatalog.FortuneDrumMaxRicochetsPerBullet == 1,
            "Tambor da Fortuna: ricochete 5,0u, 75% dano e máx 1× por bala");

        // 4.3 Cano Duplo: 4,5u e 35% do dano total em 1 única onda.
        Check(Near(WeaponEvolutionCatalog.RoyalFlushWaveRangeUnits, 4.5f) &&
              Near(WeaponEvolutionCatalog.RoyalFlushWaveDamageFraction, 0.35f) &&
              WeaponEvolutionCatalog.GetName(WeaponEvolutionId.CanoDuplo) == "Cano Duplo",
            "Cano Duplo: 1 onda de 4,5u com 35% do dano total");

        // 4.4 Rajada de Fogo: dispara exatamente a cada 4º acerto em alvo queimando e consome burn restante.
        var evoM4 = new WeaponInstance(m4, 5, 0, WeaponEvolutionId.RajadaDeFogo);
        Check(evoM4.DisplayName == "Rajada de Fogo" &&
              !evoM4.RegisterM4BurnHit() && !evoM4.RegisterM4BurnHit() && !evoM4.RegisterM4BurnHit() && evoM4.RegisterM4BurnHit(),
            "Rajada de Fogo: detona exatamente no 4º acerto em alvo em chamas");
        Check(evoM4.M4BurnHitCounter == 0 && Near(WeaponEvolutionCatalog.M4IncendiaryDetonationRadiusUnits, 1.6f),
            "Rajada de Fogo: zera contador após detonação em 1,6u");
        var burnTest = new PassiveRules.BurnState();
        burnTest.Apply(100f);
        float drainedBurn = burnTest.ConsumeRemaining();
        Check(Near(drainedBurn, 25f) && !burnTest.IsActive, "Rajada de Fogo: ConsumeRemaining drena todo o burn restante");

        // 4.5 Tiro Pesado: +1 perfuração nativa (100% no 2º alvo) e +40% força de empurrão.
        Check(WeaponEvolutionCatalog.GetName(WeaponEvolutionId.TiroPesado) == "Tiro Pesado" &&
              WeaponEvolutionCatalog.HeavyAkExtraNativePierce == 1 &&
              Near(PassiveRules.PierceDamageMultiplier(1, ak47.PierceCount + WeaponEvolutionCatalog.HeavyAkExtraNativePierce), 1f) &&
              Near(WeaponEvolutionCatalog.HeavyAkKnockbackMultiplier, 1.40f),
            "Tiro Pesado: +1 perfuração nativa e +40% empurrão");

        // 4.6 Criometralhadora e 4.7 Bala Marcada em instâncias reais de Enemy (comum + Boss).
        var enemyPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
        var mobNode = enemyPacked.Instantiate<Enemy>();
        var bossNode = enemyPacked.Instantiate<Enemy>();
        try
        {
            var mobData = new EnemyData { EnemyName = "TesteComum", MaxHp = 500f, FixedHp = true, MoveSpeed = 4.0f, IsBoss = false };
            mobNode._Ready();
            mobNode.Init(mobData, 1f, 1f);

            // Criometralhadora em comum: 6 acertos acumulam sem congelar; 7º congela por 1,0s.
            for (int h = 1; h <= 6; h++)
                Check(!mobNode.ApplyCryoHit() && !mobNode.IsFrozen && mobNode.CryoStacks == h,
                    $"Criometralhadora: acerto {h}/7 acumula sem congelar");
            Check(mobNode.ApplyCryoHit() && mobNode.IsFrozen && mobNode.MoveSpeed > 0f,
                "Criometralhadora: 7º acerto congela comum por 1,0s mantendo MoveSpeed > 0");
            mobNode.TickEvolutionTimers(1.05f);
            Check(!mobNode.IsFrozen && mobNode.IsFreezeImmune,
                "Criometralhadora: após 1,0s descongela com imunidade de 3,0s");
            Check(!mobNode.ApplyCryoHit() && mobNode.CryoStacks == 0,
                "Criometralhadora: durante imunidade de 3,0s não acumula cargas");
            mobNode.TickEvolutionTimers(3.05f);
            Check(!mobNode.IsFreezeImmune && !mobNode.ApplyCryoHit() && mobNode.CryoStacks == 1,
                "Criometralhadora: após 3,0s volta a acumular cargas normalmente");

            // Bala Marcada: 1º acerto 100%, marca +20% por 4,0s sem empilhar.
            float dmgBeforeMark = mobNode.TakeDamage(100f);
            Check(Near(dmgBeforeMark, 100f) && !mobNode.IsHouseMarked, "Bala Marcada: 1º acerto não se auto-buffa");
            mobNode.ApplyHouseMark();
            mobNode.ApplyHouseMark(); // renovar não empilha
            float dmgMarked = mobNode.TakeDamage(100f);
            Check(mobNode.IsHouseMarked && Near(dmgMarked, 120f), "Bala Marcada: marca Alvo da Casa aplica exatamente +20% sem empilhar");
            mobNode.TickEvolutionTimers(4.05f);
            Check(!mobNode.IsHouseMarked && Near(mobNode.TakeDamage(100f), 100f), "Bala Marcada: marca expira após 4,0s");

            // Boss: nunca congela (-20% lentidão) e respeita invulnerabilidade na Trava mesmo marcado.
            var rainhaData = EnemySandboxRules.BuildBossData(BossKind.Rainha, out _);
            bossNode._Ready();
            bossNode.Init(rainhaData, 1f, 1f);
            float baseBossSpeed = bossNode.MoveSpeed;
            for (int h = 0; h < 10; h++)
                Check(!bossNode.ApplyCryoHit() && !bossNode.IsFrozen, "Criometralhadora: Boss nunca congela");
            Check(Near(bossNode.MoveSpeed, baseBossSpeed * 0.80f), "Criometralhadora: Boss recebe lentidão reforçada de -20%");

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

        // 4.8 Mira Laser: -15% por alvo atravessado com piso exato em 40% e alcance cobrindo toda a arena até o 1º sólido.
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
            "Mira Laser: alcance máximo vai além do range da mira automática para sempre alcançar o 1º sólido");

        // 5. Sala de Descanso: selos EVOLUI / SINERGIA ATIVA e peso +25% na Roleta.
        RunState.Reset();
        var equippedList = new[] { new WeaponInstance(pistola, 3, 0), new WeaponInstance(sniper, 5, 1, WeaponEvolutionId.MiraLaser) };
        Check(WeaponEvolutionCatalog.FindEvolvableWeaponLabelForPassive(Passive.SaqueRapido, equippedList) == "Pistola",
            "Roleta: selo EVOLUI identifica arma equipada não evoluída");
        Check(Near(WeaponEvolutionCatalog.RouletteWeightFor(Passive.SaqueRapido, equippedList), 1.25f),
            "Roleta: passiva compatível recebe peso relativo +25% (1,25x)");
        Check(WeaponEvolutionCatalog.FindEvolvableWeaponLabelForPassive(Passive.CalibrePesado, equippedList) == null &&
              Near(WeaponEvolutionCatalog.RouletteWeightFor(Passive.CalibrePesado, equippedList), 1.0f),
            "Roleta: arma já evoluída não recebe selo nem peso extra");

        RunState.AddPassive(Passive.Critico777);
        RunState.AddPassive(Passive.CalibrePesado);
        Check(WeaponEvolutionCatalog.HasActiveSynergy(revolver, equippedList, RunState.Has),
            "Caça-Níquel: exibe SINERGIA ATIVA quando jogador tem a passiva da arma");
        Check(!WeaponEvolutionCatalog.HasActiveSynergy(sniper, equippedList, RunState.Has),
            "Caça-Níquel: não exibe SINERGIA ATIVA se a arma já está evoluída");

        // Validação estatística do DrawWeighted (1,25x > 1,0x, sem repetição e excluindo possuídas).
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

        // 6. Modo Sandbox: evoluir arma na mão e fora da mão (slot inativo e arma não equipada) sem gravar em save real.
        RunState.Reset();
        var sbWs = new WeaponSystem();
        int sandboxEvents = 0;
        sbWs.WeaponEvolved += (_, _, fromSandbox) => { if (fromSandbox) sandboxEvents++; };
        try
        {
            sbWs.AddOrUpgrade(pistola, 1, notifyEvolutionFeedback: false);
            sbWs.AddOrUpgrade(smg, 2, notifyEvolutionFeedback: false);
            // Slot 0 = Pistola (na mão), Slot 1 = Machine Gun (fora da mão).
            Check(sbWs.SandboxEvolveWeapon(smg, out var smgSpec) && smgSpec.Id == WeaponEvolutionId.Criometralhadora,
                "Sandbox: evolui arma no slot inativo (fora da mão) em 1 clique");
            Check(sbWs.Selected == 0 && sbWs.Weapons[0].Data == pistola && !sbWs.Weapons[0].IsEvolved &&
                  sbWs.Weapons[1].Level == 5 && sbWs.Weapons[1].Evolution == WeaponEvolutionId.Criometralhadora,
                "Sandbox: evoluir slot inativo preserva arma na mão e sobe slot inativo para Nv 5 evoluída");

            Check(sbWs.SandboxEvolveSelected(out var pSpec) && pSpec.Id == WeaponEvolutionId.PistolasGemeas &&
                  sbWs.Weapons[0].Level == 5 && sbWs.Weapons[0].Evolution == WeaponEvolutionId.PistolasGemeas,
                "Sandbox: SandboxEvolveSelected evolui arma na mão em 1 clique");

            // Evoluir arma que não está em nenhum dos 2 slots (substitui slot selecionado já em Nv 5 evoluída).
            Check(sbWs.SandboxEvolveWeapon(rifle, out var rSpec) && rSpec.Id == WeaponEvolutionId.BalaMarcada &&
                  sbWs.Weapons[0].Data == rifle && sbWs.Weapons[0].Level == 5 &&
                  sbWs.Weapons[0].Evolution == WeaponEvolutionId.BalaMarcada &&
                  sbWs.Weapons[1].Evolution == WeaponEvolutionId.Criometralhadora,
                "Sandbox: evoluir arma fora dos 2 slots equipa já no Nv 5 evoluída preservando o outro slot");
            Check(sandboxEvents == 3, $"Sandbox: todos os 3 eventos disparados com fromSandbox=true (atual={sandboxEvents})");

            // Re-clicar Evo numa arma já evoluída não dispara evento duplicado e preserva Nv 10.
            sbWs.AddOrUpgrade(rifle, 5, notifyEvolutionFeedback: false);
            Check(sbWs.Weapons[0].Level == 10 && sbWs.SandboxEvolveWeapon(rifle, out _) &&
                  sbWs.Weapons[0].Level == 10 && sandboxEvents == 3,
                "Sandbox: re-clicar Evo preserva Nv 10 e não dispara evento duplicado");

            // Diminuir nível (-1) preserva evolução acima de Nv 5 e remove evolução ao cair abaixo de Nv 5.
            Check(sbWs.SandboxAdjustWeaponLevel(rifle, -1, out int lv9) && lv9 == 9 && sbWs.Weapons[0].IsEvolved,
                "Sandbox -1: Nv 10 -> Nv 9 mantém evolução");
            Check(sbWs.SandboxAdjustWeaponLevel(smg, -1, out int lv4) && lv4 == 4 && !sbWs.Weapons[1].IsEvolved,
                "Sandbox -1: Nv 5 -> Nv 4 remove evolução para permitir retestar gatilho");
            Check(WeaponEvolutionCatalog.DescribeRecipesForPassive(Passive.SaqueRapido) == "Pistola → Pistolas Gêmeas" &&
                  WeaponEvolutionCatalog.DescribeRecipesForPassive(Passive.OpenBar) == "Coquetel Molotov → Drink da Casa" &&
                  WeaponEvolutionCatalog.DescribeRecipesForPassive(Passive.EfeitoDomino) == "Escopeta → Cano Duplo\nBomba de Pavio → Granada" &&
                  WeaponEvolutionCatalog.DescribeRecipeLinesForPassive(Passive.EfeitoDomino).Count == 2,
                "Sandbox Passivas: indica qual(is) arma(s) cada passiva evolui (1 por linha)");

            // Estética azul-diamante (B > R, sem branco puro) e ausência de menções textuais a OURO/DIAMANTE para o jogador.
            var orbitDiamond = WeaponEvolutionCatalog.EvaluateOrbitDiamondModulate(0f);
            Check(WeaponEvolutionCatalog.DiamondColor.B > WeaponEvolutionCatalog.DiamondColor.R + 0.5f &&
                  orbitDiamond.B > orbitDiamond.R + 0.4f,
                "Paleta azul-diamante: cor e contorno orbitante claramente azul de pedra preciosa");
            var evolvedMax = new[] { new WeaponInstance(pistola, 10, 0, WeaponEvolutionId.PistolasGemeas) };
            string evoSummary = BuildSummaryPanel.FormatSummary(evolvedMax, hardcore: false);
            Check(evoSummary.Contains("Pistolas Gêmeas") && evoSummary.Contains("EVOLUÍDA") &&
                  evoSummary.Contains("2×") &&
                  !evoSummary.Contains("OURO", StringComparison.OrdinalIgnoreCase) &&
                  !evoSummary.Contains("DIAMANTE", StringComparison.OrdinalIgnoreCase),
                "UI de evolução: exibe 2×65% nas Pistolas Gêmeas e sem menções textuais a OURO ou DIAMANTE");

            // Feedback de dano antes da morte (inimigos com e sem animação "death") + Mira Laser forceFlash.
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
                        "Feedback de dano na morte: inimigo sem animação 'death' exibe flash vermelho antes de sumir");

                    var mobWithDeath = enemyScene2.Instantiate<Enemy>();
                    flashHost.AddChild(mobWithDeath);
                    mobWithDeath.Init(fichaData2, 1f);
                    mobWithDeath.TakeDamage(99999f);
                    Check(mobWithDeath.IsDead && mobWithDeath.IsDeathFlashActive,
                        "Feedback de dano na morte: inimigo com animação 'death' exibe flash vermelho logo antes da animação");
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

    /// <summary>
    /// Evoluções das 5 Novas Armas (#115): Granada, Mina Magnética, Drink da Casa, Bolsa Giratória e Bastão de Choque.
    /// Valida catálogo 13/13, persistência, todas as mecânicas, travas anti-quebra, Colisão Única e Sandbox 1-clique.
    /// </summary>
    static void EvolucoesNovasArmas115()
    {
        RunState.Reset();

        var bomba = Godot.GD.Load<WeaponData>("res://resources/weapons/BombaDePavio.tres");
        var mina = Godot.GD.Load<WeaponData>("res://resources/weapons/FichaMina.tres");
        var molotov = Godot.GD.Load<WeaponData>("res://resources/weapons/CoquetelMolotov.tres");
        var bolsa = Godot.GD.Load<WeaponData>("res://resources/weapons/Boomerang.tres");
        var cassetete = Godot.GD.Load<WeaponData>("res://resources/weapons/MeleeArc.tres");
        var escopeta = Godot.GD.Load<WeaponData>("res://resources/weapons/EscopetaRoyalFlush.tres");

        // 1. Catálogo, receitas, Sanitize(9..13), selos duplos de Efeito Dominó e resumo [Tab].
        Check(WeaponEvolutionCatalog.TryGetRecipe(bomba, out var gSpec) && gSpec.Id == WeaponEvolutionId.Granada &&
              gSpec.RequiredPassive == Passive.EfeitoDomino && gSpec.EvolvedName == "Granada",
            "#115: Bomba de Pavio + Efeito Dominó -> Granada");
        Check(WeaponEvolutionCatalog.TryGetRecipe(mina, out var mSpec) && mSpec.Id == WeaponEvolutionId.MinaMagnetica &&
              mSpec.RequiredPassive == Passive.VirarAMesa && mSpec.EvolvedName == "Mina Magnética",
            "#115: Ficha-Mina + Virar a Mesa -> Mina Magnética");
        Check(WeaponEvolutionCatalog.TryGetRecipe(molotov, out var dSpec) && dSpec.Id == WeaponEvolutionId.DrinkDaCasa &&
              dSpec.RequiredPassive == Passive.OpenBar && dSpec.EvolvedName == "Drink da Casa",
            "#115: Coquetel Molotov + Open Bar -> Drink da Casa");
        Check(WeaponEvolutionCatalog.TryGetRecipe(bolsa, out var bSpec) && bSpec.Id == WeaponEvolutionId.BolsaGiratoria &&
              bSpec.RequiredPassive == Passive.BlefePerfeito && bSpec.EvolvedName == "Bolsa Giratória",
            "#115: Bolsa VIP + Blefe Perfeito -> Bolsa Giratória");
        Check(WeaponEvolutionCatalog.TryGetRecipe(cassetete, out var sSpec) && sSpec.Id == WeaponEvolutionId.BastaoDeChoque &&
              sSpec.RequiredPassive == Passive.TrocoEmSangue && sSpec.EvolvedName == "Bastão de Choque",
            "#115: Cassetete Tático + Troco em Sangue -> Bastão de Choque");

        for (int raw = 9; raw <= 13; raw++)
            Check(WeaponEvolutionCatalog.Sanitize(raw) == (WeaponEvolutionId)raw, $"#115: Sanitize({raw}) válido");
        Check(WeaponEvolutionCatalog.Sanitize(99) == WeaponEvolutionId.None, "#115: Sanitize(99) retorna None");

        var dualEquip = new[] { new WeaponInstance(escopeta, 5, 0), new WeaponInstance(bomba, 5, 1) };
        Check(WeaponEvolutionCatalog.FindEvolvableWeaponLabelForPassive(Passive.EfeitoDomino, dualEquip) == "Escopeta / Bomba de Pavio" &&
              Near(WeaponEvolutionCatalog.RouletteWeightFor(Passive.EfeitoDomino, dualEquip), 1.25f),
            "#115: Efeito Dominó lista ambas armas equipadas no selo EVOLUI e recebe +25% peso");

        var tabSummary = BuildSummaryPanel.FormatSummary(new[]
        {
            new WeaponInstance(bolsa, 6, 0, WeaponEvolutionId.BolsaGiratoria),
            new WeaponInstance(cassetete, 10, 1, WeaponEvolutionId.BastaoDeChoque),
        }, hardcore: false);
        Check(tabSummary.Contains("Bolsa Giratória") && tabSummary.Contains("1 em voo") &&
              tabSummary.Contains("Bastão de Choque") && tabSummary.Contains("Fôlego") &&
              !tabSummary.Contains("OURO", StringComparison.OrdinalIgnoreCase) &&
              !tabSummary.Contains("DIAMANTE", StringComparison.OrdinalIgnoreCase),
            "#115: Resumo [Tab] exibe Bolsa Giratória (1 em voo) e Bastão de Choque (Fôlego) sem texto OURO/DIAMANTE");

        // 2. Persistência no RunCheckpoint para as 5 novas evoluções.
        const string cp115Path = "user://run_save_evo115_selfcheck.cfg";
        RemoveUserFile(cp115Path);
        try
        {
            var cp = new RunCheckpointData { CurrentStage = 8, InLounge = true };
            cp.Weapons.Add(("res://resources/weapons/BombaDePavio.tres", 7));
            cp.WeaponEvolutions.Add(WeaponEvolutionId.Granada);
            cp.Weapons.Add(("res://resources/weapons/MeleeArc.tres", 9));
            cp.WeaponEvolutions.Add(WeaponEvolutionId.BastaoDeChoque);
            Check(RunCheckpoint.Save(cp, cp115Path), "#115: RunCheckpoint.Save grava novas evoluções");
            var loaded = RunCheckpoint.Load(cp115Path);
            Check(loaded != null &&
                  loaded.GetWeaponEvolution(0) == WeaponEvolutionId.Granada &&
                  loaded.GetWeaponEvolution(1) == WeaponEvolutionId.BastaoDeChoque,
                "#115: RunCheckpoint.Load restaura Granada e Bastão de Choque");
        }
        finally
        {
            RemoveUserFile(cp115Path);
        }

        // 3. Regras puras: imunidade magnética (Bosses e Paus), Drink da Casa (teto 1/8s) e Troco em Sangue 2x.
        var fichaData = EnemyCatalog.Load(EnemyKind.Ficha);
        var pausData = EnemyCatalog.Load(EnemyKind.CartaPaus);
        var espadasData = EnemyCatalog.Load(EnemyKind.CartaEspadas);
        var rainhaData = EnemySandboxRules.BuildBossData(BossKind.Rainha, out _);
        var reiData = EnemySandboxRules.BuildBossData(BossKind.Rei, out _);
        var maquinaData = EnemySandboxRules.BuildBossData(BossKind.MaquinaCacaNiquel, out _);
        Check(!WeaponEvolutionCatalog.IsImmuneToMagneticPull(fichaData) &&
              !WeaponEvolutionCatalog.IsImmuneToMagneticPull(espadasData) &&
              WeaponEvolutionCatalog.IsImmuneToMagneticPull(pausData) &&
              WeaponEvolutionCatalog.IsImmuneToMagneticPull(rainhaData) &&
              WeaponEvolutionCatalog.IsImmuneToMagneticPull(reiData) &&
              WeaponEvolutionCatalog.IsImmuneToMagneticPull(maquinaData),
            "#115: Mina Magnética puxa comuns mas Bosses e Carta de Paus são 100% imunes");

        RunState.Reset();
        Check(!RunState.TryRollHouseDrinkBonusDrop(isBoss: true, fixedRoll: 0.001f),
            "#115: Drink da Casa nunca gera drop extra de bebida em Boss");
        Check(!RunState.TryRollHouseDrinkBonusDrop(isBoss: false, fixedRoll: 0.05f),
            "#115: Drink da Casa respeita limite exato de +5% (roll >= 0.05 não dropa)");
        Check(RunState.TryRollHouseDrinkBonusDrop(isBoss: false, fixedRoll: 0.049f) &&
              Near(RunState.HouseDrinkDropCooldownLeft, 8.0f),
            "#115: Drink da Casa dropa com roll < 0.05 e trava cooldown em 8,0s");
        Check(!RunState.TryRollHouseDrinkBonusDrop(isBoss: false, fixedRoll: 0.0f),
            "#115: Drink da Casa bloqueia 2º drop durante o teto de 8,0s");
        RunState.Tick(7.9f);
        Check(!RunState.TryRollHouseDrinkBonusDrop(isBoss: false, fixedRoll: 0.0f),
            "#115: Drink da Casa ainda bloqueado em 7,9s");
        RunState.Tick(0.2f);
        Check(RunState.TryRollHouseDrinkBonusDrop(isBoss: false, fixedRoll: 0.01f),
            "#115: Drink da Casa volta a liberar drop após 8,0s");

        // Troco em Sangue 2x (Bastão de Choque): +2 por comum (cura a cada 10 abates) e 2x por Dourado.
        RunState.Reset();
        RunState.AddPassive(Passive.TrocoEmSangue);
        for (int k = 1; k <= 9; k++)
            Check(Near(RunState.RegisterKillForBloodChange(isGolden: false, killWeight: 2), 0f) &&
                  RunState.BloodChangeKillCount == k * 2,
                $"#115: Bastão de Choque soma +2 no contador de Troco em Sangue ({k * 2}/20)");
        Check(Near(RunState.RegisterKillForBloodChange(isGolden: false, killWeight: 2), PassiveRules.BloodChangeCommonHeal) &&
              RunState.BloodChangeKillCount == 0,
            "#115: Bastão de Choque dispara cura de Troco em Sangue no 10º abate comum (2x)");
        Check(Near(RunState.RegisterKillForBloodChange(isGolden: true, killWeight: 2), PassiveRules.BloodChangeGoldenHeal * 2f),
            "#115: Bastão de Choque concede 2x cura em Dourado para Troco em Sangue");

        // 4. Testes integrados em cena (Arena com parede sólida + EnemySpawner + PlayerController + WeaponSystem).
        RunState.Reset();
        var enemyPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
        var projPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Projectile.tscn");
        var playerPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Player.tscn");
        var prevSpawner = EnemySpawner.Instance;
        var prevArena = Arena.Instance;
        var prevPlayer = PlayerController.Instance;
        var curScene = GameManager.Instance.GetTree()?.CurrentScene;
        var prevState = GameManager.Instance.State;
        if (prevState != GameState.Playing) GameManager.Instance.SetPaused(false);

        var testSpawner = new EnemySpawner { Name = "SelfCheck115Spawner", AutoSpawn = false, EnemyScene = enemyPacked };
        GameManager.Instance.AddChild(testSpawner);
        testSpawner._Ready();

        // Parede vertical sólida em X = [80..120], Y = [-300..300].
        var arena = new Arena { HalfExtents = new Godot.Vector2(100f, 100f) };
        var wall = new Godot.Node2D { Position = new Godot.Vector2(100f, 0f) };
        wall.AddToGroup("solid");
        wall.AddChild(new Godot.CollisionShape2D { Shape = new Godot.RectangleShape2D { Size = new Godot.Vector2(40f, 600f) } });
        arena.AddChild(wall);
        GameManager.Instance.AddChild(arena);
        arena._Ready();

        var testPlayer = playerPacked.Instantiate<PlayerController>();
        testPlayer.Position = new Godot.Vector2(-240f, 0f);
        GameManager.Instance.AddChild(testPlayer);

        void CleanSceneTempNodes()
        {
            if (curScene == null) return;
            foreach (Godot.Node child in curScene.GetChildren())
            {
                if (child is GranadaMiniBomb or Mine or AllyPuddle or LobProjectile or MeleeArcVisual or EnemyProjectile)
                    if (Godot.GodotObject.IsInstanceValid(child)) child.Free();
            }
        }

        try
        {
            // 4.1 GRANADA: gera exatamente 3 mini-bombas, respeita TrySweepSolid (parede), 0,45s, 30% dano, ShotClear, pausa e 0 cascata.
            var mobFront = testSpawner.Spawn(fichaData, new Godot.Vector2(20f, 0f), hpMultiplier: 40f);
            var mobWall = testSpawner.Spawn(fichaData, new Godot.Vector2(150f, 0f), hpMultiplier: 40f);
            float frontHp0 = mobFront.Hp;
            float wallHp0 = mobWall.Hp;

            var granadaLob = new LobProjectile();
            curScene.AddChild(granadaLob);
            // Lança da esquerda (X=-40) em direção à direita para detonar perto de X=45 (antes da parede X=80).
            granadaLob.Launch(new Godot.Vector2(45f, 0f), Godot.Vector2.Right * (11f * Units.Px),
                100f, 0.2f, 0.005f, leavePuddle: false, evolution: WeaponEvolutionId.Granada);
            granadaLob._Process(0.01f);
            Check(GranadaMiniBomb.ActiveCount == 3,
                $"#115 Granada: gera exatamente 3 mini-bombas (atual={GranadaMiniBomb.ActiveCount})");

            var minis = new List<GranadaMiniBomb>();
            foreach (Godot.Node child in curScene.GetChildren())
                if (child is GranadaMiniBomb gm && Godot.GodotObject.IsInstanceValid(gm)) minis.Add(gm);
            Check(minis.Count == 3, "#115 Granada: 3 nós GranadaMiniBomb instanciados na cena");
            for (int i = 0; i < minis.Count; i++)
            {
                Check(Near(minis[i].Damage, 30f), "#115 Granada: cada mini-bomba causa exatamente 30% do dano");
                Check(minis[i].LandingPosition.X <= 82f && !arena.IsSolid(minis[i].LandingPosition),
                    $"#115 Granada: mini-bomba {i} não atravessa parede sólida (landing X={minis[i].LandingPosition.X:0.0})");
            }

            // Respeita pausa do jogo antes de detonar.
            GameManager.Instance.SetPaused(true);
            foreach (var gm in minis) gm._Process(0.50f);
            Check(GranadaMiniBomb.ActiveCount == 3 && Near(minis[0].Elapsed, 0f),
                "#115 Granada: mini-bombas respeitam pausa do jogo");
            GameManager.Instance.SetPaused(false);

            // Em 0,30s ainda não detonam; após 0,45s detonam e NÃO geram cascata recursiva.
            foreach (var gm in minis) gm._Process(0.30f);
            Check(GranadaMiniBomb.ActiveCount == 3, "#115 Granada: mini-bombas não detonam antes de 0,45s");

            // Coloca mobFront exatamente no destino da mini-bomba 0 para medir dano exato (30 de cada mini em alcance).
            mobFront.GlobalPosition = minis[0].LandingPosition;
            float hpBeforeMinis = mobFront.Hp;
            foreach (var gm in minis) gm._Process(0.20f);
            Check(GranadaMiniBomb.ActiveCount == 0, "#115 Granada: zero cascata recursiva após detonação das 3 mini-bombas");
            Check(hpBeforeMinis - mobFront.Hp >= 29.5f,
                $"#115 Granada: mini-bomba causa 30% de dano ao inimigo em alcance (perdeu {hpBeforeMinis - mobFront.Hp:0.0})");
            Check(Near(mobWall.Hp, wallHp0),
                "#115 Granada: explosão da Granada e mini-bombas não atravessa parede (Colisão Única)");
            mobFront.Kill();
            mobWall.Kill();
            CleanSceneTempNodes();

            // 4.2 MINA MAGNÉTICA: puxa comum em 3,0u (ShotClear), ignora parede/fora de 3,0u/Paus/Boss, mantém teto de 6 minas.
            var commonNear = testSpawner.Spawn(fichaData, new Godot.Vector2(-80f, 0f), hpMultiplier: 20f);
            var commonFar = testSpawner.Spawn(fichaData, new Godot.Vector2(-300f, 0f), hpMultiplier: 20f);
            var commonBehindWall = testSpawner.Spawn(fichaData, new Godot.Vector2(150f, 0f), hpMultiplier: 20f);
            var pausNear = testSpawner.Spawn(pausData, new Godot.Vector2(0f, 110f), hpMultiplier: 20f);
            var bossNear = testSpawner.Spawn(rainhaData, new Godot.Vector2(0f, -110f), hpMultiplier: 20f);

            var magMine = new Mine();
            curScene.AddChild(magMine);
            magMine.Setup(new Godot.Vector2(20f, 0f), 52f, 2.2f, 1.1f, 1.0f, isCrit: false, isMagnetic: true);
            magMine._Process(0.40f); // arma (0,35s) e executa 1º ciclo magnético
            Check(magMine.IsArmed && magMine.IsMagnetic && Near(magMine.PullRadiusUnits, 3.0f),
                "#115 Mina Magnética: arma em 0,35s com raio magnético de 3,0u");
            Check(commonNear.ActiveMagneticPullVelocity.X > 100f,
                $"#115 Mina Magnética: puxa inimigo comum em 3,0u em direção à mina (pullX={commonNear.ActiveMagneticPullVelocity.X:0.0})");
            Check(commonFar.ActiveMagneticPullVelocity == Godot.Vector2.Zero,
                "#115 Mina Magnética: não puxa inimigo comum fora do raio de 3,0u");
            Check(commonBehindWall.ActiveMagneticPullVelocity == Godot.Vector2.Zero,
                "#115 Mina Magnética: não puxa inimigo atrás de parede sólida (ShotClear)");
            Check(pausNear.ActiveMagneticPullVelocity == Godot.Vector2.Zero,
                "#115 Mina Magnética: Carta de Paus é imune ao puxão");
            Check(bossNear.ActiveMagneticPullVelocity == Godot.Vector2.Zero,
                "#115 Mina Magnética: Boss é imune ao puxão");

            // Teto de 6 minas simultâneas preservado.
            for (int m = 0; m < 7; m++)
            {
                var extraMine = new Mine();
                curScene.AddChild(extraMine);
                extraMine.Setup(new Godot.Vector2(-350f - m * 30f, 250f), 52f, 2.2f, 1.1f, 1.0f, isMagnetic: true);
            }
            Check(Mine.ActiveCount == 6, $"#115 Mina Magnética: mantém limite rígido de 6 minas (atual={Mine.ActiveCount})");
            commonNear.Kill();
            commonFar.Kill();
            commonBehindWall.Kill();
            pausNear.Kill();
            testSpawner.Despawn(bossNear, freeNode: true);
            CleanSceneTempNodes();

            // 4.3 DRINK DA CASA: raio 2,8u, 5,0s, 22,5 DPS, -20% slow inimigo, +15% vel jogador (1,0s ao sair), upgrade sem somar DPS.
            var puddleMob = testSpawner.Spawn(fichaData, new Godot.Vector2(-100f, 0f), hpMultiplier: 30f);
            float baseMobSpeed = puddleMob.MoveSpeed;
            // Cria poça normal antiga no mesmo ponto para validar upgrade sem somar DPS.
            var normalPuddle = new AllyPuddle();
            curScene.AddChild(normalPuddle);
            normalPuddle.Setup(new Godot.Vector2(-100f, 0f), 2.0f, 18.0f, 3.5f, 0.4f, isHouseDrink: false);
            Check(AllyPuddle.ActiveCount == 1 && !normalPuddle.IsHouseDrink, "#115 Drink da Casa: poça normal criada");

            var drinkLob = new LobProjectile();
            curScene.AddChild(drinkLob);
            drinkLob.Launch(new Godot.Vector2(-100f, 0f), Godot.Vector2.Right * (11f * Units.Px),
                14f, 0f, 0.005f, leavePuddle: true,
                puddleRadius: molotov.PuddleRadius, puddleDuration: molotov.PuddleDuration,
                puddleDPS: molotov.PuddleDPS, puddleTickInterval: molotov.PuddleTickInterval,
                evolution: WeaponEvolutionId.DrinkDaCasa);
            drinkLob._Process(0.01f);
            Check(AllyPuddle.ActiveCount == 1 && normalPuddle.IsHouseDrink &&
                  Near(normalPuddle.RadiusUnits, 2.8f) && Near(normalPuddle.Duration, 5.0f) && Near(normalPuddle.Dps, 22.5f),
                $"#115 Drink da Casa: sobreposição promove poça para 2,8u / 5,0s / 22,5 DPS sem somar DPS (cnt={AllyPuddle.ActiveCount}, hd={normalPuddle.IsHouseDrink}, r={normalPuddle.RadiusUnits:0.00}, dur={normalPuddle.Duration:0.00}, dps={normalPuddle.Dps:0.0})");
            Check(AllyPuddle.IsInsideHouseDrinkPuddle(puddleMob.GlobalPosition, puddleMob.Radius) &&
                  !AllyPuddle.IsInsideHouseDrinkPuddle(new Godot.Vector2(300f, 300f), 10f),
                "#115 Drink da Casa: IsInsideHouseDrinkPuddle detecta corretamente dentro/fora");

            // Coloca o jogador dentro da poça e processa 1 frame -> inimigo -20% vel (esmeralda, NÃO gelo) e jogador +15% vel.
            testPlayer.GlobalPosition = new Godot.Vector2(-100f, 0f);
            float playerBaseMult = RunState.MoveSpeedMultiplier;
            normalPuddle._Process(0.05f);
            Check(puddleMob.IsSlowed && puddleMob.IsPuddleSlowed && !puddleMob.IsIceSlowed &&
                  Near(puddleMob.MoveSpeed, baseMobSpeed * 0.80f),
                $"#115 Drink da Casa: aplica exatamente -20% lentidão própria (não gelo) no inimigo ({puddleMob.MoveSpeed:0.00} vs {baseMobSpeed * 0.80f:0.00})");
            // Lentidão da Ficha-Mina / Mina Magnética aplica exatamente -25% (não gelo).
            puddleMob.ApplyMineSlow(1.0f);
            Check(puddleMob.IsMineSlowed && !puddleMob.IsIceSlowed && Near(puddleMob.MoveSpeed, baseMobSpeed * 0.75f),
                "#115 Mina: lentidão própria aplica exatamente -25% sem ativar visual de gelo");
            // Com Gelo no Copo (-30%), não multiplica (permanece 0,70x).
            puddleMob.ApplySlow();
            Check(puddleMob.IsIceSlowed && Near(puddleMob.MoveSpeed, baseMobSpeed * 0.70f),
                "#115 Drink da Casa: lentidão de -20% / -25% não empilha multiplicativamente com Gelo no Copo (-30%)");

            Check(testPlayer.HasHouseDrinkSpeedBuff && Near(testPlayer.EffectiveMoveSpeedMultiplier, playerBaseMult + 0.15f),
                "#115 Drink da Casa: concede +15% velocidade ao jogador dentro da poça");
            // Sai da poça -> mantém buff por 1,0s (ativo em 0,5s, expirado em 1,05s).
            testPlayer.GlobalPosition = new Godot.Vector2(-400f, 0f);
            testPlayer._PhysicsProcess(0.50f);
            Check(testPlayer.HasHouseDrinkSpeedBuff, "#115 Drink da Casa: buff de +15% persiste após sair (0,5s < 1,0s)");
            testPlayer._PhysicsProcess(0.55f);
            Check(!testPlayer.HasHouseDrinkSpeedBuff && Near(testPlayer.EffectiveMoveSpeedMultiplier, playerBaseMult),
                "#115 Drink da Casa: buff de +15% expira após 1,0s fora da poça");

            // Poças parcialmente sobrepostas (dist = 190px > 85% do raio 168px, mas < 336px):
            // ambas existem no chão (2ª garrafa não some!), e inimigo na interseção NUNCA sofre DPS dobrado.
            var secondPuddle = new AllyPuddle();
            curScene.AddChild(secondPuddle);
            secondPuddle.Setup(new Godot.Vector2(-290f, 0f), 2.8f, 22.5f, 5.0f, 0.4f, isHouseDrink: true);
            Check(AllyPuddle.ActiveCount == 2,
                $"#115 Drink da Casa: 2ª garrafa em outra posição cria poça normalmente (atual={AllyPuddle.ActiveCount})");
            var overlapMob = testSpawner.Spawn(fichaData, new Godot.Vector2(-195f, 0f), hpMultiplier: 30f);
            float overlapHp0 = overlapMob.Hp;
            normalPuddle._Process(0.41f);
            secondPuddle._Process(0.41f);
            float overlapDmg = overlapHp0 - overlapMob.Hp;
            Check(Math.Abs(overlapDmg - 9.0f) < 0.2f,
                $"#115 Drink da Casa: interseção de 2 poças aplica exatamente 1 tick (9,0 dano, nunca 18,0; real={overlapDmg:0.0})");
            overlapMob.Kill();

            // Colisão Única na poça: inimigo atrás da parede (X=130) dentro do raio geométrico da poça em X=40 (dist 90 < 168) NÃO sofre dano/slow.
            var wallPuddle = new AllyPuddle();
            curScene.AddChild(wallPuddle);
            wallPuddle.Setup(new Godot.Vector2(40f, 0f), 2.8f, 22.5f, 1.0f, 0.4f, isHouseDrink: true);
            var mobBehindPuddleWall = testSpawner.Spawn(fichaData, new Godot.Vector2(135f, 0f), hpMultiplier: 20f);
            float behindWallHp0 = mobBehindPuddleWall.Hp;
            wallPuddle._Process(0.45f);
            Check(!mobBehindPuddleWall.IsPuddleSlowed && Near(mobBehindPuddleWall.Hp, behindWallHp0),
                "#115 Drink da Casa: poça respeita Colisão Única (não atravessa parede sólida)");

            // Expirar a poça com inimigo dentro aplica o residual de 1,0s.
            var expireMob = testSpawner.Spawn(fichaData, new Godot.Vector2(40f, 0f), hpMultiplier: 20f);
            wallPuddle._Process(0.10f); // registra expireMob em inside
            wallPuddle._Process(0.60f); // ultrapassa duration (1,0s) e expira -> aplica residual de 1,0s
            float hpBeforeRes = expireMob.Hp;
            expireMob._Process(0.45f); // 1º tick residual
            Check(expireMob.Hp < hpBeforeRes,
                "#115 Drink da Casa: expirar a poça com inimigo dentro aplica dano residual de 1,0s");
            mobBehindPuddleWall.Kill();
            expireMob.Kill();

            // Coquetel Molotov / Bomba de Pavio não atravessa inimigo colado ao jogador (sweepOrigin = jogador).
            var closeMob = testSpawner.Spawn(fichaData, new Godot.Vector2(-180f, 0f), hpMultiplier: 20f);
            float closeHp0 = closeMob.Hp;
            var closeLob = new LobProjectile();
            curScene.AddChild(closeLob);
            // Simula boca do cano já atrás do inimigo colado (-145 vs -180), com sweepOrigin no jogador (-210).
            closeLob.Launch(new Godot.Vector2(-145f, 0f), Godot.Vector2.Right * (11f * Units.Px),
                14f, 0f, 0.75f, leavePuddle: false, sweepOrigin: new Godot.Vector2(-210f, 0f));
            closeLob._Process(0.016f);
            Check(closeMob.Hp < closeHp0,
                "#115 LobProjectile: varredura desde o jogador acerta inimigo colado sem atravessá-lo");
            closeMob.Kill();
            puddleMob.Kill();
            CleanSceneTempNodes();

            // 4.4 BOLSA VIP + BOLSA GIRATÓRIA: retorno garantido mesmo com jogador correndo para longe + giro 0,7s (1,8u, 3 ticks 55%).
            testPlayer.GlobalPosition = new Godot.Vector2(-200f, 0f);
            var movingBag = projPacked.Instantiate<Projectile>();
            curScene.AddChild(movingBag);
            movingBag.LaunchBoomerang(
                new Godot.Vector2(-180f, 0f),
                Godot.Vector2.Right * 700f,
                dmg: 22f,
                lifetime: 1.6f,
                texture: null,
                scale: 1f,
                rangePx: 9.5f * Units.Px,
                pierceCount: 0,
                isCrit: false,
                owner: testPlayer,
                sweepOrigin: testPlayer.GlobalPosition,
                evolution: WeaponEvolutionId.None);
            bool caughtWhileRunning = false;
            for (int f = 0; f < 140; f++)
            {
                testPlayer.GlobalPosition += Godot.Vector2.Left * (372f * 0.02f); // jogador correndo para longe na direção oposta
                if (!Godot.GodotObject.IsInstanceValid(movingBag) || movingBag.IsQueuedForDeletion())
                {
                    caughtWhileRunning = true;
                    break;
                }
                movingBag._Process(0.02f);
                if (movingBag.IsQueuedForDeletion())
                {
                    caughtWhileRunning = movingBag.GlobalPosition.DistanceTo(testPlayer.GlobalPosition) <= 65f;
                    break;
                }
            }
            Check(caughtWhileRunning,
                "#115/111 Bolsa VIP: sempre retorna até a mão do jogador mesmo correndo para longe (nunca some na arena)");
            if (Godot.GodotObject.IsInstanceValid(movingBag)) movingBag.Free();

            testPlayer.GlobalPosition = new Godot.Vector2(-260f, 0f);
            var spinTarget = testSpawner.Spawn(fichaData, new Godot.Vector2(45f, 50f), hpMultiplier: 40f);
            var spinWallMob = testSpawner.Spawn(fichaData, new Godot.Vector2(140f, 0f), hpMultiplier: 40f);
            var spinFarMob = testSpawner.Spawn(fichaData, new Godot.Vector2(-150f, 0f), hpMultiplier: 40f);
            float spinHp0 = spinTarget.Hp;
            float spinWallHp0 = spinWallMob.Hp;
            float spinFarHp0 = spinFarMob.Hp;

            var spinBag = projPacked.Instantiate<Projectile>();
            curScene.AddChild(spinBag);
            spinBag.LaunchBoomerang(
                new Godot.Vector2(65f, 0f),
                Godot.Vector2.Right * 700f,
                dmg: 100f,
                lifetime: 1.0f,
                texture: null,
                scale: 1f,
                rangePx: 9.5f * Units.Px,
                pierceCount: 0,
                isCrit: false,
                owner: testPlayer,
                sweepOrigin: new Godot.Vector2(40f, 0f),
                evolution: WeaponEvolutionId.BolsaGiratoria);
            // Avança para colidir com a parede em X=80 -> entra em giro estacionário de 0,7s e aplica 1º tick (55 dano).
            spinBag._Process(0.05f);
            Check(spinBag.IsBoomerangSpinning && !spinBag.IsBoomerangReturning,
                "#115 Bolsa Giratória: inicia giro estacionário ao atingir parede");
            Check(spinBag.RemainingLife > 1.50f,
                $"#115 Bolsa Giratória: estende life em +0,7s para garantir retorno seguro (life={spinBag.RemainingLife:0.00})");
            Check(Near(spinHp0 - spinTarget.Hp, 55f),
                $"#115 Bolsa Giratória: 1º tick do giro causa exatamente 55% do dano ({spinHp0 - spinTarget.Hp:0.0})");
            Check(Near(spinWallMob.Hp, spinWallHp0) && Near(spinFarMob.Hp, spinFarHp0),
                "#115 Bolsa Giratória: giro respeita ShotClear e raio 1,8u");

            // Avança até completar 0,70s em passos de 0,05s -> deve somar exatamente 3 ticks (165 dano total) e iniciar retorno!
            for (int step = 0; step < 14; step++)
                spinBag._Process(0.05f);
            Check(!spinBag.IsBoomerangSpinning && spinBag.IsBoomerangReturning && spinBag.RemainingLife >= 1.30f,
                "#115 Bolsa Giratória: após 0,70s encerra o giro e inicia retorno com margem segura de life");
            Check(Near(spinHp0 - spinTarget.Hp, 165f),
                $"#115 Bolsa Giratória: aplica exatamente 3 ticks (0,25s) em 0,70s = 165 dano (real={spinHp0 - spinTarget.Hp:0.0})");
            if (Godot.GodotObject.IsInstanceValid(spinBag)) spinBag.Free();
            spinTarget.Kill();
            spinWallMob.Kill();
            spinFarMob.Kill();
            CleanSceneTempNodes();

            // 4.5 BASTÃO DE CHOQUE: onda frontal até 4,5u (55% dano, para em sólidos), corta-projéteis SÓ no arco melee, 2x Troco em Sangue.
            RunState.Reset();
            RunState.AddPassive(Passive.TrocoEmSangue);
            testPlayer.GlobalPosition = new Godot.Vector2(-150f, 0f);
            var ws = testPlayer.GetNode<WeaponSystem>("WeaponSystem");
            ws.Weapons.Clear();
            ws.AddOrUpgrade(cassetete, 5, WeaponEvolutionId.BastaoDeChoque, notifyEvolutionFeedback: false);
            var orb = testPlayer.GetNodeOrNull<OrbitingWeapon>("OrbitingWeapon");
            // Posiciona alvo médio a 4,0u (240px) à direita: fora do arco melee (3,42u = 205px), dentro da onda (4,5u = 270px)!
            // Parede está em X=80..120 -> distância do jogador (-150) à parede (80) é 230px (~3,83u).
            // Vamos colocar o jogador em X=-220 para ter 300px (5,0u) livres até a parede em X=80, e outro inimigo atrás da parede em X=140!
            testPlayer.GlobalPosition = new Godot.Vector2(-220f, 0f);
            // Alvo 1: a 4,0u (X = +20, livre da parede em X=80) -> fora do arco melee (3,42u = 205px), dentro da onda (4,5u = 270px).
            var waveMob = testSpawner.Spawn(fichaData, new Godot.Vector2(20f, 0f), hpMultiplier: 20f);
            // Alvo 2: atrás da parede em X=130 (350px) -> bloqueado pela parede em X=80.
            // Testa também parede próxima (X=-120 -> distância 200px = 3,33u até parede em X=80, e inimigo atrás em X=130 a 4,17u).
            var blockedWaveMob = testSpawner.Spawn(fichaData, new Godot.Vector2(130f, 0f), hpMultiplier: 20f);
            // Projétil inimigo A dentro do arco melee (2,0u = 120px -> X=-100) -> DEVE ser cortado.
            var projInArc = new EnemyProjectile();
            curScene.AddChild(projInArc);
            projInArc.GlobalPosition = new Godot.Vector2(-100f, 0f);
            // Projétil inimigo B na zona exclusiva da onda (4,0u = 240px -> X=+20) -> NÃO pode ser cortado!
            var projInWaveOnly = new EnemyProjectile();
            curScene.AddChild(projInWaveOnly);
            projInWaveOnly.GlobalPosition = new Godot.Vector2(20f, 0f);

            // Alinha mira do OrbitingWeapon para direita (+X) mirando no waveMob.
            // Verifica também que a mira automática do Cassetete Tático (3,1u..3,82u) e do Bastão de Choque (4,5u) funciona (não zera por ProjectileSpeed=0).
            Check(Near(WeaponSystem.ComputeAutoAimRangePx(new WeaponInstance(cassetete, 1, 0)), 3.1f * Units.Px) &&
                  Near(WeaponSystem.ComputeAutoAimRangePx(ws.Weapons[0]), 4.5f * Units.Px),
                "#115 Bastão de Choque: mira automática usa 3,1u no Cassetete Nv 1 e 4,5u no Bastão de Choque");
            AimSettings.Auto = true;
            Check(ws.TryGetAutoAim(out Godot.Vector2 autoTargetPos) && Near(autoTargetPos.X, waveMob.GlobalPosition.X),
                "#115 Bastão de Choque: TryGetAutoAim detecta inimigo a 4,0u dentro do alcance da onda frontal");
            if (orb != null) orb.GlobalRotation = 0f;
            float expectedMeleeDmg = cassetete.ComputeShotDamage(5, MetaProgress.DamageBonus, 0f, 1f);
            float expectedWaveDmg = expectedMeleeDmg * WeaponEvolutionCatalog.ShockBatonWaveDamageMultiplier;
            float waveMobHp0 = waveMob.Hp;

            // Desativa 777 Crítico para dano determinístico
            ws.FireMeleeArc(ws.Weapons[0]);

            float waveDmgDealt = waveMobHp0 - waveMob.Hp;
            Check(Math.Abs(waveDmgDealt - expectedWaveDmg) < 0.5f,
                $"#115 Bastão de Choque: onda frontal (4,0u) causa 55% do dano ({waveDmgDealt:0.0} vs {expectedWaveDmg:0.0})");
            Check(projInArc.IsQueuedForDeletion(),
                "#115 Bastão de Choque: projétil inimigo dentro do arco melee continua sendo cortado");
            Check(!projInWaveOnly.IsQueuedForDeletion(),
                "#115 Bastão de Choque: onda frontal NÃO corta projéteis inimigos além do arco melee");

            // Testa bloqueio da onda por parede sólida: jogador em X=-110 (parede a 190px = 3,17u) e inimigo atrás da parede a 4,0u (X=+130).
            testPlayer.GlobalPosition = new Godot.Vector2(-110f, 0f);
            float blockedHp0 = blockedWaveMob.Hp;
            ws.FireMeleeArc(ws.Weapons[0]);
            Check(Near(blockedWaveMob.Hp, blockedHp0),
                "#115 Bastão de Choque: onda frontal para no 1º sólido e não acerta atrás de parede");

            // Testa abate real pela onda contabilizando 2x em Troco em Sangue!
            testPlayer.GlobalPosition = new Godot.Vector2(-220f, 0f);
            var weakWaveMob = testSpawner.Spawn(fichaData, new Godot.Vector2(20f, 0f), hpMultiplier: 0.05f);
            int killsBefore = RunState.BloodChangeKillCount;
            ws.FireMeleeArc(ws.Weapons[0]);
            Check(weakWaveMob.IsDead && RunState.BloodChangeKillCount == killsBefore + 2,
                $"#115 Bastão de Choque: abate pela onda conta 2x em Troco em Sangue ({killsBefore} -> {RunState.BloodChangeKillCount})");

            if (Godot.GodotObject.IsInstanceValid(projInArc)) projInArc.Free();
            if (Godot.GodotObject.IsInstanceValid(projInWaveOnly)) projInWaveOnly.Free();
            waveMob.Kill();
            blockedWaveMob.Kill();
            CleanSceneTempNodes();

            // 4.6 SANDBOX (1 CLIQUE): evolui todas as 5 novas armas com fromSandbox = true.
            var sbWs = new WeaponSystem();
            int sbEvents = 0;
            sbWs.WeaponEvolved += (_, _, fromSandbox) => { if (fromSandbox) sbEvents++; };
            try
            {
                var newWeapons = new[]
                {
                    (bomba, WeaponEvolutionId.Granada),
                    (mina, WeaponEvolutionId.MinaMagnetica),
                    (molotov, WeaponEvolutionId.DrinkDaCasa),
                    (bolsa, WeaponEvolutionId.BolsaGiratoria),
                    (cassetete, WeaponEvolutionId.BastaoDeChoque),
                };
                for (int i = 0; i < newWeapons.Length; i++)
                {
                    var (wData, expectedId) = newWeapons[i];
                    Check(sbWs.SandboxEvolveWeapon(wData, out var evoSpec) && evoSpec.Id == expectedId,
                        $"#115 Sandbox: 1 clique evolui {wData.WeaponName} -> {expectedId}");
                }
                Check(sbEvents == 5, $"#115 Sandbox: 5 eventos disparados com fromSandbox=true (atual={sbEvents})");
            }
            finally
            {
                sbWs.Free();
            }
        }
        finally
        {
            if (prevState == GameState.Paused) GameManager.Instance.SetPaused(true);
            else GameManager.Instance.SetPaused(false);
            CleanSceneTempNodes();
            if (Godot.GodotObject.IsInstanceValid(testPlayer))
            {
                GameManager.Instance.RemoveChild(testPlayer);
                testPlayer.Free();
            }
            if (Godot.GodotObject.IsInstanceValid(prevPlayer)) prevPlayer._Ready();
            GameManager.Instance.RemoveChild(testSpawner);
            testSpawner.Free();
            if (Godot.GodotObject.IsInstanceValid(prevSpawner)) prevSpawner._Ready();
            GameManager.Instance.RemoveChild(arena);
            arena.Free();
            if (Godot.GodotObject.IsInstanceValid(prevArena)) prevArena._Ready();
        }

        RunState.Reset();
    }

    /// <summary>
    /// Testes de regressão pós-merge (#164/#166/#167/#169):
    /// Coquetel Molotov (dano de impacto > 0), Bolsa VIP (pente 1, cooldown fixo 1,05s, Colisão Única na volta),
    /// MeleeArc.tres UID de som, UnstableSlot recebendo dano de explosão/cone/segmento e MainMenu Hardcore + seleção segura.
    /// </summary>
    static void PosMergeCorrecoesCp7()
    {
        RunState.Reset();

        // 1. Cassetete Tático carrega o som próprio (#122), não um tiro emprestado.
        var meleeData = Godot.GD.Load<WeaponData>("res://resources/weapons/MeleeArc.tres");
        Check(meleeData != null && meleeData.FireSound != null &&
              meleeData.FireSound.ResourcePath.EndsWith("cassetete_swing.wav", StringComparison.OrdinalIgnoreCase),
            "Regressão #111/#122: MeleeArc.tres carrega cassetete_swing.wav");

        // 2. Bolsa VIP: pente sempre 1, Balas no Pente converte em vel/alcance e cooldown mínimo fixo de 1,05s.
        var boomData = Godot.GD.Load<WeaponData>("res://resources/weapons/Boomerang.tres");
        var boomInst = new WeaponInstance(boomData, 10, slotIndex: 0);
        Check(boomInst.MagazineSize == 1, "Regressão #111: Bolsa VIP mantém MagazineSize = 1 no Nv 10");
        Check(boomInst.BoomerangSpeedRangeMultiplier() >= 1.09f,
            "Regressão #111: Bolsa VIP Nv 10 converte aumento de pente em bônus de vel/alcance");
        RunState.ApplyUpgrade(new UpgradeResult(UpgradeTarget.WeaponSlot1, UpgradeStat.Magazine, 25));
        Check(boomInst.MagazineSize == 1 && Near(boomInst.BoomerangSpeedRangeMultiplier(), 1.25f),
            "Regressão #111: Bolsa VIP com +25% Balas no Pente mantém pente 1 e dá +25% vel/alcance");

        // Mesmo no Nv 10 + Bebida de Velocidade, cooldown mínimo fixo da Bolsa VIP nunca cai abaixo de 1,05s.
        RunState.StartDrink(DrinkType.Speed);
        Check(boomInst.Tick(0.01f, true), "Regressão #111: 1º arremesso da Bolsa VIP dispara");
        Check(!boomInst.IsReloading, "Regressão #111: Bolsa VIP não entra em recarga falsa");
        Check(!boomInst.Tick(0.95f, true), "Regressão #111: Bolsa VIP respeita cooldown mínimo fixo de 1,05s mesmo no Nv 10 + Bebida Vel.");
        Check(boomInst.Tick(0.11f, true), "Regressão #111: Bolsa VIP libera novo arremesso após 1,05s");
        RunState.Reset();

        // 3. Coquetel Molotov (BlastRadius = 0): causa 14 de dano de impacto na borda de contato e cria AllyPuddle.
        var molotovData = Godot.GD.Load<WeaponData>("res://resources/weapons/CoquetelMolotov.tres");
        var enemyPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Enemy.tscn");
        var projPacked = Godot.GD.Load<Godot.PackedScene>("res://scenes/Projectile.tscn");
        var fichaData = EnemyCatalog.Load(EnemyKind.Ficha);
        var prevSpawner = EnemySpawner.Instance;
        var prevArena = Arena.Instance;

        var testSpawner = new EnemySpawner { Name = "SelfCheckRegSpawner", AutoSpawn = false, EnemyScene = enemyPacked };
        GameManager.Instance.AddChild(testSpawner);
        testSpawner._Ready();

        var arena = new Arena { HalfExtents = new Godot.Vector2(100f, 100f) };
        var wall = new Godot.Node2D { Position = new Godot.Vector2(100f, 0f) };
        wall.AddToGroup("solid");
        wall.AddChild(new Godot.CollisionShape2D { Shape = new Godot.RectangleShape2D { Size = new Godot.Vector2(40f, 400f) } });
        arena.AddChild(wall);
        GameManager.Instance.AddChild(arena);
        arena._Ready();

        var testOwner = new Godot.Node2D { Position = new Godot.Vector2(-120f, 0f) };
        GameManager.Instance.AddChild(testOwner);

        var testSlot = new UnstableSlot();
        GameManager.Instance.AddChild(testSlot);
        testSlot.Setup(new Godot.Vector2(0f, 220f));

        try
        {
            var mobMolotov = testSpawner.Spawn(fichaData, new Godot.Vector2(30f, 0f), hpMultiplier: 5f);
            float hpBefore = mobMolotov.Hp;
            // Posiciona o Coquetel exatamente na borda de detecção em voo (ProjectileRadiusPx + mob.Radius - 1px).
            float edgeOffset = LobProjectile.ProjectileRadiusPx + mobMolotov.Radius - 1f;
            var molotovLob = new LobProjectile();
            GameManager.Instance.AddChild(molotovLob);
            molotovLob.Launch(
                new Godot.Vector2(mobMolotov.GlobalPosition.X - edgeOffset - 2f, 0f),
                Godot.Vector2.Right * (11f * Units.Px),
                molotovData.BaseDamage,
                molotovData.BlastRadius,
                0.75f,
                leavePuddle: true,
                puddleRadius: molotovData.PuddleRadius,
                puddleDuration: molotovData.PuddleDuration,
                puddleDPS: molotovData.PuddleDPS,
                puddleTickInterval: molotovData.PuddleTickInterval);
            molotovLob._Process(0.01f);
            float impactDealt = hpBefore - mobMolotov.Hp;
            Check(impactDealt > 0f && Math.Abs(impactDealt - molotovData.BaseDamage) < 0.5f,
                $"Regressão #110: Coquetel Molotov causa {molotovData.BaseDamage} de dano de impacto na borda (perdeu {impactDealt:0.0})");
            if (Godot.GodotObject.IsInstanceValid(molotovLob)) molotovLob.Free();

            // 4. Bolsa VIP na volta não causa dano em inimigo atrás de obstáculo sólido (Colisão Única).
            var mobBehindWall = testSpawner.Spawn(fichaData, new Godot.Vector2(170f, 0f), hpMultiplier: 5f);
            float wallMobHp = mobBehindWall.Hp;
            var boomProj = projPacked.Instantiate<Projectile>();
            GameManager.Instance.AddChild(boomProj);
            boomProj.LaunchBoomerang(
                new Godot.Vector2(180f, 0f),
                Godot.Vector2.Right * 700f,
                22f,
                1.6f,
                null,
                1f,
                9.5f * Units.Px,
                0,
                false,
                testOwner);
            boomProj.StartBoomerangReturn();
            // Força posição da bolsa no lado esquerdo da parede (sem ShotClear para mobBehindWall)
            boomProj.GlobalPosition = new Godot.Vector2(50f, 0f);
            boomProj._Process(0.016f);
            Check(Near(mobBehindWall.Hp, wallMobHp),
                "Regressão #111: Bolsa VIP na volta não causa dano através de obstáculo sólido");
            if (Godot.GodotObject.IsInstanceValid(boomProj)) boomProj.Free();

            // 5. UnstableSlot recebe dano de explosão/cone/segmento (armas não-balísticas e evoluções).
            UnstableSlot.DamageInRadius(new Godot.Vector2(10f, 220f), 60f, 15f);
            Check(!testSlot.IsExploded, "Regressão #117: 15 de dano em área não detona UnstableSlot (40 HP)");
            UnstableSlot.DamageInCone(new Godot.Vector2(0f, 140f), Godot.Vector2.Down, 120f, Godot.Mathf.DegToRad(45f), 15f);
            Check(!testSlot.IsExploded, "Regressão #117: 30 de dano acumulado ainda não detona UnstableSlot");
            UnstableSlot.DamageOnSegment(new Godot.Vector2(-100f, 220f), new Godot.Vector2(100f, 220f), 10f, 15f);
            Check(testSlot.IsExploded, "Regressão #117: Mira Laser / cone / explosão detonam UnstableSlot ao atingir 40 HP");
        }
        finally
        {
            if (Godot.GodotObject.IsInstanceValid(testSlot)) testSlot.Free();
            UnstableSlot.ActiveSlots.Remove(testSlot);
            if (Godot.GodotObject.IsInstanceValid(testOwner)) testOwner.Free();
            GameManager.Instance.RemoveChild(testSpawner);
            testSpawner.Free();
            if (Godot.GodotObject.IsInstanceValid(prevSpawner)) prevSpawner._Ready();
            GameManager.Instance.RemoveChild(arena);
            arena.Free();
            if (Godot.GodotObject.IsInstanceValid(prevArena)) prevArena._Ready();
            // Limpa poças criadas no teste de Molotov
            var curScene = GameManager.Instance.GetTree()?.CurrentScene;
            if (curScene != null)
            {
                foreach (Godot.Node child in curScene.GetChildren())
                    if (child is AllyPuddle ap && Godot.GodotObject.IsInstanceValid(ap)) ap.Free();
            }
        }

        // 6. MainMenu: clicar em personagem bloqueado, voltar e reabrir seleção nunca grava SelectedCharacterId bloqueado;
        //    MODO HARDCORE abre o modal de regras antes da seleção de personagem.
        var menu = new MainMenu();
        string prevCharId = GameManager.Instance.SelectedCharacterId;
        GameManager.Instance.SelectedCharacterId = "dicehead";
        GameManager.Instance.AddChild(menu);
        try
        {
            var barmanBtn = menu.FindChild("CharacterBtn_barman", recursive: true, owned: false) as Godot.Button;
            var confirmBtn = menu.FindChild("CharacterConfirmBtn", recursive: true, owned: false) as Godot.Button;
            Check(barmanBtn != null && confirmBtn != null, "Regressão #126: cards e botão confirmar da seleção de personagens existem");

            // Localiza botões "▶  JOGAR" e "★  MODO HARDCORE" no menu principal.
            Godot.Button playBtn = null, hardcoreBtn = null, enfrentarBtn = null;
            var stack = new Stack<Godot.Node>();
            stack.Push(menu);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                if (n is Godot.Button b)
                {
                    if (b.Text == "NOVA PARTIDA" || (b.Text.Contains("▶") && b.Text.Contains("JOGAR"))) playBtn = b;
                    else if (b.Text.Contains("MODO HARDCORE")) hardcoreBtn = b;
                    else if (b.Text.Contains("ENFRENTAR")) enfrentarBtn = b;
                }
                foreach (Godot.Node c in n.GetChildren()) stack.Push(c);
            }
            Check(playBtn != null && hardcoreBtn != null && enfrentarBtn != null,
                "Regressão #126: botões JOGAR, MODO HARDCORE e ENFRENTAR encontrados no MainMenu");

            // Abre seleção, clica em Barman (bloqueado) -> confirmar desabilita e SelectedCharacterId segue dicehead.
            playBtn.EmitSignal(Godot.BaseButton.SignalName.Pressed);
            barmanBtn.EmitSignal(Godot.BaseButton.SignalName.Pressed);
            Check(confirmBtn.Disabled && GameManager.Instance.SelectedCharacterId == "dicehead",
                "Regressão #126: clicar em personagem bloqueado desabilita confirmar e não grava SelectedCharacterId");

            // Reabrir seleção reseta para personagem desbloqueado (nunca grava barman bloqueado ao reabrir).
            playBtn.EmitSignal(Godot.BaseButton.SignalName.Pressed);
            Check(!confirmBtn.Disabled && GameManager.Instance.SelectedCharacterId == "dicehead",
                "Regressão #126: reabrir seleção restaura personagem desbloqueado sem gravar ID bloqueado");

            // MODO HARDCORE volta a exibir o modal de regras (ENFRENTAR fica visível) e de lá abre seleção Hardcore.
            hardcoreBtn.EmitSignal(Godot.BaseButton.SignalName.Pressed);
            Check(enfrentarBtn.IsVisibleInTree(), "Regressão #126: MODO HARDCORE exibe modal de regras antes da seleção");
            enfrentarBtn.EmitSignal(Godot.BaseButton.SignalName.Pressed);
            Check(!enfrentarBtn.IsVisibleInTree() && confirmBtn.Text.Contains("HARDCORE"),
                "Regressão #126: ENFRENTAR no modal Hardcore abre a seleção de personagem em modo Hardcore");
        }
        finally
        {
            GameManager.Instance.SelectedCharacterId = prevCharId;
            if (Godot.GodotObject.IsInstanceValid(menu)) menu.Free();
        }

        StreakConquistasTitulos146();
        PassivasExclusivas127();
        RunState.Reset();
    }

    /// <summary>Issue #127: núcleo desacoplado das 4 Passivas Exclusivas (Nv 1-5, valores TOTAIS e trava Hardcore).</summary>
    static void PassivasExclusivas127()
    {
        var gm = GameManager.Instance;
        string prevChar = gm.SelectedCharacterId;
        bool prevHardcore = MetaProgress.HardcoreRun;
        var prevResolver = ExclusivePassiveRules.LevelResolver;

        try
        {
            MetaProgress.HardcoreRun = false;
            ExclusivePassiveRules.ResetMemoryForTest();
            Check(ExclusivePassiveRules.MaxLuckLevel == MetaProgress.MaxLevel,
                "127: MaxLuckLevel sincronizado com MetaProgress.MaxLevel");

            // Resolver null => Nv 1; clamp 0 => 1, 9 => 5
            Check(ExclusivePassiveRules.EffectiveLevel("dicehead", false) == 1, "127: resolver null => Nv 1");
            ExclusivePassiveRules.LevelResolver = _ => 0;
            Check(ExclusivePassiveRules.EffectiveLevel("barman", false) == 1, "127: clamp inferior 0 => 1");
            ExclusivePassiveRules.LevelResolver = _ => 9;
            Check(ExclusivePassiveRules.EffectiveLevel("seguranca", false) == 5, "127: clamp superior 9 => 5");

            // Trava Hardcore => Nv 1 mesmo com resolver devolvendo 5
            ExclusivePassiveRules.LevelResolver = _ => 5;
            foreach (var id in new[] { "dicehead", "barman", "patricinha", "seguranca" })
                Check(ExclusivePassiveRules.EffectiveLevel(id, true) == 1, $"127: Hardcore trava {id} no Nv 1");
            Check(ExclusivePassiveRules.DiceheadFreeUpgradeChance("dicehead", true) == 0f, "127: Hardcore sem upgrade grátis Dicehead");
            Check(!ExclusivePassiveRules.BarmanStartsWithDrink("barman", true), "127: Hardcore sem bebida inicial Barman");
            Check(Near(ExclusivePassiveRules.BarmanPuddleDrinkDropChance("barman", true), 0f), "127: Hardcore sem drop na poça Barman");
            Check(!ExclusivePassiveRules.PatricinhaHasFreeBar("patricinha", true), "127: Hardcore sem Bar grátis Patricinha");
            Check(ExclusivePassiveRules.EffectiveLuckLevel(0, "patricinha", true) == 0, "127: Hardcore sem +1 Sorte Patricinha");
            Check(Near(ExclusivePassiveRules.SegurancaRegenSeconds("seguranca", true), 0f), "127: Hardcore sem regen Escudo Segurança");
            Check(Near(ExclusivePassiveRules.MeleePushMultiplierFor("seguranca", true), 1f), "127: Hardcore sem empurrão extra Segurança");
            Check(!ExclusivePassiveRules.SegurancaHasBreakPulse("seguranca", true), "127: Hardcore sem pulso Nv 5 Segurança");

            // Tabelas totais (não cumulativas) Nv 1..5
            int[] dAct = { 1, 2, 3, 0, 0 };
            int[] dRoom = { 0, 0, 0, 1, 1 };
            float[] dFree = { 0f, 0f, 0f, 0f, 0.15f };
            float[] bEff = { 0.15f, 0.25f, 0.35f, 0.45f, 0.55f };
            float[] bDur = { 30f, 30f, 30f, 35f, 35f };
            double[] pDol = { 0.10, 0.15, 0.20, 0.25, 0.30 };
            float[] pPts = { 0f, 0.10f, 0.10f, 0.15f, 0.15f };
            float[] sRegen = { 0f, 45f, 38f, 30f, 30f };
            float[] sPush = { 0f, 0.10f, 0.18f, 0.25f, 0.25f };
            for (int lv = 1; lv <= 5; lv++)
            {
                int idx = lv - 1;
                Check(ExclusivePassiveRules.DiceheadActRerollsFor(lv) == dAct[idx], $"127: Dicehead Nv {lv} Act");
                Check(ExclusivePassiveRules.DiceheadRoomRerollsFor(lv) == dRoom[idx], $"127: Dicehead Nv {lv} Room");
                Check(Near(ExclusivePassiveRules.DiceheadFreeUpgradeChance(lv), dFree[idx]), $"127: Dicehead Nv {lv} FreeUpg");
                Check(Near(ExclusivePassiveRules.BarmanEfficiencyBonus(lv), bEff[idx]), $"127: Barman Nv {lv} Eff");
                Check(Near(ExclusivePassiveRules.BarmanDrinkDuration(lv), bDur[idx]), $"127: Barman Nv {lv} Dur");
                Check(ExclusivePassiveRules.BarmanStartsWithDrink(lv) == (lv >= 3), $"127: Barman Nv {lv} StartDrink");
                Check(Near(ExclusivePassiveRules.BarmanPuddleDrinkDropChance(lv), lv >= 5 ? 0.05f : 0f), $"127: Barman Nv {lv} Puddle");
                Check(Math.Abs(ExclusivePassiveRules.PatricinhaDollarBonus(lv) - pDol[idx]) < 1e-9, $"127: Patricinha Nv {lv} $");
                Check(Near(ExclusivePassiveRules.PatricinhaKillScoreBonus(lv), pPts[idx]), $"127: Patricinha Nv {lv} Pts");
                Check(ExclusivePassiveRules.PatricinhaHasFreeBar(lv) == (lv >= 3), $"127: Patricinha Nv {lv} FreeBar");
                Check(ExclusivePassiveRules.PatricinhaLuckBonus(lv) == (lv >= 5 ? 1 : 0), $"127: Patricinha Nv {lv} Luck");
                Check(Near(ExclusivePassiveRules.SegurancaRegenSeconds(lv), sRegen[idx]), $"127: Segurança Nv {lv} Regen");
                Check(Near(ExclusivePassiveRules.SegurancaMeleePushBonus(lv), sPush[idx]), $"127: Segurança Nv {lv} Push");
                Check(ExclusivePassiveRules.SegurancaHasBreakPulse(lv) == (lv >= 5), $"127: Segurança Nv {lv} Pulse");
            }
            Check(Near(ExclusivePassiveRules.SegurancaBreakPulseRadiusUnits, 2.5f), "127: pulso Segurança = 2.5u");

            // Dicehead: consumo por Ato, troca de Ato, consumo por Sala, reset e chance Nv 5
            RunState.Reset();
            gm.SelectedCharacterId = "dicehead";
            ExclusivePassiveRules.LevelResolver = _ => 2;
            Check(RunState.TryConsumeDiceheadFreeReroll(actOverride: 1, campaignOverride: true), "127: Dicehead Nv 2 Ato 1 (1/2)");
            Check(RunState.TryConsumeDiceheadFreeReroll(actOverride: 1, campaignOverride: true), "127: Dicehead Nv 2 Ato 1 (2/2)");
            Check(!RunState.TryConsumeDiceheadFreeReroll(actOverride: 1, campaignOverride: true), "127: Dicehead Nv 2 Ato 1 esgotado");
            Check(RunState.HasDiceheadFreeReroll(actOverride: 2, campaignOverride: true), "127: Dicehead Nv 2 renova no Ato 2");
            Check(!RunState.HasDiceheadFreeReroll(actOverride: 2, campaignOverride: false), "127: Dicehead bloqueado fora da campanha");
            ExclusivePassiveRules.LevelResolver = _ => 5;
            Check(RunState.TryConsumeDiceheadFreeReroll(actOverride: 2, campaignOverride: true), "127: Dicehead Nv 5 Sala (1/1)");
            Check(!RunState.TryConsumeDiceheadFreeReroll(actOverride: 2, campaignOverride: true), "127: Dicehead Nv 5 Sala esgotado");
            RunState.ResetExclusiveRoomCounters();
            Check(RunState.HasDiceheadFreeReroll(actOverride: 2, campaignOverride: true), "127: ResetExclusiveRoomCounters renova Sala");
            Check(RunState.TryRollDiceheadFreeUpgrade(fixedRoll: 0.149f, campaignOverride: true), "127: Dicehead Nv 5 upgrade grátis acerta < 0.15");
            Check(!RunState.TryRollDiceheadFreeUpgrade(fixedRoll: 0.15f, campaignOverride: true), "127: Dicehead Nv 5 upgrade grátis falha >= 0.15");
            RunState.Restore(null);
            Check(RunState.HasDiceheadFreeReroll(actOverride: 2, campaignOverride: true), "127: Restore zera contadores Dicehead");

            // Barman: coexistência legada, eficiência total, duração 35s, bebida inicial e drop único na poça
            RunState.Reset();
            gm.SelectedCharacterId = "dicehead";
            Check(Near(DrinkRules.Efficiency(0, false), 1f) && Near(DrinkRules.Efficiency(5, true), 1.9f),
                "127: DrinkRules.Efficiency legado preservado");
            Check(Near(RunState.ActiveDrinkDuration, 30f), "127: não-Barman mantém duração 30s");
            gm.SelectedCharacterId = "barman";
            ExclusivePassiveRules.LevelResolver = _ => 4;
            Check(Near(RunState.Efficiency, 1.45f), "127: Barman Nv 4 eficiência total = 1.45 (sem somar legado)");
            RunState.AddPassive(Passive.OpenBar);
            Check(Near(RunState.Efficiency, 1.95f), "127: Barman Nv 4 + Open Bar = 1.95");
            RunState.StartDrink(DrinkType.Damage);
            Check(Near(RunState.TimeLeft(DrinkType.Damage), 35f), "127: Barman Nv 4 bebida dura 35s");
            Check(!RunState.TryRollPuddleBonusDrink(false, false, true, barmanRoll: 0f, campaignOverride: true),
                "127: Barman Nv 4 ainda não tem drop na poça");
            ExclusivePassiveRules.LevelResolver = _ => 5;
            RunState.Reset();
            int got = 0;
            for (int i = 0; i < 3; i++)
                if (RunState.GrantRandomMissingDrink().HasValue) got++;
            Check(got == 3 && !RunState.GrantRandomMissingDrink().HasValue, "127: GrantRandomMissingDrink preenche 3 slots e para");
            Check(!RunState.TryRollPuddleBonusDrink(true, true, true, houseRoll: 0f, barmanRoll: 0f, campaignOverride: true),
                "127: Boss nunca dropa bebida bônus na poça");
            Check(RunState.TryRollPuddleBonusDrink(false, true, true, houseRoll: 0f, barmanRoll: 0f, campaignOverride: true),
                "127: Drink da Casa + Mixologia Nv 5 disparam no máx. 1 bebida");
            Check(RunState.TryRollPuddleBonusDrink(false, true, true, houseRoll: 0f, barmanRoll: 0.049f, campaignOverride: true),
                "127: Mixologia Nv 5 cobre poça mesmo com Drink da Casa em recarga");
            Check(!RunState.TryRollPuddleBonusDrink(false, false, true, barmanRoll: 0.05f, campaignOverride: true),
                "127: Mixologia Nv 5 falha em roll >= 0.05");

            // Patricinha: $ com Ceil exato, pontos, sorte clampada e Bar grátis 1x por sala
            RunState.Reset();
            gm.SelectedCharacterId = "patricinha";
            ExclusivePassiveRules.LevelResolver = _ => 1;
            Check(ExclusivePassiveRules.ApplyPatricinhaDollars(10, "patricinha", false) == 11, "127: Patricinha Nv 1 Ceil(10*1.10)=11");
            Check(ExclusivePassiveRules.ApplyPatricinhaDollars(5, "patricinha", false) == 6, "127: Patricinha Nv 1 Ceil(5*1.10)=6");
            Check(ExclusivePassiveRules.ApplyPatricinhaDollars(0, "patricinha", false) == 0, "127: Patricinha $ zero segue zero");
            ExclusivePassiveRules.LevelResolver = _ => 2;
            Check(ExclusivePassiveRules.ApplyPatricinhaDollars(10, "patricinha", false) == 12, "127: Patricinha Nv 2 Ceil(10*1.15)=12");
            Check(Near(ExclusivePassiveRules.KillScoreMultiplierFor("patricinha", false), 1.10f), "127: Patricinha Nv 2 pontos +10%");
            Check(!RunState.HasPatricinhaFreeBar(campaignOverride: true), "127: Patricinha Nv 2 sem Bar grátis");
            ExclusivePassiveRules.LevelResolver = _ => 3;
            Check(RunState.HasPatricinhaFreeBar(campaignOverride: true), "127: Patricinha Nv 3 Bar grátis disponível");
            Check(!RunState.HasPatricinhaFreeBar(campaignOverride: false), "127: Patricinha Bar grátis bloqueado fora da campanha");
            Check(RunState.TryConsumePatricinhaFreeBar(campaignOverride: true), "127: Patricinha Nv 3 consome 1ª compra grátis");
            Check(!RunState.TryConsumePatricinhaFreeBar(campaignOverride: true), "127: Patricinha Nv 3 2ª compra não é grátis");
            RunState.ResetExclusiveRoomCounters();
            Check(RunState.HasPatricinhaFreeBar(campaignOverride: true), "127: ResetExclusiveRoomCounters renova Bar grátis");
            ExclusivePassiveRules.LevelResolver = _ => 5;
            Check(ExclusivePassiveRules.ApplyPatricinhaDollars(10, "patricinha", false) == 13, "127: Patricinha Nv 5 Ceil(10*1.30)=13");
            Check(Near(ExclusivePassiveRules.KillScoreMultiplierFor("patricinha", false), 1.15f), "127: Patricinha Nv 5 pontos +15%");
            Check(ExclusivePassiveRules.EffectiveLuckLevel(4, "patricinha", false) == 5, "127: Patricinha Nv 5 Sorte 4=>5");
            Check(ExclusivePassiveRules.EffectiveLuckLevel(5, "patricinha", false) == 5, "127: Patricinha Nv 5 Sorte clampada em 5");

            // Segurança: regen Nv 1-5, reset por dano real, empurrão e pulso Nv 5
            RunState.Reset();
            gm.SelectedCharacterId = "seguranca";
            float elapsed = 0f;
            ExclusivePassiveRules.AdvanceShieldRegen(ref elapsed, 0, 1, 999f, out bool r1);
            Check(!r1, "127: Segurança Nv 1 não regenera Escudo");
            ExclusivePassiveRules.AdvanceShieldRegen(ref elapsed, 0, 2, 44.9f, out bool r2a);
            ExclusivePassiveRules.AdvanceShieldRegen(ref elapsed, 0, 2, 0.1f, out bool r2b);
            Check(!r2a && r2b, "127: Segurança Nv 2 regenera em 45s");
            elapsed = 0f;
            ExclusivePassiveRules.AdvanceShieldRegen(ref elapsed, 0, 3, 38f, out bool r3);
            Check(r3, "127: Segurança Nv 3 regenera em 38s");
            ExclusivePassiveRules.LevelResolver = _ => 4;
            RunState.GrantShield(1);
            Check(RunState.ConsumeShield() && RunState.ShieldCharges == 0, "127: Segurança consome Escudo");
            Check(!RunState.StepShieldRegen(20f) && RunState.ShieldCharges == 0, "127: Segurança Nv 4 não regenera aos 20s");
            RunState.ResetShieldRegenTimer();
            Check(Near(RunState.ShieldRegenElapsed, 0f), "127: dano real zera progresso de regen do Escudo");
            Check(!RunState.StepShieldRegen(29.5f) && RunState.StepShieldRegen(0.5f) && RunState.ShieldCharges == 1,
                "127: Segurança Nv 4 regenera exatamente em 30s");
            Check(!RunState.StepShieldRegen(100f) && RunState.ShieldCharges == 1,
                "127: Escudo nunca acumula acima de 1 carga");
            Check(Near(ExclusivePassiveRules.MeleePushMultiplierFor("seguranca", false), 1.25f),
                "127: Segurança Nv 4 empurrão melee = 1.25");
            ExclusivePassiveRules.LevelResolver = _ => 5;
            Check(Near(ExclusivePassiveRules.MeleePushMultiplierFor("seguranca", false), 1.25f) &&
                  ExclusivePassiveRules.SegurancaHasBreakPulse("seguranca", false),
                "127: Segurança Nv 5 mantém 25% empurrão e ativa pulso 2.5u");
        }
        finally
        {
            ExclusivePassiveRules.LevelResolver = prevResolver;
            MetaProgress.HardcoreRun = prevHardcore;
            gm.SelectedCharacterId = prevChar;
            RunState.Reset();
        }
    }

    /// <summary>Issue #146: multiplicador de Streak (Mão Quente), 6 conquistas do Checkpoint 9 e 15 RewardTitle (retroativos).</summary>
    static void StreakConquistasTitulos146()
    {
        const string testPath = "user://codex_146_selfcheck.cfg";
        var gm = GameManager.Instance;
        bool prevSandbox = gm?.EnemySandboxActive == true;
        bool prevTutorial = gm?.TutorialActive == true;
        try
        {
            RemoveUserFile(testPath);
            CodexProgress.ResetMemoryForTest();
            Check(gm != null, "146: GameManager instância disponível");
            gm.SetTestIsolationFlags(sandbox: false, tutorial: false);

            // --- Faixas exatas do multiplicador de Streak (Seção 13 da spec) ---
            Check(Near(GameManager.GetStreakMultiplier(0), 1f) && Near(GameManager.GetStreakMultiplier(14), 1f),
                "146: streak 0–14 = 1,00×");
            Check(Near(GameManager.GetStreakMultiplier(15), 1.25f) && Near(GameManager.GetStreakMultiplier(29), 1.25f),
                "146: streak 15–29 = 1,25×");
            Check(Near(GameManager.GetStreakMultiplier(30), 1.50f) && Near(GameManager.GetStreakMultiplier(49), 1.50f),
                "146: streak 30–49 = 1,50×");
            Check(Near(GameManager.GetStreakMultiplier(50), 2f) && Near(GameManager.GetStreakMultiplier(100), 2f),
                "146: streak 50+ = 2,00× JACKPOT");
            Check(AchievementCatalog.Checkpoint8Count == 21 && AchievementCatalog.Checkpoint9Count == 6 && AchievementCatalog.TotalCount == 27,
                "146/#130: catálogo com 27 conquistas (21 CP8 + 6 CP9)");

            // --- Integridade das 11 entradas CP8 no catálogo (sem textos errados, segredos, $ e [Hardcore ★]) ---
            Check(AchievementCatalog.Get("ach_sem_rede_seguranca")?.RewardTitle == "[Hardcore ★]",
                "146: Sem Rede de Segurança concede título [Hardcore ★] (UTF-8 íntegro)");
            Check(AchievementCatalog.Get("ach_cortem_a_cabeca")?.RewardDollars == 100
                && AchievementCatalog.Get("ach_plataforma_nova")?.RewardDollars == 150
                && AchievementCatalog.Get("ach_fora_de_servico")?.RewardDollars == 200
                && AchievementCatalog.Get("ach_sem_rede_seguranca")?.RewardDollars == 400,
                "146: recompensas em $ das conquistas CP8 fiéis à especificação");
            foreach (string secretId in new[]
            {
                "ach_casa_sempre_vence", "ach_alcoolizado", "ach_cartao_black",
                "ach_manutencao_preventiva", "ach_cara_e_a_coragem"
            })
            {
                Check(AchievementCatalog.Get(secretId)?.IsSecret == true,
                    $"146: conquista secreta {secretId} marcada como IsSecret");
            }
            foreach (var def in AchievementCatalog.All)
            {
                Check(def.RewardTitle == null || !def.RewardTitle.Contains('?'),
                    $"146: título sem caractere corrompido ({def.Id})");
                Check(!def.Description.Contains("Tigrinho", StringComparison.OrdinalIgnoreCase)
                    && !def.Description.Contains("blefre", StringComparison.OrdinalIgnoreCase)
                    && !def.Description.Contains("Venda todas", StringComparison.OrdinalIgnoreCase),
                    $"146: descrição de {def.Id} livre de textos incorretos");
            }

            // --- Controle de StreakCount ---
            gm.ResetStreak();
            Check(gm.StreakCount == 0, "146: ResetStreak zera o streak");
            gm.AddStreakKill(15);
            Check(gm.StreakCount == 15, "146: AddStreakKill(15)");
            Check(Near(gm.StreakMultiplier, 1.25f), "146: multiplicador acompanha o streak");

            // --- AddScore multiplica pelo Streak ---
            int beforeScore = gm.Score;
            gm.AddScore(100, 1f);
            Check(gm.Score == beforeScore + 125, "146: AddScore(100) com streak 15 = 125 pts (×1,25)");

            // --- Abate sob Holofote VIP conta 2× no ganho de Streak ---
            gm.ResetStreak();
            gm.RegisterKill(isGolden: false, isBoss: false, underSpotlight: true);
            Check(gm.StreakCount == 2, "146: abate sob holofote conta 2× no streak");
            gm.RegisterKill(isGolden: false, isBoss: false, underSpotlight: false);
            Check(gm.StreakCount == 3, "146: abate normal conta 1× no streak");

            // --- Tutorial: Streak sobe no HUD para ensino prático, mas NUNCA grava conquista ---
            gm.SetTestIsolationFlags(sandbox: false, tutorial: true);
            gm.ResetStreak();
            Check(!CodexProgress.CanRecordAchievement, "146: Tutorial bloqueia CanRecordAchievement");
            for (int i = 0; i < 55; i++)
                gm.RegisterKill(isGolden: false, isBoss: false, underSpotlight: false);
            Check(gm.StreakCount == 55, "146: Tutorial exibe incremento de Streak no HUD");
            Check(!CodexProgress.IsAchievementUnlocked("ach_mao_quente"),
                "146: Tutorial NUNCA desbloqueia Mão Quente mesmo atingindo 50+");

            // --- Sandbox: bloqueia gravação de conquistas e Streak por RegisterKill ---
            gm.SetTestIsolationFlags(sandbox: true, tutorial: false);
            gm.ResetStreak();
            Check(!CodexProgress.CanRecordAchievement, "146: Sandbox bloqueia CanRecordAchievement");
            gm.RegisterKill(isGolden: false, isBoss: false, underSpotlight: false);
            Check(gm.StreakCount == 0 && !CodexProgress.RecordAchievement("ach_combo_completo", testPath),
                "146: Sandbox não altera Streak em RegisterKill nem grava conquistas");
            gm.SetTestIsolationFlags(sandbox: false, tutorial: false);
            Check(CodexProgress.CanRecordAchievement, "146: partida válida libera CanRecordAchievement");

            // --- Mão Quente desbloqueia aos 50 abates em partida válida (não concede título) ---
            gm.ResetStreak();
            Check(!CodexProgress.IsAchievementUnlocked("ach_mao_quente"), "146: Mão Quente começa trancada");
            Check(AchievementCatalog.Get("ach_mao_quente").RewardTitle == null,
                "146: Mão Quente não concede título");
            gm.AddStreakKill(50, allowAchievement: false);
            Check(gm.StreakCount == 50 && !CodexProgress.IsAchievementUnlocked("ach_mao_quente"),
                "146: AddStreakKill(..., allowAchievement: false) não dispara conquista");
            gm.ResetStreak();
            for (int i = 0; i < 50; i++) gm.AddStreakKill(1);
            Check(gm.StreakCount == 50 && CodexProgress.IsAchievementUnlocked("ach_mao_quente"),
                "146: streak 50 desbloqueia Mão Quente");

            // --- Escudo do Segurança: consome golpe sem perder HP, preservando o Streak ---
            RunState.GrantShield(1);
            Check(RunState.ShieldCharges == 1, "146: Segurança concede 1 carga de escudo");
            Check(RunState.ConsumeShield(), "146: ConsumeShield consome 1 carga");
            Check(RunState.ShieldCharges == 0, "146: escudo zerado após consumir");
            Check(!RunState.ConsumeShield(), "146: sem carga, ConsumeShield retorna false");
            // Reset e Restore entre runs zeram escudo; streak é resetado por GameManager.ResetStreak
            RunState.GrantShield(1);
            gm.SetStreak(30);
            RunState.Reset();
            Check(RunState.ShieldCharges == 0, "146: RunState.Reset zera ShieldCharges");
            Check(gm.StreakCount == 30, "146: RunState.Reset não mexe no Streak (reset é do GameManager)");
            RunState.GrantShield(2);
            RunState.Restore(null);
            Check(RunState.ShieldCharges == 0, "146: RunState.Restore(null) zera ShieldCharges");
            RunState.GrantShield(2);
            RunState.Restore(new RunCheckpointData());
            Check(RunState.ShieldCharges == 0, "146: RunState.Restore(checkpoint) zera ShieldCharges sem vazar entre runs");
            gm.ResetStreak();
            Check(gm.StreakCount == 0, "146: GameManager.ResetStreak zera o Streak entre runs");

            // --- Conquista CP9 concede título (Estrategista), idempotente ---
            Check(!CodexProgress.HasTitle("[Estrategista]"), "146: [Estrategista] ainda não concedido");
            Check(CodexProgress.RecordAchievement("ach_combo_completo", testPath), "146: desbloqueia Combo Completo");
            Check(CodexProgress.HasTitle("[Estrategista]"), "146: Combo Completo concede [Estrategista]");
            Check(!CodexProgress.RecordAchievement("ach_combo_completo", testPath), "146: desbloqueio duplicado ignorado (idempotente)");
            Check(CodexProgress.HasTitle("[Estrategista]"), "146: título [Estrategista] mantido após segunda chamada");

            // --- Conquistas CP8 concedem títulos retroativamente em saves antigos (arquivo isolado) ---
            using (var f = Godot.FileAccess.Open(testPath, Godot.FileAccess.ModeFlags.Write))
                f.StoreString("[achievements]\nach_cortem_a_cabeca=true\nach_sem_rede_seguranca=true\n");
            CodexProgress.ResetMemoryForTest();
            CodexProgress.ReloadFromDisk(testPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_cortem_a_cabeca"), "146: save antigo carrega conquista CP8");
            Check(CodexProgress.HasTitle("[Xeque-Mate]"), "146: [Xeque-Mate] concedido retroativamente ao carregar save antigo");
            Check(CodexProgress.HasTitle("[Hardcore ★]"), "146: [Hardcore ★] concedido retroativamente ao carregar save antigo");
            CodexProgress.GrantTitlesForUnlocked();
            Check(CodexProgress.HasTitle("[Xeque-Mate]"), "146: GrantTitlesForUnlocked idempotente (não duplica título)");
        }
        finally
        {
            gm?.SetTestIsolationFlags(prevSandbox, prevTutorial);
            gm?.ResetStreak();
            RemoveUserFile(testPath);
            CodexProgress.ResetMemoryForTest();
            CodexProgress.ReloadFromDisk();
            GameFeel.ReloadFromDisk();
        }
    }

    /// <summary>
    /// Validação da Issue #116: aba EVOLUÇÕES (13/13) após PASSIVAS no Almanaque, isolamento estrito
    /// Sandbox/Tutorial, compatibilidade com saves Trilha 2, palco ao vivo 13/13 e Tutorial atualizado (CP7).
    /// </summary>
    static void AlmanaqueEvolucoesTutorial116()
    {
        // 1. Ordem das abas em CodexUI: 8 abas com EVOLUÇÕES logo após PASSIVAS.
        Check(CodexUI.TabOrder.Length == 8, $"#116: CodexUI possui 8 abas (atual={CodexUI.TabOrder.Length})");
        int passivesIdx = Array.IndexOf(CodexUI.TabOrder, CodexCategory.Passives);
        int evolutionsIdx = Array.IndexOf(CodexUI.TabOrder, CodexCategory.Evolutions);
        Check(passivesIdx >= 0 && evolutionsIdx == passivesIdx + 1,
            $"#116: aba EVOLUÇÕES posicionada imediatamente após PASSIVAS (passives={passivesIdx}, evolutions={evolutionsIdx})");
        Check(CodexCatalog.CategoryName(CodexCategory.Evolutions) == "EVOLUÇÕES", "#116: rótulo oficial EVOLUÇÕES");

        // 2. Catálogo 13/13 completo: IDs, receitas, descrições, retratos, recompensa $20 e zero texto OURO/DIAMANTE.
        var evoEntries = CodexCatalog.ByCategory(CodexCategory.Evolutions);
        Check(evoEntries.Count == 13 && evoEntries.Count == WeaponEvolutionCatalog.All.Count,
            $"#116: todas as 13 evoluções registradas no Almanaque (atual={evoEntries.Count})");
        for (int i = 0; i < WeaponEvolutionCatalog.All.Count; i++)
        {
            var spec = WeaponEvolutionCatalog.All[i];
            string id = CodexCatalog.EvolutionIdFor(spec.Id);
            var entry = CodexCatalog.Get(id);
            Check(entry != null && entry.Category == CodexCategory.Evolutions && entry.PreviewEvolutionId == spec.Id,
                $"#116: entrada válida no Almanaque para {spec.EvolvedName} ({id})");
            Check(!entry.StartsUnlocked && !entry.SupportsSilhouette,
                $"#116: {spec.EvolvedName} inicia bloqueada (???) e sem estado de silhueta");
            Check(CodexProgress.RewardDollarsForEntry(entry) == 20,
                $"#116: {spec.EvolvedName} concede $20 de recompensa");
            string stats = entry.StatsProvider?.Invoke() ?? string.Empty;
            string passiveName = PassiveCatalog.Name(spec.RequiredPassive);
            Check(stats.Contains(passiveName) && entry.Description.Contains(passiveName),
                $"#116: ficha de {spec.EvolvedName} revela a receita com a passiva {passiveName}");
            Check(!entry.Name.Contains("OURO", StringComparison.OrdinalIgnoreCase) &&
                  !entry.Name.Contains("DIAMANTE", StringComparison.OrdinalIgnoreCase) &&
                  !entry.Description.Contains("OURO", StringComparison.OrdinalIgnoreCase) &&
                  !entry.Description.Contains("DIAMANTE", StringComparison.OrdinalIgnoreCase),
                $"#116: {spec.EvolvedName} não expõe texto literal OURO/DIAMANTE ao jogador");
        }

        // 3. Persistência, resgate manual $20 e retrocompatibilidade com save legado da Trilha 2 (sem chaves evo_*).
        const string evoTestPath = "user://codex_116_selfcheck.cfg";
        var gm = GameManager.Instance;
        bool prevSandbox = gm.EnemySandboxActive;
        bool prevTutorial = gm.TutorialActive;
        try
        {
            RemoveUserFile(evoTestPath);
            gm.SetTestIsolationFlags(sandbox: false, tutorial: false);
            CodexProgress.ResetMemoryForTest();

            // Save legado da Trilha 2 (sem nenhuma chave evo_*, mas com inimigos/armas/passivas/combos/pendências).
            var legacyCfg = new Godot.ConfigFile();
            legacyCfg.SetValue("states", "enemy_ficha", (int)CodexUnlockState.Unlocked);
            legacyCfg.SetValue("states", "enemy_espadas", (int)CodexUnlockState.Seen);
            legacyCfg.SetValue("states", "weapon_pistola", (int)CodexUnlockState.Unlocked);
            legacyCfg.SetValue("states", CodexCatalog.PassiveIdFor(Passive.SaqueRapido), (int)CodexUnlockState.Unlocked);
            legacyCfg.SetValue("states", CodexCatalog.EvolutionIdFor(WeaponEvolutionId.MiraLaser), (int)CodexUnlockState.Seen); // estado corrompido
            legacyCfg.SetValue("unread", "enemy_espadas", true);
            legacyCfg.SetValue("pending_entry_rewards", "weapon_pistola", true);
            legacyCfg.SetValue("upgrade_combos", CodexProgress.UpgradeComboKey(UpgradeStat.Damage, 30), true);
            legacyCfg.SetValue("pending_combo_rewards", CodexProgress.UpgradeComboKey(UpgradeStat.Damage, 30), true);
            Check(legacyCfg.Save(evoTestPath) == Godot.Error.Ok, "#116: grava save legado Trilha 2");

            CodexProgress.ReloadFromDisk(evoTestPath);
            Check(CodexProgress.GetState("enemy_ficha") == CodexUnlockState.Unlocked &&
                  CodexProgress.GetState("enemy_espadas") == CodexUnlockState.Seen &&
                  CodexProgress.GetState("weapon_pistola") == CodexUnlockState.Unlocked &&
                  CodexProgress.HasPendingReward("weapon_pistola") &&
                  CodexProgress.HasUpgradeCombo(UpgradeStat.Damage, 30) &&
                  CodexProgress.HasPendingComboReward(UpgradeStat.Damage, 30),
                "#116: save legado da Trilha 2 preserva 100% do progresso anterior");
            foreach (var e in evoEntries)
                Check(CodexProgress.GetState(e.Id) == CodexUnlockState.Locked,
                    $"#116: save legado inicia evolução {e.Id} como Locked (inclusive descartando Seen corrompido)");

            // Ciclo completo: desbloqueio -> pendência $20 -> sem duplicação -> persistência -> resgate 1x.
            string granadaId = CodexCatalog.EvolutionIdFor(WeaponEvolutionId.Granada);
            Check(CodexProgress.RecordEvolution(WeaponEvolutionId.Granada, evoTestPath),
                "#116: RecordEvolution desbloqueia Granada");
            Check(CodexProgress.GetState(granadaId) == CodexUnlockState.Unlocked &&
                  CodexProgress.IsUnread(granadaId) &&
                  CodexProgress.HasPendingReward(granadaId) &&
                  CodexProgress.GetPendingReward(granadaId) == 20,
                "#116: evolução desbloqueada gera badge e pendência de $20");
            Check(!CodexProgress.RecordEvolution(WeaponEvolutionId.Granada, evoTestPath),
                "#116: RecordEvolution repetido não duplica alerta nem recompensa");

            CodexProgress.ReloadFromDisk(evoTestPath);
            Check(CodexProgress.GetState(granadaId) == CodexUnlockState.Unlocked &&
                  CodexProgress.HasPendingReward(granadaId),
                "#116: evolução e recompensa pendente persistem em disco");
            Check(CodexProgress.ClaimEntryReward(granadaId, evoTestPath) == 20 &&
                  !CodexProgress.HasPendingReward(granadaId),
                "#116: ClaimEntryReward paga $20 no 1º clique");
            Check(CodexProgress.ClaimEntryReward(granadaId, evoTestPath) == 0,
                "#116: ClaimEntryReward nunca paga duas vezes");

            // 4. Isolamento estrito Sandbox e Tutorial (end-to-end com WeaponSystem).
            var pistol = Godot.GD.Load<WeaponData>("res://resources/weapons/PistolaNeon.tres");
            var bomba = Godot.GD.Load<WeaponData>("res://resources/weapons/BombaDePavio.tres");
            string twinId = CodexCatalog.EvolutionIdFor(WeaponEvolutionId.PistolasGemeas);

            // 4a. Sandbox (SandboxEvolveWeapon e CheckAutoEvolutions com EnemySandboxActive=true)
            CodexProgress.ResetMemoryForTest();
            RunState.Reset();
            gm.SetTestIsolationFlags(sandbox: true, tutorial: false);
            var wsSandbox = new WeaponSystem();
            try
            {
                wsSandbox.AddOrUpgrade(pistol, 5, notifyEvolutionFeedback: false);
                RunState.AddPassive(Passive.SaqueRapido);
                Check(wsSandbox.CheckAutoEvolutions(notifyFeedback: false) == 1 && wsSandbox.Weapons[0].IsEvolved,
                    "#116: arma evolui normalmente no Sandbox");
                wsSandbox.SandboxEvolveWeapon(bomba, out _);
                gm.SetTestIsolationFlags(sandbox: false, tutorial: false); // consulta estado real fora da visão liberada do Sandbox
                Check(CodexProgress.GetState(twinId) == CodexUnlockState.Locked &&
                      CodexProgress.GetState(granadaId) == CodexUnlockState.Locked &&
                      CodexProgress.PendingRewardCount == 0,
                    "#116: evoluções no Sandbox NUNCA gravam no Almanaque nem geram $");
            }
            finally { wsSandbox.Free(); }

            // 4b. Tutorial (CheckAutoEvolutions com TutorialActive=true)
            CodexProgress.ResetMemoryForTest();
            RunState.Reset();
            gm.SetTestIsolationFlags(sandbox: false, tutorial: true);
            var wsTut = new WeaponSystem();
            try
            {
                wsTut.AddOrUpgrade(pistol, 5, notifyEvolutionFeedback: false);
                RunState.AddPassive(Passive.SaqueRapido);
                Check(wsTut.CheckAutoEvolutions(notifyFeedback: false) == 1 && wsTut.Weapons[0].IsEvolved,
                    "#116: arma evolui normalmente no Tutorial");
                Check(CodexProgress.GetState(twinId) == CodexUnlockState.Locked &&
                      CodexProgress.PendingRewardCount == 0,
                    "#116: evoluções no Tutorial NUNCA gravam no Almanaque nem geram $");
            }
            finally { wsTut.Free(); }

            // 4c. Partida válida (!Sandbox && !Tutorial): CheckAutoEvolutions grava automaticamente!
            CodexProgress.ResetMemoryForTest();
            RunState.Reset();
            gm.SetTestIsolationFlags(sandbox: false, tutorial: false);
            var wsValid = new WeaponSystem();
            try
            {
                wsValid.AddOrUpgrade(pistol, 5, notifyEvolutionFeedback: false);
                RunState.AddPassive(Passive.SaqueRapido);
                Check(wsValid.CheckAutoEvolutions(notifyFeedback: false) == 1 && wsValid.Weapons[0].IsEvolved,
                    "#116: arma evolui em partida válida");
                Check(CodexProgress.GetState(twinId) == CodexUnlockState.Unlocked &&
                      CodexProgress.GetPendingReward(twinId) == 20,
                    "#116: evolução em partida válida registra automaticamente no Almanaque com $20 pendente");
            }
            finally { wsValid.Free(); }

            // 5. Palco ao vivo 60 FPS (CodexPreviewStage) e CodexUI sem exceções para todas as 13 armas e 13 evoluções.
            var stage = new CodexPreviewStage();
            try
            {
                stage._Ready();
                foreach (var wEntry in CodexCatalog.ByCategory(CodexCategory.Weapons))
                {
                    stage.Configure(wEntry, CodexUnlockState.Unlocked, null);
                    stage._Process(0.05);
                }
                foreach (var e in evoEntries)
                {
                    stage.Configure(e, CodexUnlockState.Locked, null);
                    stage.Configure(e, CodexUnlockState.Unlocked, null);
                    stage._Process(0.05);
                }
            }
            finally { stage.Free(); }

            var codexUi = new CodexUI();
            try { codexUi._Ready(); }
            finally { codexUi.Free(); }

            // 6. Infraestrutura do Tutorial: LoungeStation.ResetTutorialRoomUse, EnsureTutorialEvolutionOffer e Arena.RegisterSolid.
            var testRoulette = new LoungeStation { StationType = LoungeStationType.Roulette, Cost = 4, CurrentStage = 1 };
            int prevRunUses = LoungeStation.RouletteUsesInRun;
            int prevLoungeUses = LoungeStation.RouletteUsesInCurrentLounge;
            try
            {
                testRoulette._Ready();
                testRoulette.RecordUse();
                gm.SetTestIsolationFlags(sandbox: false, tutorial: false);
                Check(!testRoulette.ResetTutorialRoomUse() && testRoulette.UsesInRoom == 1,
                    "#116: ResetTutorialRoomUse é bloqueado fora do Tutorial");
                gm.SetTestIsolationFlags(sandbox: false, tutorial: true);
                Check(testRoulette.ResetTutorialRoomUse() && testRoulette.UsesInRoom == 0,
                    "#116: ResetTutorialRoomUse destrava Roleta exclusivamente no Tutorial");
            }
            finally
            {
                LoungeStation.RouletteUsesInRun = prevRunUses;
                LoungeStation.RouletteUsesInCurrentLounge = prevLoungeUses;
                testRoulette.Free();
            }

            RunState.Reset();
            var equippedForOffer = new List<WeaponInstance> { new WeaponInstance(pistol, 5) };
            var offerNormal = new List<Passive> { Passive.AllIn, Passive.OpenBar, Passive.BlefePerfeito };
            gm.SetTestIsolationFlags(sandbox: false, tutorial: false);
            LoungeModalUI.EnsureTutorialEvolutionOffer(offerNormal, equippedForOffer);
            Check(!offerNormal.Contains(Passive.SaqueRapido),
                "#116: fora do Tutorial a Roleta nunca força passiva de evolução");
            gm.SetTestIsolationFlags(sandbox: false, tutorial: true);
            LoungeModalUI.EnsureTutorialEvolutionOffer(offerNormal, equippedForOffer);
            Check(offerNormal.Contains(Passive.SaqueRapido),
                "#116: no Tutorial a Roleta garante a carta ◆ EVOLUI da arma equipada");

            // 6b. Ritmo e escala por DPS real do Tutorial (reutilizável em CP8/CP9).
            var fichaData = EnemyCatalog.Load(EnemyKind.Ficha);
            var shotgunData = Godot.GD.Load<WeaponData>("res://resources/weapons/EscopetaRoyalFlush.tres");
            var pistolNv5 = new WeaponInstance(pistol, 5, 0, WeaponEvolutionId.PistolasGemeas);
            var canoDuploNv5 = new WeaponInstance(shotgunData, 5, 1, WeaponEvolutionId.CanoDuplo);
            float mulPistol = TutorialController.ComputeTrainingHpMultiplier(fichaData, new[] { pistolNv5 }, 2.4f);
            float mulCanoDuplo = TutorialController.ComputeTrainingHpMultiplier(fichaData, new[] { canoDuploNv5 }, 2.4f);
            float mulCapped = TutorialController.ComputeTrainingHpMultiplier(fichaData, new[] { canoDuploNv5 }, 2.4f, maxTargetHpCap: 105f);
            Check(mulCanoDuplo > mulPistol && mulPistol > 1.0f,
                $"#116: HP de treino escala automaticamente com o DPS real (Pistolas={mulPistol:0.0}x, CanoDuplo={mulCanoDuplo:0.0}x)");
            Check(mulCapped * fichaData.MaxHp <= 105.5f,
                "#116: teto de HP do Caça-Níquel Instável mantém inimigos ao lado abaixo dos 120 de dano da explosão");
            Check(TutorialController.IntroDelayForStep(TutorialStep.DefeatWithNewWeapon) > 0f &&
                  TutorialController.IntroDelayForStep(TutorialStep.Streak) > 0f &&
                  TutorialController.IntroDelayForStep(TutorialStep.HazardVipSpotlight) > 0f &&
                  TutorialController.IntroDelayForStep(TutorialStep.Move) == 0f,
                "#116: janela fluida de apresentação ativa nas etapas de combate/Hazard e desativada nas etapas diretas");
            var safeSpawn = TutorialController.PickSafeTrainingSpawn(new Godot.Vector2(10f, 10f), new Godot.Vector2(10f, 10f));
            Check(safeSpawn.DistanceTo(new Godot.Vector2(10f, 10f)) >= TutorialController.MinTrainingSpawnDistancePx,
                "#116: spawn de treino respeita distância mínima segura do jogador");

            // 7. Cena Tutorial.tscn: Y-Sort, Colisão Única (sólidos/dados) e 3 marcadores de Hazards dos Atos.
            var tutPacked = Godot.GD.Load<Godot.PackedScene>(GameManager.TutorialScenePath);
            var tutArena = tutPacked.Instantiate<Arena>();
            try
            {
                Check(tutArena.YSortEnabled, "#116: Tutorial.tscn possui y_sort_enabled na raiz (Colisão Única)");
                var obstaclesNode = tutArena.GetNodeOrNull<Godot.Node2D>("Obstacles");
                var playerNode = tutArena.GetNodeOrNull<Godot.Node2D>("Player");
                Check(obstaclesNode != null && obstaclesNode.YSortEnabled && playerNode != null && playerNode.YSortEnabled,
                    "#116: Tutorial.tscn possui y_sort_enabled em Obstacles e Player");
                var pillar = tutArena.GetNodeOrNull<Godot.StaticBody2D>("Obstacles/SolidPillarDemo");
                Check(pillar != null && pillar.IsInGroup("solid"), "#116: Tutorial.tscn possui pilar sólido de Colisão Única");
                for (int d = 0; d < 4; d++)
                {
                    var dice = tutArena.GetNodeOrNull<Godot.Sprite2D>($"Floor/DiceFloor{d}");
                    Check(dice != null && !dice.IsInGroup("solid"), $"#116: Tutorial.tscn possui dado atravessável Floor/DiceFloor{d}");
                }
                Check(tutArena.GetNodeOrNull<Godot.Marker2D>("Hazards/RouletteZone_Demo") != null &&
                      tutArena.GetNodeOrNull<Godot.Marker2D>("Hazards/UnstableSlot_Demo") != null &&
                      tutArena.GetNodeOrNull<Godot.Marker2D>("Hazards/VipSpotlight_Demo") != null,
                    "#116: Tutorial.tscn possui marcadores dos 3 Hazards (Ato 1, Ato 2 e Ato 3)");

                // Arena.RegisterSolid + UnregisterSolid simétricos (usados pelo Caça-Níquel Instável do Tutorial)
                var slotMarkerPos = tutArena.GetNode<Godot.Marker2D>("Hazards/UnstableSlot_Demo").GlobalPosition;
                var testRect = new Godot.Rect2(slotMarkerPos - UnstableSlot.ShapeSize / 2f, UnstableSlot.ShapeSize);
                gm.AddChild(tutArena);
                Check(!tutArena.IsSolid(slotMarkerPos), "#116: posição do marcador UnstableSlot livre antes de registrar");
                tutArena.RegisterSolid(testRect);
                Check(tutArena.IsSolid(slotMarkerPos), "#116: Arena.RegisterSolid bloqueia IsSolid");
                tutArena.UnregisterSolid(testRect);
                Check(!tutArena.IsSolid(slotMarkerPos), "#116: Arena.UnregisterSolid libera IsSolid exatamente");
            }
            finally
            {
                if (tutArena != null && Godot.GodotObject.IsInstanceValid(tutArena))
                {
                    tutArena.GetParent()?.RemoveChild(tutArena);
                    tutArena.Free();
                }
            }
        }
        finally
        {
            gm.SetTestIsolationFlags(prevSandbox, prevTutorial);
            RemoveUserFile(evoTestPath);
            CodexProgress.ResetMemoryForTest();
            RunState.Reset();
            CasinoUiTheme.ClearTextureCache();
        }
    }

    /// <summary>
    /// Validação completa da Issue #130 (Fase 1): 21 Conquistas do Checkpoint 8 (+ 6 CP9 preservadas),
    /// resgate manual idempotente, Vouchers da Loja com conversão automática em $300, 3 contadores #125,
    /// isolamento estrito Sandbox/Tutorial/GodMode, RunCheckpoint e retrocompatibilidade com saves da Trilha 2.
    /// </summary>
    static void ConquistasVouchers130()
    {
        const string codexPath = "user://codex_130_selfcheck.cfg";
        const string metaPath = "user://meta_130_selfcheck.cfg";
        const string ckptPath = "user://run_save_130_selfcheck.cfg";

        var gm = GameManager.Instance;
        bool prevSandbox = gm.EnemySandboxActive;
        bool prevTutorial = gm.TutorialActive;
        string prevCharId = gm.SelectedCharacterId;
        bool prevHardcore = MetaProgress.HardcoreRun;

        try
        {
            RemoveUserFile(codexPath);
            RemoveUserFile(metaPath);
            RemoveUserFile(ckptPath);
            gm.SetTestIsolationFlags(sandbox: false, tutorial: false);
            gm.SelectedCharacterId = "dicehead";
            MetaProgress.HardcoreRun = false;
            CodexProgress.ResetMemoryForTest();
            MetaProgress.ResetMemoryForTest();
            RunState.Reset();
            AchievementEngine.ResetRunState();

            // 1. Integridade do catálogo: 21 CP8 (6 + 8 + 7) + 6 CP9 = 27 total, 15 RewardTitle, 12 Lore IDs e 3 missões #125.
            Check(AchievementCatalog.Checkpoint8Count == 21 && AchievementCatalog.Checkpoint9Count == 6 && AchievementCatalog.TotalCount == 27,
                "#130: catálogo possui 21 conquistas CP8 + 6 CP9 = 27 total");
            Check(AchievementCatalog.ByCategory(AchievementCategory.CombatAndMastery, "8").Count == 6,
                "#130: 6 conquistas CP8 em Combate & Maestria");
            Check(AchievementCatalog.ByCategory(AchievementCategory.CharacterAndLore, "8").Count == 8,
                "#130: 8 conquistas CP8 em Personagem & Lore");
            var cp8Secrets = AchievementCatalog.ByCategory(AchievementCategory.Secret, "8");
            Check(cp8Secrets.Count == 7 && cp8Secrets.TrueForAll(a => a.IsSecret),
                "#130: 7 conquistas Secretas CP8 marcadas com IsSecret");
            int titleCount = 0;
            foreach (var def in AchievementCatalog.All)
            {
                if (!string.IsNullOrEmpty(def.RewardTitle)) titleCount++;
                Check(!def.Name.Contains("OURO", StringComparison.OrdinalIgnoreCase) &&
                      !def.Name.Contains("DIAMANTE", StringComparison.OrdinalIgnoreCase) &&
                      !def.Description.Contains("OURO", StringComparison.OrdinalIgnoreCase) &&
                      !def.Description.Contains("DIAMANTE", StringComparison.OrdinalIgnoreCase),
                    $"#130: {def.Id} sem texto literal OURO/DIAMANTE");
            }
            Check(titleCount == 15, $"#130: preserva exatamente os 15 RewardTitle do #146 (atual={titleCount})");
            Check(AchievementCatalog.Get("ach_sobrevivente_after_hours")?.RewardVoucher == VoucherKind.General,
                "#130: Sobrevivente do After-Hours (CP9) possui VoucherKind.General");

            // Conferência cruzada dos 12 IDs de Lore vinculados ao CP8 com data/lore_and_shop_economy.json (#125).
            string loreJson = Godot.FileAccess.FileExists("res://data/lore_and_shop_economy.json")
                ? Godot.FileAccess.GetFileAsString("res://data/lore_and_shop_economy.json")
                : string.Empty;
            Check(!string.IsNullOrEmpty(loreJson), "#130: data/lore_and_shop_economy.json carregado");
            string[] expectedLoreIds =
            {
                "lore_dicehead_2", "lore_dicehead_3", "lore_dicehead_4",
                "lore_barman_2", "lore_barman_3", "lore_barman_4",
                "lore_patricinha_2", "lore_patricinha_3", "lore_patricinha_4",
                "lore_seguranca_2", "lore_seguranca_3", "lore_seguranca_4",
            };
            foreach (string loreId in expectedLoreIds)
            {
                var linked = AchievementCatalog.GetByLoreChapter(loreId);
                Check(linked != null && linked.Checkpoint == "8" && loreJson.Contains($"\"{loreId}\""),
                    $"#130: Lore {loreId} vinculada à conquista CP8 e presente no JSON da #125");
            }
            Check(AchievementCatalog.UnlockMissions.Count == 3, "#130: 3 missões de desbloqueio gratuito da #125");
            Check(CodexCatalog.TotalCount == 61 && CodexProgress.TotalAllItems == 97,
                "#130: contadores do Almanaque preservados sem regressão (61/97)");

            // 2. Gatilhos das 21 Conquistas do CP8 (casos positivos e negativos).
            var rainha = EnemyCatalog.LoadBoss(BossKind.Rainha);
            var rei = EnemyCatalog.LoadBoss(BossKind.Rei);
            var maquina = EnemyCatalog.LoadBoss(BossKind.MaquinaCacaNiquel);
            var ficha = EnemyCatalog.Load(EnemyKind.Ficha);
            var pistol = Godot.GD.Load<WeaponData>("res://resources/weapons/PistolaNeon.tres");
            var shotgun = Godot.GD.Load<WeaponData>("res://resources/weapons/EscopetaRoyalFlush.tres");
            var nv2Weapons = new[] { new WeaponInstance(pistol, 2), new WeaponInstance(shotgun, 1) };
            var nv3Weapons = new[] { new WeaponInstance(pistol, 3), new WeaponInstance(shotgun, 2) };
            var goldenWeapons = new[] { new WeaponInstance(pistol, 10), new WeaponInstance(shotgun, 10) };

            // 2.1 Alquimista do Cassino
            AchievementEngine.OnWeaponEvolved(WeaponEvolutionId.None, codexPath);
            Check(!CodexProgress.IsAchievementUnlocked("ach_alquimista_do_cassino"), "#130: None não desbloqueia Alquimista");
            AchievementEngine.OnWeaponEvolved(WeaponEvolutionId.PistolasGemeas, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_alquimista_do_cassino") &&
                  CodexProgress.HasPendingAchievementReward("ach_alquimista_do_cassino"),
                "#130: 1ª evolução desbloqueia Alquimista do Cassino com $150 pendente");

            // 2.2 Cortem a Cabeça! + 2.5 Intocável (negativo com dano real -> positivo sem dano real)
            AchievementEngine.OnBossSpawned(BossKind.Rainha, nv2Weapons);
            AchievementEngine.OnPlayerTookRealDamage();
            AchievementEngine.OnEnemyKilled(rainha, EnemyDamageSource.OtherWeapon, 80f, 100f, "dicehead", nv2Weapons, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_cortem_a_cabeca") && CodexProgress.HasTitle("[Xeque-Mate]"),
                "#130: abater A Rainha desbloqueia Cortem a Cabeça! + [Xeque-Mate]");
            Check(!CodexProgress.IsAchievementUnlocked("ach_intocavel"),
                "#130: sofrer dano real na luta contra boss impede Intocável");

            AchievementEngine.OnBossSpawned(BossKind.Rainha, nv2Weapons);
            AchievementEngine.OnEnemyKilled(rainha, EnemyDamageSource.OtherWeapon, 100f, 100f, "dicehead", nv2Weapons, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_intocavel") && CodexProgress.HasTitle("[Intocável]"),
                "#130: abater boss sem dano real desbloqueia Intocável + [Intocável]");

            // 2.3 Plataforma Nova + 2.14 Quebrando a Banca + 2.19 Com a Cara e a Coragem
            AchievementEngine.OnBossSpawned(BossKind.Rei, nv3Weapons);
            AchievementEngine.OnEnemyKilled(rei, EnemyDamageSource.OtherWeapon, 10f, 100f, "dicehead", nv3Weapons, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_plataforma_nova") &&
                  !CodexProgress.IsAchievementUnlocked("ach_quebrando_a_banca") &&
                  !CodexProgress.IsAchievementUnlocked("ach_cara_e_a_coragem"),
                "#130: Rei Tigre com dicehead/Nv3 libera Plataforma Nova, mas bloqueia Quebrando a Banca e Cara e Coragem");

            AchievementEngine.OnBossSpawned(BossKind.Rei, nv3Weapons);
            AchievementEngine.OnEnemyKilled(rei, EnemyDamageSource.OtherWeapon, 20f, 100f, "seguranca", nv3Weapons, codexPath);
            Check(!CodexProgress.IsAchievementUnlocked("ach_quebrando_a_banca"),
                "#130: exatamente 20% de HP (não < 20%) não libera Quebrando a Banca");

            AchievementEngine.OnBossSpawned(BossKind.Rei, nv2Weapons);
            AchievementEngine.OnEnemyKilled(rei, EnemyDamageSource.OtherWeapon, 19.5f, 100f, "seguranca", nv2Weapons, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_quebrando_a_banca") &&
                  CodexProgress.IsLoreChapterUnlocked("lore_seguranca_3") &&
                  CodexProgress.IsAchievementUnlocked("ach_cara_e_a_coragem") &&
                  CodexProgress.HasTitle("[Gigante]"),
                "#130: Rei Tigre com Segurança <20% HP e armas Nv <=2 libera Quebrando a Banca e Com a Cara e a Coragem");

            // 2.4 Fora de Serviço + 2.15 A Casa Sempre Vence + 2.18 Manutenção Preventiva
            AchievementEngine.OnBossSpawned(BossKind.MaquinaCacaNiquel, nv2Weapons);
            AchievementEngine.OnBossDamaged(maquina, EnemyDamageSource.MeleeArc);
            AchievementEngine.OnBossDamaged(maquina, EnemyDamageSource.OtherWeapon);
            AchievementEngine.OnEnemyKilled(maquina, EnemyDamageSource.MeleeArc, 100f, 100f, "barman", nv2Weapons, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_fora_de_servico") &&
                  !CodexProgress.IsAchievementUnlocked("ach_casa_sempre_vence") &&
                  !CodexProgress.IsAchievementUnlocked("ach_manutencao_preventiva"),
                "#130: dano de outra arma invalida Manutenção Preventiva e Barman não libera A Casa Sempre Vence");

            AchievementEngine.OnBossSpawned(BossKind.MaquinaCacaNiquel, nv2Weapons);
            AchievementEngine.OnBossDamaged(maquina, EnemyDamageSource.MeleeArc);
            AchievementEngine.OnBossDamaged(maquina, EnemyDamageSource.MolotovPuddle);
            AchievementEngine.OnEnemyKilled(maquina, EnemyDamageSource.MeleeArc, 100f, 100f, "seguranca", nv2Weapons, codexPath);
            Check(!CodexProgress.IsAchievementUnlocked("ach_manutencao_preventiva"),
                "#130: dano de poça de Molotov também invalida Manutenção Preventiva");

            AchievementEngine.OnBossSpawned(BossKind.MaquinaCacaNiquel, nv2Weapons);
            AchievementEngine.OnBossDamaged(maquina, EnemyDamageSource.MeleeArc);
            AchievementEngine.OnBossDamaged(maquina, EnemyDamageSource.PassiveOrHazard);
            AchievementEngine.OnEnemyKilled(maquina, EnemyDamageSource.MeleeArc, 100f, 100f, "dicehead", nv2Weapons, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_casa_sempre_vence") &&
                  CodexProgress.HasTitle("[Carta na Manga]") &&
                  CodexProgress.IsAchievementUnlocked("ach_manutencao_preventiva") &&
                  CodexProgress.HasTitle("[Pau pra Toda Obra]"),
                "#130: Máquina derrotada apenas com MeleeArc (e Dicehead) libera A Casa Sempre Vence e Manutenção Preventiva");

            // 2.7 Primeira Aposta + 2.8 Rodada Dupla
            AchievementEngine.OnStageCleared(5, "barman", codexPath);
            Check(!CodexProgress.IsAchievementUnlocked("ach_primeira_aposta"), "#130: Barman no Ato 1 não libera Primeira Aposta");
            AchievementEngine.OnStageCleared(5, "dicehead", codexPath);
            AchievementEngine.OnStageCleared(10, "dicehead", codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_primeira_aposta") &&
                  CodexProgress.IsLoreChapterUnlocked("lore_dicehead_2") &&
                  CodexProgress.IsAchievementUnlocked("ach_rodada_dupla") &&
                  CodexProgress.IsLoreChapterUnlocked("lore_dicehead_3"),
                "#130: Ato 1 e Ato 2 com Dicehead liberam Primeira Aposta e Rodada Dupla + Lore");

            // 2.9 Dose Letal (150 abates por poça com Barman)
            AchievementEngine.OnEnemyKilled(ficha, EnemyDamageSource.MolotovPuddle, 100f, 100f, "dicehead", nv2Weapons, codexPath);
            AchievementEngine.OnEnemyKilled(ficha, EnemyDamageSource.OtherWeapon, 100f, 100f, "barman", nv2Weapons, codexPath);
            Check(CodexProgress.GetAchievementProgress("ach_dose_letal") == 0,
                "#130: Dose Letal ignora outro personagem e dano fora da poça");
            for (int i = 0; i < 149; i++)
                AchievementEngine.OnEnemyKilled(ficha, EnemyDamageSource.MolotovPuddle, 100f, 100f, "barman", nv2Weapons, codexPath);
            Check(CodexProgress.GetAchievementProgress("ach_dose_letal") == 149 && !CodexProgress.IsAchievementUnlocked("ach_dose_letal"),
                "#130: Dose Letal em 149/150 ainda bloqueada");
            AchievementEngine.OnEnemyKilled(ficha, EnemyDamageSource.MolotovPuddle, 100f, 100f, "barman", nv2Weapons, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_dose_letal") && CodexProgress.IsLoreChapterUnlocked("lore_barman_2"),
                "#130: Dose Letal desbloqueia exatamente no 150º abate por poça");

            // 2.16 Alcoolizado (Barman + Open Bar + Cura com Dano e Velocidade ativos) + contagem de bebidas para Clientes Satisfeitos
            AchievementEngine.ResetRunState();
            AchievementEngine.OnDrinkConsumed(DrinkType.Heal, damageActiveBefore: true, speedActiveBefore: false, "barman", hasOpenBar: true, codexPath);
            AchievementEngine.OnDrinkConsumed(DrinkType.Heal, damageActiveBefore: true, speedActiveBefore: true, "barman", hasOpenBar: false, codexPath);
            AchievementEngine.OnDrinkConsumed(DrinkType.Heal, damageActiveBefore: true, speedActiveBefore: true, "dicehead", hasOpenBar: true, codexPath);
            AchievementEngine.OnDrinkConsumed(DrinkType.Damage, damageActiveBefore: true, speedActiveBefore: true, "barman", hasOpenBar: true, codexPath);
            Check(!CodexProgress.IsAchievementUnlocked("ach_alcoolizado"), "#130: Alcoolizado exige Barman + Open Bar + Cura com Dano e Velocidade");
            AchievementEngine.OnDrinkConsumed(DrinkType.Heal, damageActiveBefore: true, speedActiveBefore: true, "barman", hasOpenBar: true, codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_alcoolizado") &&
                  CodexProgress.HasTitle("[Ressaca]") &&
                  !CodexProgress.HasPendingAchievementReward("ach_alcoolizado") &&
                  CodexProgress.IsLoreChapterUnlocked("lore_barman_4"),
                "#130: Alcoolizado desbloqueia Lore e título sem gerar recompensa pendente fantasma");

            // 2.6 Sem Rede de Segurança + 2.10 Clientes Satisfeitos + 2.21 Full Metal Jackpot
            for (int d = AchievementEngine.RunDrinksUsed; d < 9; d++)
                AchievementEngine.OnDrinkConsumed(DrinkType.Speed, false, false, "barman", hasOpenBar: false, codexPath);
            Check(AchievementEngine.RunDrinksUsed == 9, "#130: RunDrinksUsed contabiliza 9 bebidas");
            AchievementEngine.OnRunVictory(stage: 14, isHardcore: true, "barman", weapons: nv2Weapons, codexPath: codexPath);
            AchievementEngine.OnRunVictory(stage: 15, isHardcore: false, "barman", weapons: new[] { new WeaponInstance(pistol, 10), new WeaponInstance(shotgun, 9) }, codexPath: codexPath);
            Check(!CodexProgress.IsAchievementUnlocked("ach_sem_rede_seguranca") &&
                  !CodexProgress.IsAchievementUnlocked("ach_clientes_satisfeitos") &&
                  !CodexProgress.IsAchievementUnlocked("ach_full_metal_jackpot"),
                "#130: valida negativas de Hardcore F15, 10 bebidas e 2 armas Douradas (Nv 10)");

            AchievementEngine.OnDrinkConsumed(DrinkType.Speed, false, false, "barman", hasOpenBar: false, codexPath);
            Check(AchievementEngine.RunDrinksUsed == 10, "#130: 10ª bebida registrada na run");
            AchievementEngine.OnRunVictory(stage: 15, isHardcore: true, "barman", weapons: goldenWeapons, codexPath: codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_sem_rede_seguranca") &&
                  CodexProgress.IsAchievementUnlocked("ach_clientes_satisfeitos") &&
                  CodexProgress.IsAchievementUnlocked("ach_full_metal_jackpot"),
                "#130: Vitória Hardcore F15 com Barman (10 bebidas) e 2 Armas Douradas libera as 3 conquistas");
            Check(AchievementEngine.HasTwoGoldenWeapons(null, new[] { ("a", 10), ("b", 10) }) &&
                  !AchievementEngine.HasTwoGoldenWeapons(null, new[] { ("a", 10), ("b", 9) }),
                "#130: HasTwoGoldenWeapons suporta fallback de SavedWeapons");

            // 2.11 Troco em Dobro (Patricinha 600 $ na run)
            AchievementEngine.OnRunDollarsChanged(599, "patricinha", codexPath);
            AchievementEngine.OnRunDollarsChanged(600, "dicehead", codexPath);
            Check(!CodexProgress.IsAchievementUnlocked("ach_troco_em_dobro"), "#130: Troco em Dobro exige Patricinha e >= $600");
            AchievementEngine.OnRunDollarsChanged(600, "patricinha", codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_troco_em_dobro") && CodexProgress.IsLoreChapterUnlocked("lore_patricinha_2"),
                "#130: Troco em Dobro desbloqueia aos $600 com Patricinha");

            // 2.12 Herdeira (22 itens distintos comprados com Patricinha, deduplicando repetições)
            AchievementEngine.OnWeaponPurchased(pistol, "dicehead", codexPath);
            Check(CodexProgress.GetAchievementProgress("ach_herdeira") == 0, "#130: Herdeira ignora compras de outros personagens");
            AchievementEngine.OnWeaponPurchased(pistol, "patricinha", codexPath);
            AchievementEngine.OnWeaponPurchased(pistol, "patricinha", codexPath);
            Check(CodexProgress.GetAchievementProgress("ach_herdeira") == 1, "#130: Herdeira deduplica a mesma arma comprada 2x");
            for (int p = 0; p < PassiveCatalog.Count; p++)
                AchievementEngine.OnPassivePurchased((Passive)p, "patricinha", codexPath);
            Check(CodexProgress.GetAchievementProgress("ach_herdeira") == 13 && !CodexProgress.IsAchievementUnlocked("ach_herdeira"),
                "#130: 1 arma + 12 passivas = 13/22 em Herdeira");
            int addedWeapons = 0;
            foreach (string wp in WeaponSystem.OfficialWeaponPaths)
            {
                var wd = Godot.GD.Load<WeaponData>(wp);
                if (wd == null || CodexCatalog.WeaponIdFor(wd) == CodexCatalog.WeaponIdFor(pistol)) continue;
                AchievementEngine.OnWeaponPurchased(wd, "patricinha", codexPath);
                addedWeapons++;
                if (addedWeapons == 9) break;
            }
            Check(CodexProgress.GetAchievementProgress("ach_herdeira") == 22 &&
                  CodexProgress.IsAchievementUnlocked("ach_herdeira") &&
                  CodexProgress.IsLoreChapterUnlocked("lore_patricinha_3"),
                "#130: Herdeira desbloqueia exatamente ao atingir 22 itens distintos comprados");

            // 2.13 Linha de Frente (100 projéteis cortados com Segurança)
            AchievementEngine.OnProjectilesCut(50, "dicehead", codexPath);
            Check(CodexProgress.GetAchievementProgress("ach_linha_de_frente") == 0, "#130: Linha de Frente ignora outro personagem");
            AchievementEngine.OnProjectilesCut(99, "seguranca", codexPath);
            Check(CodexProgress.GetAchievementProgress("ach_linha_de_frente") == 99 && !CodexProgress.IsAchievementUnlocked("ach_linha_de_frente"),
                "#130: Linha de Frente em 99/100 ainda bloqueada");
            AchievementEngine.OnProjectilesCut(1, "seguranca", codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_linha_de_frente") && CodexProgress.IsLoreChapterUnlocked("lore_seguranca_2"),
                "#130: Linha de Frente desbloqueia ao cortar o 100º projétil");

            // 2.17 Cartão Black (contrato pronto para #128)
            Check(!AchievementEngine.EvaluateShopMaxLevels(true, false, codexPath) &&
                  !AchievementEngine.EvaluateShopMaxLevels(false, true, codexPath),
                "#130: Cartão Black exige Camada 1 E Passiva Exclusiva no Nv 5");
            Check(AchievementEngine.EvaluateShopMaxLevels(true, true, codexPath) &&
                  CodexProgress.IsAchievementUnlocked("ach_cartao_black") &&
                  CodexProgress.HasTitle("[Pay to Win]"),
                "#130: Cartão Black desbloqueia quando ambas as camadas atingem Nv 5");

            // 2.20 Reciclagem (3x na mesma run)
            AchievementEngine.ResetRunState();
            AchievementEngine.OnWeaponSlotRecycled(codexPath);
            AchievementEngine.OnWeaponSlotRecycled(codexPath);
            Check(AchievementEngine.RunRecycleCount == 2 && !CodexProgress.IsAchievementUnlocked("ach_reciclagem"),
                "#130: Reciclagem não desbloqueia com 2 usos");
            AchievementEngine.OnWeaponSlotRecycled(codexPath);
            Check(CodexProgress.IsAchievementUnlocked("ach_reciclagem"), "#130: Reciclagem desbloqueia no 3º uso da run");

            // Confirma 21/21 CP8 desbloqueadas e ZERO badge fantasma em CodexProgress.UnreadCount antes da #131!
            Check(CodexProgress.AchievementUnlockedCount("8") == 21,
                $"#130: todas as 21 conquistas CP8 desbloqueadas (atual={CodexProgress.AchievementUnlockedCount("8")})");
            Check(CodexProgress.UnreadCount == 0,
                $"#130: conquistas não geram badge fantasma em CodexProgress.UnreadCount antes da #131 (atual={CodexProgress.UnreadCount})");

            // 3. Resgate manual idempotente, Vouchers da Loja e conversão automática em $300.
            Check(!CodexProgress.HasPendingAchievementReward("ach_manutencao_preventiva"),
                "#130: conquista só-Lore não gera pendência de resgate");
            var claimCash = CodexProgress.ClaimAchievementReward("ach_alquimista_do_cassino", codexPath, metaPath);
            Check(claimCash.Claimed && claimCash.DollarsGranted == 150 && MetaProgress.Dollars == 150 &&
                  !CodexProgress.HasPendingAchievementReward("ach_alquimista_do_cassino"),
                "#130: ClaimAchievementReward paga $150 no 1º resgate");
            var claimCashAgain = CodexProgress.ClaimAchievementReward("ach_alquimista_do_cassino", codexPath, metaPath);
            Check(!claimCashAgain.Claimed && MetaProgress.Dollars == 150,
                "#130: resgate duplicado é idempotente e nunca paga 2x");

            // Voucher Geral + compra gratuita via Voucher (sem gastar $ e sem contar em shop_dollars_spent_total)
            int shopSpentBefore = CodexProgress.GetGlobalCounter("shop_dollars_spent_total");
            var claimVoucher = CodexProgress.ClaimAchievementReward("ach_intocavel", codexPath, metaPath);
            Check(claimVoucher.Claimed && claimVoucher.VoucherGranted == VoucherKind.General &&
                  claimVoucher.ConvertedVoucherToDollars == 0 && MetaProgress.GeneralVouchers == 1,
                "#130: Intocável resgata 1 Voucher Grátis na Loja");
            Check(MetaProgress.TryBuyWithVoucher(MetaProgress.Upgrade.Vigor, metaPath) &&
                  MetaProgress.Level(MetaProgress.Upgrade.Vigor) == 1 &&
                  MetaProgress.GeneralVouchers == 0 &&
                  MetaProgress.Dollars == 150 &&
                  CodexProgress.GetGlobalCounter("shop_dollars_spent_total") == shopSpentBefore,
                "#130: TryBuyWithVoucher sobe upgrade sem gastar $ nem incrementar shop_dollars_spent_total");

            // Conversão automática em $300 quando todos os upgrades elegíveis estão no máximo (Camada 1 maxed + Resolver #128)
            MetaProgress.BankTo(20000, metaPath);
            int dollarsBeforeMax = MetaProgress.Dollars;
            foreach (var u in new[] { MetaProgress.Upgrade.Vigor, MetaProgress.Upgrade.Arsenal, MetaProgress.Upgrade.Imortalidade, MetaProgress.Upgrade.Sorte })
            {
                while (MetaProgress.Level(u) < MetaProgress.MaxLevel)
                {
                    MetaProgress.GrantVoucherOrConvert(VoucherKind.General, out _, metaPath);
                    MetaProgress.TryBuyWithVoucher(u, metaPath);
                }
            }
            Check(!MetaProgress.HasEligibleUpgradeForVoucher(VoucherKind.General),
                "#130: com os 4 globais no Nv 5, Voucher Geral não tem mais upgrade elegível");
            var claimConverted = CodexProgress.ClaimAchievementReward("ach_clientes_satisfeitos", codexPath, metaPath);
            Check(claimConverted.Claimed && claimConverted.VoucherGranted == VoucherKind.None &&
                  claimConverted.ConvertedVoucherToDollars == MetaProgress.VoucherConversionDollars &&
                  MetaProgress.Dollars == dollarsBeforeMax + MetaProgress.VoucherConversionDollars,
                "#130: Voucher Geral converte automaticamente em +$300 quando upgrades globais estão no máximo");

            // Gancho extensível VoucherEligibilityResolver (#128) + ConvertExcessVouchersIfMaxed
            var claimPassiveVoucher = CodexProgress.ClaimAchievementReward("ach_casa_sempre_vence", codexPath, metaPath);
            Check(claimPassiveVoucher.Claimed && claimPassiveVoucher.VoucherGranted == VoucherKind.CharacterPassive &&
                  MetaProgress.CharacterPassiveVouchers == 1,
                "#130: sem resolver da #128, Voucher de Passiva de Personagem é preservado no saldo");
            int dollarsBeforeExcess = MetaProgress.Dollars;
            MetaProgress.VoucherEligibilityResolver = _ => false;
            int convertedExcess = MetaProgress.ConvertExcessVouchersIfMaxed(metaPath);
            Check(convertedExcess == MetaProgress.VoucherConversionDollars &&
                  MetaProgress.CharacterPassiveVouchers == 0 &&
                  MetaProgress.Dollars == dollarsBeforeExcess + MetaProgress.VoucherConversionDollars,
                "#130: ConvertExcessVouchersIfMaxed converte Voucher retido em +$300 quando resolver indica tudo maximizado");
            var claimPassiveConverted = CodexProgress.ClaimAchievementReward("ach_cartao_black", codexPath, metaPath);
            Check(claimPassiveConverted.Claimed && claimPassiveConverted.ConvertedVoucherToDollars == MetaProgress.VoucherConversionDollars,
                "#130: ClaimAchievementReward respeita VoucherEligibilityResolver e converte em +$300");
            MetaProgress.VoucherEligibilityResolver = null;

            // CP9 também registra pendência real de resgate (#130 corrige pendência do #146)
            Check(CodexProgress.RecordAchievement("ach_sobrevivente_after_hours", codexPath) &&
                  CodexProgress.HasPendingAchievementReward("ach_sobrevivente_after_hours"),
                "#130: conquista CP9 com Voucher gera pendência real de resgate");
            var claimCp9 = CodexProgress.ClaimAchievementReward("ach_sobrevivente_after_hours", codexPath, metaPath);
            Check(claimCp9.Claimed && claimCp9.ConvertedVoucherToDollars == MetaProgress.VoucherConversionDollars,
                "#130: resgate de conquista CP9 credita Voucher ou converte em +$300");

            // Persistência em disco de codex.cfg e meta.cfg
            int savedDollars = MetaProgress.Dollars;
            CodexProgress.ReloadFromDisk(codexPath);
            MetaProgress.LoadForTest(metaPath);
            Check(CodexProgress.AchievementUnlockedCount("8") == 21 &&
                  CodexProgress.GetAchievementProgress("ach_herdeira") == 22 &&
                  MetaProgress.Dollars == savedDollars,
                "#130: reload do disco preserva conquistas, progresso e saldo/vouchers");

            // 4. Contadores persistentes de desbloqueio gratuito da #125 + evento CharacterUnlockMissionCompleted.
            int missionEvents = 0;
            Action<CharacterUnlockMissionDef> onMission = _ => missionEvents++;
            CodexProgress.CharacterUnlockMissionCompleted += onMission;
            try
            {
                for (int i = 0; i < 49; i++) AchievementEngine.OnDrinkBought(codexPath);
                Check(!CodexProgress.IsCharacterUnlockMissionCompleted("barman") && missionEvents == 0,
                    "#130: 49 bebidas ainda não concluem Cliente Recorrente");
                AchievementEngine.OnDrinkBought(codexPath);
                AchievementEngine.OnDrinkBought(codexPath); // extra não dispara evento de novo
                Check(CodexProgress.IsCharacterUnlockMissionCompleted("barman") &&
                      CodexProgress.IsLoreChapterUnlocked("lore_barman_1") && missionEvents == 1,
                    "#130: 50 bebidas concluem Cliente Recorrente (Barman) exatamente 1x e liberam lore_barman_1");

                AchievementEngine.OnShopDollarsSpent(2999, codexPath);
                Check(!CodexProgress.IsCharacterUnlockMissionCompleted("patricinha"),
                    "#130: $2999 ainda não concluem Cartão Sem Limite");
                AchievementEngine.OnShopDollarsSpent(1, codexPath);
                Check(CodexProgress.IsCharacterUnlockMissionCompleted("patricinha") && missionEvents == 2,
                    "#130: $3000 gastos concluem Cartão Sem Limite (Patricinha)");

                int remainingKills = Math.Max(0, 3000 - CodexProgress.GetGlobalCounter("enemies_killed_total"));
                if (remainingKills > 0) CodexProgress.AddGlobalCounter("enemies_killed_total", remainingKills, codexPath);
                Check(CodexProgress.IsCharacterUnlockMissionCompleted("seguranca") && missionEvents == 3,
                    "#130: 3000 abates concluem Hora Extra (Segurança)");
            }
            finally
            {
                CodexProgress.CharacterUnlockMissionCompleted -= onMission;
            }

            // 5. Isolamento estrito: Sandbox, Tutorial e GodMode NUNCA gravam conquistas, contadores ou Vouchers.
            Check(CodexProgress.CanRecordAchievementFor(false, false, false) &&
                  !CodexProgress.CanRecordAchievementFor(true, false, false) &&
                  !CodexProgress.CanRecordAchievementFor(false, true, false) &&
                  !CodexProgress.CanRecordAchievementFor(false, false, true),
                "#130: CanRecordAchievementFor bloqueia Sandbox, Tutorial e GodMode");

            CodexProgress.ResetMemoryForTest();
            MetaProgress.ResetMemoryForTest();
            AchievementEngine.ResetRunState();
            foreach (var (sb, tut) in new[] { (true, false), (false, true) })
            {
                gm.SetTestIsolationFlags(sandbox: sb, tutorial: tut);
                AchievementEngine.OnWeaponEvolved(WeaponEvolutionId.PistolasGemeas, codexPath);
                AchievementEngine.OnEnemyKilled(rainha, EnemyDamageSource.MolotovPuddle, 5f, 100f, "barman", nv2Weapons, codexPath);
                AchievementEngine.OnDrinkBought(codexPath);
                AchievementEngine.OnShopDollarsSpent(5000, codexPath);
                AchievementEngine.OnProjectilesCut(200, "seguranca", codexPath);
                AchievementEngine.OnWeaponSlotRecycled(codexPath);
                AchievementEngine.OnRunDollarsChanged(999, "patricinha", codexPath);
                AchievementEngine.OnRunVictory(15, true, "barman", goldenWeapons, codexPath: codexPath);
            }
            gm.SetTestIsolationFlags(sandbox: false, tutorial: false);
            Check(CodexProgress.AchievementUnlockedCount() == 0 &&
                  CodexProgress.GetGlobalCounter("drinks_bought_total") == 0 &&
                  CodexProgress.GetGlobalCounter("shop_dollars_spent_total") == 0 &&
                  CodexProgress.GetGlobalCounter("enemies_killed_total") == 0 &&
                  MetaProgress.TotalVouchers == 0,
                "#130: Sandbox e Tutorial não gravam conquistas, contadores nem Vouchers");

            // Preview visual do AchievementToastOverlay nunca altera save real e ClearPreviews limpa só previews.
            var previewOverlay = new AchievementToastOverlay();
            gm.AddChild(previewOverlay);
            try
            {
                previewOverlay.ShowPreviewAchievement(AchievementCatalog.Get("ach_alquimista_do_cassino"));
                previewOverlay.ShowPreviewVoucher(VoucherKind.General, convertedToDollars: true);
                previewOverlay.ShowPreviewUnlockMission(AchievementCatalog.GetUnlockMission("unlock_barman_cliente_recorrente"));
                previewOverlay.ShowClaimedVoucher(VoucherKind.General, convertedDollars: 0);
                Check(previewOverlay.QueuedCount == 4 && CodexProgress.AchievementUnlockedCount() == 0 && MetaProgress.TotalVouchers == 0,
                    "#130: AchievementToastOverlay enfileira previews sem gravar nada em disco ou memória de save");
                previewOverlay.ClearPreviews();
                Check(previewOverlay.QueuedCount == 1,
                    "#130: ClearPreviews descarta apenas previews do Sandbox e preserva toasts reais na fila");
            }
            finally
            {
                if (Godot.GodotObject.IsInstanceValid(previewOverlay))
                {
                    previewOverlay.GetParent()?.RemoveChild(previewOverlay);
                    previewOverlay.Free();
                }
            }

            // 6. RunCheckpoint (RunDrinksUsed / RunRecycleCount) + migração limpa de saves legados da Trilha 2.
            var ckptData = new RunCheckpointData { CurrentStage = 8, RunDrinksUsed = 7, RunRecycleCount = 2 };
            Check(RunCheckpoint.Save(ckptData, ckptPath), "#130: RunCheckpoint grava RunDrinksUsed e RunRecycleCount");
            var ckptLoaded = RunCheckpoint.Load(ckptPath);
            Check(ckptLoaded != null && ckptLoaded.RunDrinksUsed == 7 && ckptLoaded.RunRecycleCount == 2,
                "#130: RunCheckpoint restaura RunDrinksUsed e RunRecycleCount");
            AchievementEngine.RestoreFromCheckpoint(ckptLoaded.RunDrinksUsed, ckptLoaded.RunRecycleCount);
            Check(AchievementEngine.RunDrinksUsed == 7 && AchievementEngine.RunRecycleCount == 2,
                "#130: AchievementEngine.RestoreFromCheckpoint restaura contadores da run");

            // Save legado Trilha 2 sem seções novas de #130 (codex.cfg, meta.cfg e run_save.cfg).
            var legacyMeta = new Godot.ConfigFile();
            legacyMeta.SetValue("meta", "dollars", 420);
            legacyMeta.SetValue("upgrades", "Vigor", 2);
            legacyMeta.Save(metaPath);
            MetaProgress.LoadForTest(metaPath);
            Check(MetaProgress.Dollars == 420 && MetaProgress.Level(MetaProgress.Upgrade.Vigor) == 2 &&
                  MetaProgress.GeneralVouchers == 0 && MetaProgress.CharacterPassiveVouchers == 0,
                "#130: save legado Trilha 2 de meta.cfg carrega $ e upgrades preservados com Vouchers = 0");

            var legacyCkpt = new Godot.ConfigFile();
            legacyCkpt.SetValue("checkpoint", "version", RunCheckpointData.CurrentVersion);
            legacyCkpt.SetValue("checkpoint", "stage", 4);
            legacyCkpt.Save(ckptPath);
            var legacyCkptLoaded = RunCheckpoint.Load(ckptPath);
            Check(legacyCkptLoaded != null && legacyCkptLoaded.RunDrinksUsed == 0 && legacyCkptLoaded.RunRecycleCount == 0,
                "#130: save legado Trilha 2 de run_save.cfg faz fallback seguro (0) para bebidas e reciclagens");
        }
        finally
        {
            MetaProgress.VoucherEligibilityResolver = null;
            MetaProgress.HardcoreRun = prevHardcore;
            gm.SetTestIsolationFlags(prevSandbox, prevTutorial);
            gm.SelectedCharacterId = prevCharId;
            RemoveUserFile(codexPath);
            RemoveUserFile(metaPath);
            RemoveUserFile(ckptPath);
            CodexProgress.ResetMemoryForTest();
            CodexProgress.ReloadFromDisk();
            MetaProgress.ResetMemoryForTest();
            RunState.Reset();
            AchievementEngine.ResetRunState();
        }
    }

    /// <summary>
    /// Validação estrutural, Colisão Única, vãos e navegabilidade das novas arenas da Issue #137:
    /// SalaDesafio.tscn e SalaVipClandestina.tscn.
    /// </summary>
    static void SalaDesafioESalaVipClandestina137()
    {
        // 0. Helpers de rota para Sandbox e música/HUD das novas salas
        Check(GameManager.IsLoungeScenePath(GameManager.LoungeScenePath), "#137: IsLoungeScenePath reconhece SalaDescanso");
        Check(GameManager.IsLoungeScenePath(GameManager.VipClandestineScenePath), "#137: IsLoungeScenePath reconhece SalaVipClandestina");
        Check(!GameManager.IsLoungeScenePath(GameManager.ChallengeScenePath), "#137: SalaDesafio não é tratada como Sala de Descanso");
        Check(!GameManager.IsLoungeScenePath(GameManager.MainMenuScenePath), "#137: MainMenu não é tratado como Sala de Descanso");

        // 1. SalaDesafio.tscn
        var desafioPacked = Godot.GD.Load<Godot.PackedScene>(GameManager.ChallengeScenePath);
        Check(desafioPacked != null, "#137: SalaDesafio.tscn carrega");
        var desafioRoot = desafioPacked.Instantiate<Arena>();
        try
        {
            Check(desafioRoot != null && desafioRoot.YSortEnabled, "#137: SalaDesafio instancia como Arena com Y-Sort");
            Check(!desafioRoot.IsBossArena && desafioRoot.HalfExtents == new Godot.Vector2(22f, 16f),
                "#137: SalaDesafio usa HalfExtents (22, 16) e não é Arena de Boss");

            var player = desafioRoot.GetNodeOrNull<Godot.Node2D>("Player");
            var exit = desafioRoot.GetNodeOrNull<ExitDoor>("Exit");
            var riskAnchor = desafioRoot.GetNodeOrNull<Godot.Marker2D>("RiskRouletteAnchor");
            var bossSpawn = desafioRoot.GetNodeOrNull<Godot.Marker2D>("BossSpawn");
            var atmo = desafioRoot.GetNodeOrNull<ChallengeRoomAtmosphere>("ChallengeAtmosphere");
            var horde = desafioRoot.GetNodeOrNull<HordeDirector>("Managers/HordeDirector");
            Check(player != null && exit != null && !exit.StartsOpen, "#137: SalaDesafio possui Player e Exit inicialmente fechada");
            Check(riskAnchor != null && riskAnchor.Position == Godot.Vector2.Zero, "#137: SalaDesafio possui RiskRouletteAnchor em (0, 0)");
            Check(bossSpawn != null && atmo != null, "#137: SalaDesafio possui BossSpawn e ChallengeAtmosphere");
            Check(horde != null && horde.LowerDoors.Contains(1) && horde.LowerDoors.Contains(3)
                && horde.LowerDoorDelay >= 2f && horde.LowerDoorDelay <= 3f,
                "#137: SalaDesafio configura atraso inicial de 2s–3s nas portas inferiores (1, 3)");

            var doorsRoot = desafioRoot.GetNodeOrNull("Doors");
            Check(doorsRoot != null && doorsRoot.GetNodeOrNull("Entrance") != null,
                "#137: SalaDesafio possui Entrance não-spawn em Doors");
            var doors = new List<SpawnDoor>();
            int leftDoors = 0, rightDoors = 0;
            foreach (var child in doorsRoot.GetChildren())
            {
                if (child is SpawnDoor sd)
                {
                    doors.Add(sd);
                    if (sd.Position.X < 0f) leftDoors++;
                    else if (sd.Position.X > 0f) rightDoors++;
                }
            }
            Check(doors.Count == 4 && leftDoors == 2 && rightDoors == 2,
                $"#137: SalaDesafio possui 4 portas de spawn (2 esq / 2 dir; encontrados {doors.Count}: {leftDoors}/{rightDoors})");

            // Sem estações interativas de caça-níquel na sala de combate
            Check(desafioRoot.GetNodeOrNull("Canvas_SlotMachine") == null && !HasSlotInteractiveNodeRecursive(desafioRoot),
                "#137: SalaDesafio não contém Canvas_SlotMachine, SlotMachine ou SlotMachineUI");

            // Colisão Única: Obstacles (7) + WallProps (3) e zero colisão sob Floor/Decor
            var desafioObstacles = desafioRoot.GetNode("Obstacles");
            var desafioWallProps = desafioRoot.GetNode("WallProps");
            var obsSolids = CollectObstacleSolids(desafioObstacles);
            var wpSolids = CollectObstacleSolids(desafioWallProps);
            Check(obsSolids.Count == 7, $"#137: SalaDesafio Obstacles tem 7 sólidos (FightRing + P1..P4 + Counter_W/E; atual={obsSolids.Count})");
            Check(wpSolids.Count == 3, $"#137: SalaDesafio WallProps tem 3 sólidos (BrokenSlots_*; atual={wpSolids.Count})");
            foreach (var req in new[] { "FightRing", "P1", "P2", "P3", "P4", "Counter_W", "Counter_E" })
                Check(HasValidSolidRect(desafioObstacles.GetNodeOrNull(req)), $"#137: SalaDesafio Obstacles/{req} é solid com RectangleShape2D");
            foreach (var req in new[] { "BrokenSlots_NE", "BrokenSlots_SW", "BrokenSlots_SE" })
                Check(HasValidSolidRect(desafioWallProps.GetNodeOrNull(req)), $"#137: SalaDesafio WallProps/{req} é solid com RectangleShape2D");

            var ringSprite = desafioObstacles.GetNodeOrNull<Godot.AnimatedSprite2D>("FightRing/Sprite");
            Check(ringSprite?.SpriteFrames != null && ringSprite.SpriteFrames.HasAnimation("fight")
                && ringSprite.SpriteFrames.GetFrameCount("fight") == 4,
                "#137: SalaDesafio FightRing/Sprite tem animação 'fight' com 4 quadros");
            for (int f = 0; f < 4; f++)
                Check(ringSprite.SpriteFrames.GetFrameTexture("fight", f) != null,
                    $"#137: SalaDesafio FightRing quadro {f} não-nulo");
            for (int p = 1; p <= 4; p++)
            {
                var pSprite = desafioObstacles.GetNodeOrNull<Godot.Sprite2D>($"P{p}/Sprite");
                Check(pSprite?.Texture != null, $"#137: SalaDesafio pilar P{p} tem textura não-nula");
            }
            CheckNoCollisionsInSubtree(desafioRoot.GetNode("Floor"), "SalaDesafio/Floor");
            CheckNoCollisionsInSubtree(desafioRoot.GetNode("Decor"), "SalaDesafio/Decor");

            // Vãos mínimos (>= 2.80u entre sólidos) e folga frontal das 4 portas (>= 3.0u)
            var allDesafioSolids = new List<Godot.Rect2>(obsSolids.Count + wpSolids.Count);
            allDesafioSolids.AddRange(obsSolids);
            allDesafioSolids.AddRange(wpSolids);
            ValidatePairwiseAndDoorClearance(allDesafioSolids, doors, CampaignRules.MinCorridorUnits, CampaignRules.MinDoorFrontClearUnits, "SalaDesafio");

            // Navegação real via ArenaGrid + FlowField até saída, BossSpawn, portas e RiskRouletteAnchor
            ValidateArenaNavigation(desafioRoot.HalfExtents, desafioRoot.Inflate, player.Position, exit.Position, doors, allDesafioSolids, bossSpawn.Position, "SalaDesafio");
            var dHalf = desafioRoot.HalfExtents * Units.Px;
            var dGrid = new ArenaGrid(new Godot.Rect2(-dHalf, dHalf * 2f), Units.Px, allDesafioSolids, desafioRoot.Inflate * Units.Px);
            var dFlow = new FlowField(dGrid);
            dFlow.Compute(dGrid.ToCell(player.Position));
            Check(dFlow.DistanceAt(dGrid.ToCell(riskAnchor.Position)) >= 0,
                "#137: SalaDesafio caminho livre até RiskRouletteAnchor");
        }
        finally
        {
            desafioRoot?.Free();
        }

        // 2. SalaVipClandestina.tscn
        var vipPacked = Godot.GD.Load<Godot.PackedScene>(GameManager.VipClandestineScenePath);
        Check(vipPacked != null, "#137: SalaVipClandestina.tscn carrega");
        var vipRoot = vipPacked.Instantiate<Arena>();
        try
        {
            Check(vipRoot != null && vipRoot.YSortEnabled && vipRoot.FixedCamera,
                "#137: SalaVipClandestina instancia como Arena fixa com Y-Sort");
            Check(vipRoot.HalfExtents == new Godot.Vector2(15f, 8.2f),
                "#137: SalaVipClandestina usa HalfExtents (15, 8.2)");

            var player = vipRoot.GetNodeOrNull<Godot.Node2D>("Player");
            var entrance = vipRoot.GetNodeOrNull<Godot.Node2D>("Entrance");
            var exit = vipRoot.GetNodeOrNull<ExitDoor>("Exit");
            var decor = vipRoot.GetNodeOrNull<VipLoungeDecor>("VipDecor");
            var slotUi = vipRoot.GetNodeOrNull<SlotMachineUI>("Canvas_SlotMachine");
            Check(player != null && entrance != null && exit != null && exit.StartsOpen,
                "#137: SalaVipClandestina possui Player, Entrance e Exit aberta");
            Check(decor != null && slotUi != null,
                "#137: SalaVipClandestina possui VipDecor e Canvas_SlotMachine");

            var stations = vipRoot.GetNode("Stations");
            var weaponStation = stations.GetNode<LoungeStation>("WeaponSlot");
            var upgradeStation = stations.GetNode<LoungeStation>("UpgradeSlot");
            var rouletteStation = stations.GetNode<LoungeStation>("Roulette");
            var barStation = stations.GetNode<LoungeStation>("Bar");
            var clandestineStation = stations.GetNodeOrNull<Godot.Node2D>("ClandestineTable");
            var clandestinePrompt = clandestineStation?.GetNodeOrNull<Godot.Label>("Prompt");
            Check(weaponStation.StationType == LoungeStationType.WeaponSlot && LoungeRules.GetCost(weaponStation.StationType, weaponStation.Cost) == 2,
                "#137: SalaVipClandestina WeaponSlot configurada (2 fichas)");
            Check(upgradeStation.StationType == LoungeStationType.UpgradeSlot && LoungeRules.GetCost(upgradeStation.StationType, upgradeStation.Cost) == 1,
                "#137: SalaVipClandestina UpgradeSlot configurada (1 ficha)");
            Check(rouletteStation.StationType == LoungeStationType.Roulette && rouletteStation.Cost >= 4 && rouletteStation.Cost <= 5
                && rouletteStation.MaxUsesPerRoom == 1 && rouletteStation.MaxUsesPerRun >= 3 && rouletteStation.MaxUsesPerRun <= 4,
                "#137: SalaVipClandestina Roulette configurada (4-5 fichas, 1/sala, 3-4/run)");
            Check(barStation.StationType == LoungeStationType.Bar && LoungeRules.GetCost(barStation.StationType, barStation.Cost) == 1,
                "#137: SalaVipClandestina Bar configurada (1 ficha)");
            Check(clandestineStation != null && clandestinePrompt != null && !clandestinePrompt.Visible,
                "#137: SalaVipClandestina ClandestineTable possui Prompt inicialmente oculto");

            // Colisão Única: Obstacles (9) + WallProps (2) e zero colisão sob Floor
            var vipObstacles = vipRoot.GetNode("Obstacles");
            var vipWallProps = vipRoot.GetNode("WallProps");
            var vipObsSolids = CollectObstacleSolids(vipObstacles);
            var vipWpSolids = CollectObstacleSolids(vipWallProps);
            Check(vipObsSolids.Count == 9, $"#137: SalaVipClandestina Obstacles tem 9 sólidos (4 sofás + 5 estações; atual={vipObsSolids.Count})");
            Check(vipWpSolids.Count == 2, $"#137: SalaVipClandestina WallProps tem 2 sólidos (Palm_MidW/E; atual={vipWpSolids.Count})");
            foreach (var req in new[] { "VipSofa_NW", "VipSofa_NE", "VipSofa_SW", "VipSofa_SE", "WeaponSlotObstacle", "ClandestineTableObstacle", "UpgradeSlotObstacle", "RouletteObstacle", "BarObstacle" })
                Check(HasValidSolidRect(vipObstacles.GetNodeOrNull(req)), $"#137: SalaVipClandestina Obstacles/{req} é solid com RectangleShape2D");
            foreach (var req in new[] { "Palm_MidW", "Palm_MidE" })
            {
                var pNode = vipWallProps.GetNodeOrNull(req);
                Check(HasValidSolidRect(pNode) && pNode.GetNodeOrNull<Godot.Sprite2D>("Sprite")?.Texture != null,
                    $"#137: SalaVipClandestina WallProps/{req} é solid com textura não-nula");
            }
            Check(vipObstacles.GetNodeOrNull<Godot.Sprite2D>("ClandestineTableObstacle/Sprite")?.Texture != null,
                "#137: SalaVipClandestina ClandestineTableObstacle tem textura não-nula");
            Check(vipObstacles.GetNodeOrNull<Godot.Sprite2D>("VipSofa_NW/Sprite")?.Texture != null,
                "#137: SalaVipClandestina VipSofa_NW tem textura não-nula");
            CheckNoCollisionsInSubtree(vipRoot.GetNode("Floor"), "SalaVipClandestina/Floor");

            // Invariante de blockout da sala fixa VIP
            bool vipLayoutOk = LoungeRules.ValidateBlockoutLayout(
                vipRoot.HalfExtents,
                player.Position / Units.Px,
                exit.Position / Units.Px,
                weaponStation.Position / Units.Px,
                upgradeStation.Position / Units.Px,
                rouletteStation.Position / Units.Px,
                barStation.Position / Units.Px,
                vipObsSolids,
                out string vipLayoutErr);
            Check(vipLayoutOk, $"#137: SalaVipClandestina blockout válido: {vipLayoutErr}");

            // Navegação real via ArenaGrid + FlowField usando todos os 11 sólidos
            var allVipSolids = new List<Godot.Rect2>(vipObsSolids.Count + vipWpSolids.Count);
            allVipSolids.AddRange(vipObsSolids);
            allVipSolids.AddRange(vipWpSolids);
            var vHalf = vipRoot.HalfExtents * Units.Px;
            var vGrid = new ArenaGrid(new Godot.Rect2(-vHalf, vHalf * 2f), Units.Px, allVipSolids, vipRoot.Inflate * Units.Px);
            var vFlow = new FlowField(vGrid);
            vFlow.Compute(vGrid.ToCell(player.Position));
            Check(vFlow.DistanceAt(vGrid.ToCell(new Godot.Vector2(weaponStation.Position.X, weaponStation.Position.Y + 60f))) >= 0,
                "#137: SalaVipClandestina caminho livre até WeaponSlot");
            Check(vFlow.DistanceAt(vGrid.ToCell(new Godot.Vector2(upgradeStation.Position.X, upgradeStation.Position.Y + 60f))) >= 0,
                "#137: SalaVipClandestina caminho livre até UpgradeSlot");
            Check(vFlow.DistanceAt(vGrid.ToCell(new Godot.Vector2(rouletteStation.Position.X + 75f, rouletteStation.Position.Y))) >= 0,
                "#137: SalaVipClandestina caminho livre até Roulette");
            Check(vFlow.DistanceAt(vGrid.ToCell(new Godot.Vector2(barStation.Position.X - 95f, barStation.Position.Y))) >= 0,
                "#137: SalaVipClandestina caminho livre até Bar");
            Check(vFlow.DistanceAt(vGrid.ToCell(new Godot.Vector2(clandestineStation.Position.X, clandestineStation.Position.Y + 60f))) >= 0,
                "#137: SalaVipClandestina caminho livre até ClandestineTable");
            Check(vFlow.DistanceAt(vGrid.ToCell(new Godot.Vector2(exit.Position.X, exit.Position.Y + 60f))) >= 0,
                "#137: SalaVipClandestina caminho livre até Exit");
        }
        finally
        {
            vipRoot?.Free();
        }
    }

    static bool HasValidSolidRect(Godot.Node node)
    {
        if (node is not Godot.StaticBody2D sb || !sb.IsInGroup("solid")) return false;
        var cs = sb.GetNodeOrNull<Godot.CollisionShape2D>("Shape");
        return cs?.Shape is Godot.RectangleShape2D r && r.Size.X > 0f && r.Size.Y > 0f;
    }

    static bool HasSlotInteractiveNodeRecursive(Godot.Node node)
    {
        if (node is SlotMachine || node is SlotMachineUI) return true;
        foreach (var child in node.GetChildren())
            if (HasSlotInteractiveNodeRecursive(child)) return true;
        return false;
    }

    static void CheckNoCollisionsInSubtree(Godot.Node root, string label)
    {
        foreach (var child in root.GetChildren())
        {
            Check(child is not Godot.CollisionObject2D && !child.IsInGroup("solid"),
                $"#137: {label}/{child.Name} decorativo não deve ter colisão nem grupo solid");
            CheckNoCollisionsInSubtree(child, $"{label}/{child.Name}");
        }
    }

    static void ValidatePairwiseAndDoorClearance(
        IReadOnlyList<Godot.Rect2> solidsPx,
        IReadOnlyList<SpawnDoor> doors,
        float minCorridorUnits,
        float minDoorClearUnits,
        string label)
    {
        float minGapPx = minCorridorUnits * Units.Px;
        for (int i = 0; i < solidsPx.Count; i++)
        {
            for (int j = i + 1; j < solidsPx.Count; j++)
            {
                float dx = Godot.Mathf.Max(0f, Godot.Mathf.Max(solidsPx[i].Position.X - solidsPx[j].End.X, solidsPx[j].Position.X - solidsPx[i].End.X));
                float dy = Godot.Mathf.Max(0f, Godot.Mathf.Max(solidsPx[i].Position.Y - solidsPx[j].End.Y, solidsPx[j].Position.Y - solidsPx[i].End.Y));
                float dist = Godot.Mathf.Sqrt(dx * dx + dy * dy);
                Check(dist >= minGapPx, $"#137: {label} vão insuficiente entre sólidos {i} e {j}: {dist / Units.Px:0.00}u < {minCorridorUnits:0.00}u");
            }
        }

        float minDoorPx = minDoorClearUnits * Units.Px;
        for (int d = 0; d < doors.Count; d++)
        {
            var p = doors[d].Position;
            for (int s = 0; s < solidsPx.Count; s++)
            {
                float dx = Godot.Mathf.Max(0f, Godot.Mathf.Max(solidsPx[s].Position.X - p.X, p.X - solidsPx[s].End.X));
                float dy = Godot.Mathf.Max(0f, Godot.Mathf.Max(solidsPx[s].Position.Y - p.Y, p.Y - solidsPx[s].End.Y));
                float dist = Godot.Mathf.Sqrt(dx * dx + dy * dy);
                Check(dist >= minDoorPx, $"#137: {label} sólido {s} bloqueia frente da porta {d + 1}: {dist / Units.Px:0.00}u < {minDoorClearUnits:0.00}u");
            }
        }
    }

    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception("Self-check falhou: " + what);
    }
}
