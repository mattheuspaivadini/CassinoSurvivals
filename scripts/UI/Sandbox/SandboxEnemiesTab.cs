using System.Collections.Generic;
using Godot;
using static SandboxWidgets;

public sealed class SandboxEnemiesTab : SandboxTab
{
    public override string Title => "INIMIGOS";

    static readonly int[] SpawnMultipliers = { 1, 10, 50, 100 };
    readonly Button[] spawnMultButtons = new Button[SpawnMultipliers.Length];
    int spawnMultiplier = 1;
    Button forceLockButton, forceFuryButton, finishStageButton;
    Label bossInfoLabel;

    protected override void Build(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader("INIMIGOS (QUANTIDADE POR CLIQUE)"));
        var multRow = new HBoxContainer();
        multRow.AddThemeConstantOverride("separation", 5);
        page.AddChild(multRow);
        for (int i = 0; i < SpawnMultipliers.Length; i++)
        {
            int mult = SpawnMultipliers[i];
            var mb = MakeButton($"{mult}×", () => SetSpawnMultiplier(mult), mult == spawnMultiplier ? UiTone.Gold : UiTone.Slate, 13);
            multRow.AddChild(mb);
            spawnMultButtons[i] = mb;
        }

        var enemyGrid = new GridContainer { Columns = 2 };
        enemyGrid.AddThemeConstantOverride("h_separation", 6);
        enemyGrid.AddThemeConstantOverride("v_separation", 6);
        page.AddChild(enemyGrid);
        foreach (var opt in EnemySandboxRules.Enemies)
        {
            var captured = opt;
            enemyGrid.AddChild(MakeEntityButton(captured.Label, EnemyIcon(captured.Kind), () => SpawnEnemy(captured), UiTone.Slate, 28));
        }

        enemyGrid.AddChild(MakeEntityButton("Coraçãozinho", LoadFirstFrame("res://assets/sprites/spritesheet_coracao_pequeno_frente.png", 32, 32), SpawnHeart, UiTone.Slate, 28));

        page.AddChild(MakeSectionHeader("BOSSES (OFICIAIS)"));
        foreach (var bossOpt in EnemySandboxRules.Bosses)
        {
            var captured = bossOpt;
            page.AddChild(MakeEntityButton($"Invocar {captured.Label}", BossIcon(captured.Boss), () => SpawnBoss(captured), UiTone.Purple, 32));
        }

        page.AddChild(MakeSectionHeader("TRANSIÇÕES DO BOSS"));
        bossInfoLabel = MakeLabel("Nenhum boss ativo", 13, CasinoUiTheme.TextSecondary);
        page.AddChild(bossInfoLabel);

        var bossCtrlRow = new HBoxContainer();
        bossCtrlRow.AddThemeConstantOverride("separation", 6);
        page.AddChild(bossCtrlRow);
        forceLockButton = MakeButton("TRAVA [F6]", ForceBossLock, UiTone.Gold, 13);
        forceFuryButton = MakeButton("FÚRIA [F7]", ForceBossFury, UiTone.Crimson, 13);
        bossCtrlRow.AddChild(forceLockButton);
        bossCtrlRow.AddChild(forceFuryButton);

        finishStageButton = MakeButton("ENCERRAR FASE AGORA", FinishStageNow, UiTone.Gold, 13);
        finishStageButton.Visible = HordeDirector.Instance?.IsSandboxStageRunning == true;
        page.AddChild(finishStageButton);
        page.AddChild(MakeButton("LIMPAR ARENA [F8 / Backspace]", ClearArena, UiTone.Crimson, 13));
    }

    public override void Tick() => RefreshBossInfo();

    public override bool HandleKey(Key key)
    {
        switch (key)
        {
            case Key.F6: ForceBossLock(); return true;
            case Key.F7: ForceBossFury(); return true;
            case Key.F8:
            case Key.Backspace: ClearArena(); return true;
            default: return false;
        }
    }

    void SetSpawnMultiplier(int mult)
    {
        spawnMultiplier = mult;
        for (int i = 0; i < SpawnMultipliers.Length; i++)
            if (spawnMultButtons[i] != null)
                CasinoUiTheme.StyleButton(spawnMultButtons[i], SpawnMultipliers[i] == mult ? UiTone.Gold : UiTone.Slate, fontSize: 13, minHeight: 34f, padH: 8, padV: 5);
        SetStatus($"Multiplicador de spawn: {mult}×");
    }

    void SpawnEnemy(EnemySandboxRules.EnemyOption opt) =>
        SpawnMany(EnemySandboxRules.BuildEnemyData(opt.Kind, Ui.GoldenMode));

    void SpawnHeart() => SpawnMany(EnemySandboxRules.BuildHeartData());

    void SpawnMany(EnemyData data)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || data == null)
        {
            SetStatus("Esta sala não aceita inimigos");
            return;
        }
        var (hpScale, dmgScale) = EnemySandboxRules.StageScaling(Ui.StageScale);
        int spawned = 0;
        while (spawned < spawnMultiplier && spawner.Active.Count < spawner.MaxAlive)
        {
            spawner.Spawn(data, SandboxSpawnPoints.NearPlayer(), hpScale, isExtra: false, damageMultiplier: dmgScale);
            spawned++;
        }
        SetStatus($"Invocado: {spawned}× {data.EnemyName} (F{Ui.StageScale})");
    }

    void SpawnBoss(EnemySandboxRules.BossOption opt)
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        var existingBoss = FindActiveBoss();
        if (existingBoss != null) existingBoss.Kill();

        var data = EnemySandboxRules.BuildBossData(opt.Boss, out StageSpec stageSpec);
        if (data == null) return;

        Arena.Instance?.ApplyActTheme(stageSpec.Act);
        HordeDirector.Instance?.SetSandboxStageScale(stageSpec.Stage);

        Vector2 pos = FindBossSpawnPosition();
        spawner.Spawn(data, pos, 1f, isExtra: false, damageMultiplier: stageSpec.DamageScale);
        AchievementEngine.OnBossSpawned(opt.Boss);
        spawner.AnnounceBoss(opt.Boss);
        RefreshBossInfo();
        SetStatus($"Boss: {data.EnemyName} ({data.MaxHp:0} HP | cap {data.BossDpsCap:0})");
    }

    void ForceBossLock()
    {
        var boss = FindActiveBoss();
        if (boss?.Brain is not BossBrain brain)
        {
            SetStatus("Nenhum boss ativo para travar");
            return;
        }
        bool ok = brain.DebugForceNextLock();
        RefreshBossInfo();
        SetStatus(ok ? $"Trava de Fase disparada em {boss.Data.EnemyName}!" : "Boss já em trava ou sem travas restantes");
    }

    void ForceBossFury()
    {
        var boss = FindActiveBoss();
        if (boss?.Brain is not BossBrain brain)
        {
            SetStatus("Nenhum boss ativo para Fúria");
            return;
        }
        brain.DebugForceFury();
        RefreshBossInfo();
        SetStatus($"Fúria ativada em {boss.Data.EnemyName} (<40% HP)!");
    }

    public void ClearArena()
    {
        GameManager.Instance?.AbortBossFreeze();
        HordeDirector.Instance?.ClearPendingDoors();
        int removed = 0;
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            int guard = 0;
            while (spawner.Active.Count > 0 && guard++ < 16)
            {
                var copy = new List<Enemy>(spawner.Active);
                for (int i = 0; i < copy.Count; i++)
                {
                    if (!GodotObject.IsInstanceValid(copy[i]) || copy[i].IsDead) continue;
                    copy[i].Kill();
                    removed++;
                }
            }
        }

        var root = Ui.GetTree()?.CurrentScene;
        if (root != null)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is EnemyProjectile || child is ChampagnePuddle || child is Telegraph)
                    child.QueueFree();
            }
        }

        AudioManager.Instance?.StopCombatLoops();
        AudioManager.Instance?.PlayMainMusic();
        AchievementEngine.ResetBossFightTracking();
        RefreshBossInfo();
        SetStatus($"Arena limpa ({removed} inimigo(s) removidos)");
    }

    Enemy FindActiveBoss()
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null) return null;
        foreach (var e in spawner.Active)
            if (GodotObject.IsInstanceValid(e) && !e.IsDead && e.Data != null && e.Data.IsBoss) return e;
        return null;
    }

    Vector2 FindBossSpawnPosition()
    {
        var root = Ui.GetTree()?.CurrentScene;
        var marker = root?.GetNodeOrNull<Node2D>("BossSpawn");
        if (marker != null) return marker.GlobalPosition;
        if (Arena.Instance != null)
            return new Vector2(Arena.Instance.Bounds.GetCenter().X, Arena.Instance.Bounds.Position.Y + 3.2f * Units.Px);
        return (PlayerController.Instance?.GlobalPosition ?? Vector2.Zero) + new Vector2(0f, -5f * Units.Px);
    }

    void RefreshBossInfo()
    {
        if (finishStageButton != null)
            finishStageButton.Visible = HordeDirector.Instance?.IsSandboxStageRunning == true;

        var boss = FindActiveBoss();
        if (boss == null)
        {
            bossInfoLabel.Text = "Nenhum boss ativo";
            bossInfoLabel.AddThemeColorOverride("font_color", new Color(0.68f, 0.68f, 0.76f));
            forceLockButton.Disabled = true;
            forceFuryButton.Disabled = true;
            return;
        }

        var brain = boss.Brain as BossBrain;
        float pct = boss.MaxHp > 0f ? boss.Hp / boss.MaxHp * 100f : 0f;
        string tags = "";
        if (brain != null && brain.Invulnerable) tags += " [TRAVA]";
        if (brain != null && brain.Fury) tags += " [FÚRIA]";
        if (brain != null && brain.HasPendingLock) tags += $" (próx: {brain.NextLockFraction * 100f:0}%)";

        bossInfoLabel.Text = $"{boss.Data.EnemyName}: {boss.Hp:0}/{boss.MaxHp:0} ({pct:0}%){tags}";
        bossInfoLabel.AddThemeColorOverride("font_color", brain != null && brain.Invulnerable ? GameFeel.Gold : new Color(1f, 0.55f, 0.45f));
        forceLockButton.Disabled = brain == null || !brain.HasPendingLock || brain.Invulnerable;
        forceFuryButton.Disabled = brain == null || brain.Fury;
    }

    public void FinishStageNow()
    {
        if (HordeDirector.Instance != null)
        {
            HordeDirector.Instance.DebugFinishStageNow();
            SetStatus("Fase encerrada imediatamente!");
        }
        else
        {
            ClearArena();
        }
    }
}
