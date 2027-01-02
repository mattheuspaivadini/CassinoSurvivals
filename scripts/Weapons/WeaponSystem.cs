using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Armas do jogador (PDF, seção 4: até 2 slots simultâneos em run normal). Dois modos de mira
/// (AimSettings, alterna com T): automático ou manual. Teclas 1-2 e scroll alternam os slots.
/// </summary>
public partial class WeaponSystem : Node
{
    /// <summary>PDF, seção 4: o jogador carrega até 2 armas simultaneamente.</summary>
    public const int MaxSlots = 2;

    public static readonly string[] OfficialWeaponPaths =
    {
        "res://resources/weapons/PistolaNeon.tres",
        "res://resources/weapons/RevolverHighRoller.tres",
        "res://resources/weapons/EscopetaRoyalFlush.tres",
        "res://resources/weapons/M4Tatica.tres",
        "res://resources/weapons/AK47Cassino.tres",
        "res://resources/weapons/SMGViceCity.tres",
        "res://resources/weapons/LancaDados.tres",
        "res://resources/weapons/SniperVip.tres",
        "res://resources/weapons/BombaDePavio.tres",
        "res://resources/weapons/FichaMina.tres",
        "res://resources/weapons/CoquetelMolotov.tres",
        "res://resources/weapons/Boomerang.tres",
        "res://resources/weapons/MeleeArc.tres",
    };

    const string ProjectileSheetPath = "res://assets/GunsAssetPack/Gun_Sprite_Sheet/gun_sprite_sheet.png";
    // Únicos recortes de bala usados (alpha > 0), em coordenadas de textura.
    // Sprites ampliados: bala comum 9x5 em (0,14) e dourada 9x5 em (30,14).
    static readonly Rect2 BulletRect = new Rect2(0f, 14f, 9f, 5f);
    static readonly Rect2 GoldBulletRect = new Rect2(30f, 14f, 9f, 5f);

    const string LightShotPath = "res://assets/GunsAssetPack/sounds/tiro_metralhadora.wav";
    const string HeavyShotPath = "res://assets/GunsAssetPack/sounds/tiro_pistola.wav";
    const int FirePlayerCount = 4;
    const float ReloadSoundInterval = 2f;

    readonly Dictionary<WeaponData, AtlasTexture> projectileTextures = new Dictionary<WeaponData, AtlasTexture>();
    readonly List<AudioStreamPlayer> firePlayers = new List<AudioStreamPlayer>(FirePlayerCount);
    int nextFirePlayer;

    [Export] public Godot.Collections.Array<WeaponData> StartingWeapons { get; set; }
    [Export] public PackedScene ProjectileScene { get; set; }

    public readonly List<WeaponInstance> Weapons = new List<WeaponInstance>(8);

    [Signal] public delegate void WeaponsChangedEventHandler();
    /// <summary>Emitido somente após um disparo validado (munição consumida e projéteis criados).</summary>
    [Signal] public delegate void WeaponFiredEventHandler();
    /// <summary>Emitido quando uma arma evolui (fromSandbox=true impede gravação em Almanaque/Conquistas reais).</summary>
    public event Action<WeaponInstance, WeaponEvolutionId, bool> WeaponEvolved;

    public int Selected { get; private set; }

    bool sandboxMode;
    float quickDrawCooldown;
    OrbitingWeapon orbitingWeapon;

    /// <summary>Arma orbitante: única fonte de mira e ponto de saída do tiro.</summary>
    OrbitingWeapon GetOrbitingWeapon()
    {
        if (orbitingWeapon == null)
            orbitingWeapon = GetParent()?.GetNodeOrNull<OrbitingWeapon>("OrbitingWeapon");
        return orbitingWeapon;
    }

    /// <summary>Modo de teste: inventário completo, teclas 1-5/Q/E e tiro sem inimigo.</summary>
    public bool SandboxMode
    {
        get => sandboxMode;
        set
        {
            if (sandboxMode == value) return;
            sandboxMode = value;
            if (!sandboxMode) return;

            foreach (string path in OfficialWeaponPaths)
            {
                WeaponData data = GD.Load<WeaponData>(path);
                if (data != null && Find(data) == null) AddOrUpgrade(data, 1);
            }
        }
    }

    public override void _Ready()
    {
        // Pool fixo: tiros rápidos não cortam o som anterior e nenhum nó é vazado.
        for (int i = 0; i < FirePlayerCount; i++)
        {
            var player = new AudioStreamPlayer { Bus = AudioManager.SfxBus, VolumeDb = -6f };
            AddChild(player);
            firePlayers.Add(player);
        }

        RunState.Changed += OnRunStateChanged;

        if (RunState.SavedWeapons.Count > 0)
        {
            for (int i = 0; i < RunState.SavedWeapons.Count; i++)
            {
                var (path, level) = RunState.SavedWeapons[i];
                var savedEvolution = RunState.SavedWeaponEvolutionAt(i);
                var data = GD.Load<WeaponData>(path);
                if (data != null) AddOrUpgrade(data, level, savedEvolution, notifyEvolutionFeedback: false);
            }
            if (Weapons.Count > 0)
            {
                Selected = Mathf.Clamp(RunState.SavedSelectedWeapon, 0, Weapons.Count - 1);
                CheckAutoEvolutions(notifyFeedback: false);
                EmitSignal(SignalName.WeaponsChanged);
                return;
            }
        }

        if (StartingWeapons == null) return;
        foreach (var w in StartingWeapons) AddOrUpgrade(w, 1, notifyEvolutionFeedback: false);
    }

    public override void _ExitTree()
    {
        RunState.Changed -= OnRunStateChanged;
    }

    void OnRunStateChanged()
    {
        if (!IsInstanceValid(this)) return;
        CheckAutoEvolutions(notifyFeedback: true);
    }

    static bool IsIsolatedSandboxOrTutorial() =>
        GameManager.Instance != null && (GameManager.Instance.EnemySandboxActive || GameManager.Instance.TutorialActive);

    /// <summary>
    /// Verifica todas as armas equipadas e ativa automaticamente a evolução quando Nv 5+ e passiva
    /// correspondente estiverem ativos. Remover passivas posteriormente nunca desfaz evoluções já obtidas.
    /// </summary>
    public int CheckAutoEvolutions(bool notifyFeedback = true)
    {
        int evolvedCount = 0;
        bool isolated = IsIsolatedSandboxOrTutorial();
        for (int i = 0; i < Weapons.Count; i++)
        {
            var w = Weapons[i];
            if (!w.TryAutoEvolve(RunState.Has)) continue;
            evolvedCount++;
            if (!isolated)
            {
                CodexProgress.RecordEvolution(w.Evolution);
                AchievementEngine.OnWeaponEvolved(w.Evolution);
            }
            WeaponEvolved?.Invoke(w, w.Evolution, isolated);
            if (notifyFeedback) ShowEvolutionFeedback(w);
        }
        if (evolvedCount > 0) EmitSignal(SignalName.WeaponsChanged);
        return evolvedCount;
    }

    void ShowEvolutionFeedback(WeaponInstance w)
    {
        if (!IsInsideTree() || w == null || !w.IsEvolved) return;
        Color accent = w.IsGolden ? WeaponEvolutionCatalog.DiamondGoldColor : WeaponEvolutionCatalog.DiamondBright;
        var prestige = w.IsGolden ? WeaponPrestigeTier.DiamondGold : WeaponPrestigeTier.Diamond;
        AudioManager.Instance?.PlayEvolutionJingle();
        string prefix = w.IsGolden ? "★◆ EVOLUÇÃO!" : "◆ EVOLUÇÃO!";
        HUD.Instance?.ShowBanner($"{prefix} {w.Data.WeaponName} → {w.DisplayName}!", accent, 3.2f, prestige);
        if (GetParent() is Node2D owner && IsInstanceValid(owner))
        {
            GameFeel.PulseRing(this, owner.GlobalPosition, 1.8f * Units.Px, WeaponEvolutionCatalog.DiamondColor, 0.30f);
            GameFeel.WorldBurst(this, owner.GlobalPosition, WeaponEvolutionCatalog.DiamondColor, 24, 300f);
            if (w.IsGolden)
                GameFeel.WorldBurst(this, owner.GlobalPosition, WeaponEvolutionCatalog.DiamondGoldColor, 18, 280f);
        }
    }

    /// <summary>
    /// Modo Sandbox: ajusta o nível de qualquer arma equipada (incluindo diminuir em -1).
    /// Se cair abaixo de Nv 5, remove a evolução para permitir testar novamente a transição Nv 4 → Nv 5.
    /// </summary>
    public bool SandboxAdjustWeaponLevel(WeaponData data, int delta, out int newLevel)
    {
        newLevel = 0;
        if (data == null || delta == 0) return false;
        int idx = -1;
        for (int i = 0; i < Weapons.Count; i++)
            if (Weapons[i].Data == data) { idx = i; break; }
        if (idx < 0) return false;

        var current = Weapons[idx];
        int target = Mathf.Clamp(current.Level + delta, 1, WeaponInstance.MaxLevel);
        newLevel = target;
        if (target == current.Level) return false;

        if (delta > 0)
        {
            current.AddLevels(target - current.Level);
            CheckAutoEvolutions(notifyFeedback: true);
        }
        else
        {
            var keepEvo = target >= WeaponEvolutionCatalog.MinEvolutionLevel ? current.Evolution : WeaponEvolutionId.None;
            Weapons[idx] = new WeaponInstance(current.Data, target, current.SlotIndex, keepEvo);
        }
        EmitSignal(SignalName.WeaponsChanged);
        return true;
    }

    /// <summary>
    /// Modo Sandbox: evolui em 1 clique a arma atualmente na mão (garantindo Nv 5+) sem gravar em saves reais.
    /// </summary>
    public bool SandboxEvolveSelected(out WeaponEvolutionSpec spec)
    {
        spec = default;
        if (Weapons.Count == 0) return false;
        int idx = Mathf.Clamp(Selected, 0, Weapons.Count - 1);
        return SandboxEvolveWeapon(Weapons[idx].Data, out spec);
    }

    /// <summary>
    /// Modo Sandbox: evolui em 1 clique qualquer arma do catálogo (mesmo fora da mão/outro slot/não equipada),
    /// garantindo Nv 5+ e sem gravar em CodexProgress, MetaProgress ou RunCheckpoint.
    /// </summary>
    public bool SandboxEvolveWeapon(WeaponData data, out WeaponEvolutionSpec spec)
    {
        spec = default;
        if (data == null || !WeaponEvolutionCatalog.TryGetRecipe(data, out spec)) return false;

        var owned = Find(data);
        if (owned != null)
        {
            if (owned.Level < WeaponEvolutionCatalog.MinEvolutionLevel)
                owned.AddLevels(WeaponEvolutionCatalog.MinEvolutionLevel - owned.Level);
            bool newlyEvolved = owned.ForceEvolve(spec.Id);
            if (newlyEvolved)
            {
                WeaponEvolved?.Invoke(owned, spec.Id, true);
                ShowEvolutionFeedback(owned);
            }
            EmitSignal(SignalName.WeaponsChanged);
            return true;
        }

        WeaponInstance created;
        if (!sandboxMode && Weapons.Count >= MaxSlots)
        {
            int idx = Mathf.Clamp(Selected, 0, Weapons.Count - 1);
            created = new WeaponInstance(data, WeaponEvolutionCatalog.MinEvolutionLevel, idx, spec.Id);
            Weapons[idx] = created;
            Selected = idx;
        }
        else
        {
            created = new WeaponInstance(data, WeaponEvolutionCatalog.MinEvolutionLevel, Weapons.Count, spec.Id);
            Weapons.Add(created);
        }

        WeaponEvolved?.Invoke(created, spec.Id, true);
        ShowEvolutionFeedback(created);
        EmitSignal(SignalName.WeaponsChanged);
        return true;
    }

    /// <summary>Sandbox: descarta as armas atuais e volta às iniciais no Nv 1.</summary>
    public void SandboxResetWeapons()
    {
        if (StartingWeapons == null || StartingWeapons.Count == 0) return;
        Weapons.Clear();
        Selected = 0;
        foreach (var w in StartingWeapons) AddOrUpgrade(w, 1, notifyEvolutionFeedback: false);
    }

    public WeaponInstance Find(WeaponData data)
    {
        for (int i = 0; i < Weapons.Count; i++)
            if (Weapons[i].Data == data) return Weapons[i];
        return null;
    }

    /// <summary>True quando os 2 slots estão ocupados por outras armas e exige confirmação de substituição.</summary>
    public bool NeedsSlotReplacement(WeaponData data) =>
        !sandboxMode && data != null && Find(data) == null && Weapons.Count >= MaxSlots;

    /// <summary>
    /// Se já tem a arma: +levels (até Nv 10). Se há slot livre (ou sandbox): adiciona no próximo slot.
    /// Se os 2 slots estão cheios com outra arma: retorna false para a UI abrir substituição.
    /// </summary>
    public bool AddOrUpgrade(WeaponData data, int levels, WeaponEvolutionId restoredEvolution = WeaponEvolutionId.None, bool notifyEvolutionFeedback = true)
    {
        if (data == null) return false;
        var w = Find(data);
        if (w != null)
        {
            w.AddLevels(levels);
            if (restoredEvolution != WeaponEvolutionId.None) w.ForceEvolve(restoredEvolution);
            CodexProgress.RecordWeapon(data);
            CheckAutoEvolutions(notifyEvolutionFeedback);
            EmitSignal(SignalName.WeaponsChanged);
            return true;
        }

        if (!sandboxMode && Weapons.Count >= MaxSlots) return false;

        Weapons.Add(new WeaponInstance(data, levels, Weapons.Count, restoredEvolution));
        CodexProgress.RecordWeapon(data);
        CheckAutoEvolutions(notifyEvolutionFeedback);
        EmitSignal(SignalName.WeaponsChanged);
        return true;
    }

    /// <summary>Piso mínimo de nível de arma nova por Ato: Ato 1 (F1–5) = 1, Ato 2 (F6–10) = 2, Ato 3 (F11–15) = 3.</summary>
    public static int ActFloorForStage(int stage) => stage <= 5 ? 1 : stage <= 10 ? 2 : 3;

    /// <summary>Nível inicial de arma nova (slot livre): PisoDoAto + (tier - 1), limitado a Nv 10.</summary>
    public static int NewWeaponLevel(int rolledTier, int stage = 1) =>
        Mathf.Clamp(ActFloorForStage(stage) + Mathf.Max(0, rolledTier - 1), 1, WeaponInstance.MaxLevel);

    /// <summary>
    /// Nível resultante ao substituir uma arma de <paramref name="oldLevel"/> por outra sorteada com <paramref name="rolledTier"/> (1x/2x/3x):
    /// calcula max(PisoDoAto + (tier - 1), ceil(oldLevel * 0,70) + (tier - 1)), limitado a Nv 10.
    /// </summary>
    public static int InheritedSwapLevel(int oldLevel, int rolledTier, int stage = 1)
    {
        int bonus = Mathf.Max(0, rolledTier - 1);
        int floorOption = ActFloorForStage(stage) + bonus;
        int inheritOption = Mathf.CeilToInt(Mathf.Max(0, oldLevel) * 0.70f) + bonus;
        return Mathf.Clamp(Mathf.Max(floorOption, inheritOption), 1, WeaponInstance.MaxLevel);
    }

    /// <summary>Substitui o slot escolhido (0 ou 1) pela nova arma, aplicando herança de 70% ou piso do Ato (o maior).</summary>
    public bool ReplaceSlot(int slotIndex, WeaponData data, int rolledLevels, bool inheritLevel = true, int stage = 1, WeaponEvolutionId preserveEvolution = WeaponEvolutionId.None)
    {
        if (data == null || slotIndex < 0 || slotIndex >= Weapons.Count) return false;
        int finalLevel = inheritLevel
            ? InheritedSwapLevel(Weapons[slotIndex].Level, rolledLevels, stage)
            : Mathf.Clamp(rolledLevels, 1, WeaponInstance.MaxLevel);
        Weapons[slotIndex] = new WeaponInstance(data, finalLevel, slotIndex, preserveEvolution);
        Selected = slotIndex;
        CodexProgress.RecordWeapon(data);
        CheckAutoEvolutions(notifyFeedback: true);
        EmitSignal(SignalName.WeaponsChanged);
        return true;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
        if (Weapons.Count == 0) return;

        if (e.IsActionPressed("toggle_aim"))
        {
            AimSettings.Auto = !AimSettings.Auto;
            EmitSignal(SignalName.WeaponsChanged);
            return;
        }

        if (e.IsActionPressed("reload"))
        {
            if (GameManager.Instance.IsSandboxWeaponsPaused) return;
            var current = Weapons[Mathf.Clamp(Selected, 0, Weapons.Count - 1)];
            if (current.TryManualReload())
            {
                AudioManager.Instance?.PlayWeaponReload();
                EmitSignal(SignalName.WeaponsChanged);
            }
            return;
        }

        if (e is InputEventKey key && key.Pressed && !key.Echo)
        {
            int index = key.Keycode >= Key.Key1 && key.Keycode <= Key.Key9 ? (int)(key.Keycode - Key.Key1) : -1;
            if (index >= 0)
            {
                if (index < Weapons.Count) Select(index);
                return;
            }
            if (sandboxMode && (key.Keycode == Key.Q || key.Keycode == Key.E))
            {
                Cycle(key.Keycode == Key.E ? 1 : -1);
                return;
            }
        }

        // Scroll para cima = arma anterior, para baixo = próxima (bloqueado quando o cursor está sobre painéis roláveis do HUD).
        if (Weapons.Count <= 1) return;
        int step = e.IsActionPressed("weapon_next") ? 1 : e.IsActionPressed("weapon_prev") ? -1 : 0;
        if (step != 0)
        {
            if (HUD.Instance != null && HUD.Instance.IsPointerOverScrollUi()) return;
            Cycle(step);
        }
    }

    void Select(int index)
    {
        int next = Mathf.Clamp(index, 0, Weapons.Count - 1);
        bool switched = next != Selected;
        Selected = next;
        Weapons[Selected].ResetHolsterTimer();
        if (switched && RunState.Has(Passive.SaqueRapido) && quickDrawCooldown <= 0f && !Weapons[Selected].HasQuickDrawBuff)
        {
            Weapons[Selected].ActivateQuickDrawBuff();
            quickDrawCooldown = PassiveRules.QuickDrawBuffDuration + PassiveRules.QuickDrawBuffCooldown;
        }
        EmitSignal(SignalName.WeaponsChanged);
    }

    void Cycle(int step) => Select((Selected + step + Weapons.Count) % Weapons.Count);

    /// <summary>Recorte padrão por nome de arma quando o .tres não trouxe uma região válida.</summary>
    static Rect2 ResolveProjectileRegion(WeaponData d)
    {
        string name = d?.WeaponName ?? string.Empty;
        if (name.Contains("rev", System.StringComparison.OrdinalIgnoreCase)) return GoldBulletRect;
        // Escopeta usa a bala do Rifle (recorte 30,14,9,5) em leque.
        if (name.Contains("escopeta", System.StringComparison.OrdinalIgnoreCase)) return GoldBulletRect;
        if (name.Contains("ak", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("sniper", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("rifle", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("dados", System.StringComparison.OrdinalIgnoreCase)) return GoldBulletRect;
        return BulletRect; // Pistola, M4 e Machine Gun
    }

    /// <summary>Atlas da bala, cacheado por arma (os projéteis compartilham o mesmo resource).</summary>
    AtlasTexture GetProjectileTexture(WeaponData d)
    {
        if (projectileTextures.TryGetValue(d, out AtlasTexture cached)) return cached;

        Texture2D sheet = d.ProjectileSheet ?? GD.Load<Texture2D>(ProjectileSheetPath);
        Rect2 region = d.ProjectileRegion;
        if (sheet == null || region.Size.X <= 0f || region.Size.Y <= 0f ||
            region.Position.X < 0f || region.Position.Y < 0f ||
            region.Position.X + region.Size.X > sheet.GetWidth() ||
            region.Position.Y + region.Size.Y > sheet.GetHeight())
            region = ResolveProjectileRegion(d);

        var atlas = new AtlasTexture { Atlas = sheet, Region = region };
        projectileTextures[d] = atlas;
        return atlas;
    }

    /// <summary>Som padrão por nome de arma se o .tres vier sem FireSound.</summary>
    static AudioStream ResolveFireSound(WeaponData d)
    {
        string name = d?.WeaponName ?? string.Empty;
        // O clipe de metralhadora é curto/nitido (armas leves/automáticas); o de pistola tem cauda
        // mais longa e serve para as armas encorpadas com pitch mais grave.
        if (name.Contains("metralhadora", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("machine", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("smg", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("vice", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("m4", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("ak", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("pistola", System.StringComparison.OrdinalIgnoreCase))
            return GD.Load<AudioStream>(LightShotPath);
        return GD.Load<AudioStream>(HeavyShotPath);
    }

    /// <summary>Pitch padrão por nome de arma se o .tres vier sem FirePitchScale.</summary>
    static float ResolveFirePitch(WeaponData d)
    {
        string name = d?.WeaponName ?? string.Empty;
        if (name.Contains("sniper", System.StringComparison.OrdinalIgnoreCase)) return 0.72f;
        if (name.Contains("escopeta", System.StringComparison.OrdinalIgnoreCase)) return 0.82f;
        if (name.Contains("ak", System.StringComparison.OrdinalIgnoreCase)) return 0.86f;
        if (name.Contains("rifle", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("dados", System.StringComparison.OrdinalIgnoreCase)) return 0.88f;
        if (name.Contains("rev", System.StringComparison.OrdinalIgnoreCase)) return 0.92f;
        if (name.Contains("m4", System.StringComparison.OrdinalIgnoreCase)) return 1.12f;
        if (name.Contains("metralhadora", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("machine", System.StringComparison.OrdinalIgnoreCase) ||
            name.Contains("smg", System.StringComparison.OrdinalIgnoreCase)) return 1.06f;
        return 1.0f;
    }

    /// <summary>Próximo player livre do pool, com leve variação de pitch.</summary>
    void PlayFireSound(WeaponData d)
    {
        if (firePlayers.Count == 0) return;
        AudioStream stream = d.FireSound ?? ResolveFireSound(d);
        if (stream == null) return;

        AudioStreamPlayer player = null;
        for (int i = 0; i < firePlayers.Count; i++)
        {
            var candidate = firePlayers[(nextFirePlayer + i) % firePlayers.Count];
            if (candidate.Playing) continue;
            player = candidate;
            nextFirePlayer = (nextFirePlayer + i + 1) % firePlayers.Count;
            break;
        }
        if (player == null)
        {
            player = firePlayers[nextFirePlayer];
            nextFirePlayer = (nextFirePlayer + 1) % firePlayers.Count;
        }

        float pitch = d.FirePitchScale > 0f ? d.FirePitchScale : ResolveFirePitch(d);
        player.Stream = stream;
        player.PitchScale = Mathf.Clamp(pitch + (float)GD.RandRange(-0.04, 0.04), 0.05f, 4f);
        player.Play();
    }

    public override void _Process(double delta)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxWeaponsPaused) return;
        if (Weapons.Count == 0) return;

        float dt = (float)delta;
        if (quickDrawCooldown > 0f) quickDrawCooldown = Mathf.Max(0f, quickDrawCooldown - dt);
        int selectedIdx = Mathf.Clamp(Selected, 0, Weapons.Count - 1);

        // Saque Rápido (passiva #6): recarrega automaticamente a arma guardada após 2s fora da mão.
        bool quickDraw = RunState.Has(Passive.SaqueRapido);
        bool quickReloaded = false;
        for (int i = 0; i < Weapons.Count; i++)
        {
            if (i == selectedIdx) continue;
            if (Weapons[i].TickInactive(dt, quickDraw)) quickReloaded = true;
        }
        if (quickReloaded)
        {
            AudioManager.Instance?.PlayWeaponReload();
            EmitSignal(SignalName.WeaponsChanged);
        }

        // Bolsa VIP: acompanha retorno da bolsa e aplica atraso pós-retorno de 0,35s (spec Seção 4).
        if (boomerangReturnDelay > 0f) boomerangReturnDelay = Mathf.Max(0f, boomerangReturnDelay - dt);
        bool boomerangInFlight = activeBoomerang != null && IsInstanceValid(activeBoomerang);
        if (boomerangWasInFlight && !boomerangInFlight)
        {
            activeBoomerang = null;
            boomerangReturnDelay = BoomerangPostReturnDelay;
            EmitSignal(SignalName.WeaponsChanged);
        }
        boomerangWasInFlight = boomerangInFlight;

        // Tick continua avançando o cooldown/recarga mesmo sem gatilho.
        var w = Weapons[selectedIdx];
        bool trigger = AimSettings.Auto
            ? TryGetAutoAim(out _)
            : Input.IsMouseButtonPressed(MouseButton.Left) && !IsPointerOverUi();
        if (w.Data.Behavior == WeaponData.WeaponBehavior.Boomerang && (boomerangInFlight || boomerangReturnDelay > 0f))
            trigger = false;
        float reloadBefore = ReloadElapsed(w);
        bool fired = w.Tick(dt, trigger);
        // Recarga longa: o som repete a cada intervalo completado enquanto ela durar.
        if (w.IsReloading && Mathf.FloorToInt(ReloadElapsed(w) / ReloadSoundInterval) > Mathf.FloorToInt(reloadBefore / ReloadSoundInterval))
            AudioManager.Instance?.PlayWeaponReload();
        if (!fired) return;

        // Disparo confirmado: munição consumida e projéteis instanciados.
        Fire(w);
        if (w.IsReloading) AudioManager.Instance?.PlayWeaponReload(); // o último tiro do pente inicia a recarga
        EmitSignal(SignalName.WeaponFired);
    }

    bool IsPointerOverUi()
    {
        if (HUD.Instance != null && IsInstanceValid(HUD.Instance))
            return HUD.Instance.IsPointerOverInteractiveUi();
        if (EnemySandboxUI.IsPointerOverUi()) return true;
        var hovered = GetViewport()?.GuiGetHoveredControl();
        return hovered != null && hovered.Visible && hovered.MouseFilter != Control.MouseFilterEnum.Ignore;
    }

    static float ReloadElapsed(WeaponInstance w) =>
        w.IsReloading ? w.ReloadProgress * w.ReloadDuration : 0f;

    /// <summary>
    /// Alvo da mira automática: inimigo mais próximo dentro do alcance da arma selecionada e sem
    /// obstáculo no caminho do tiro. Calculado uma vez por frame (arma e disparo consultam).
    /// </summary>
    public bool TryGetAutoAim(out Vector2 target)
    {
        ulong frame = Engine.GetProcessFrames();
        if (frame != autoTargetFrame || (autoTarget != null && (!IsInstanceValid(autoTarget) || autoTarget.IsDead)))
        {
            autoTargetFrame = frame;
            autoTarget = FindAutoTarget();
        }
        bool valid = autoTarget != null && IsInstanceValid(autoTarget) && !autoTarget.IsDead;
        target = valid ? autoTarget.GlobalPosition : Vector2.Zero;
        return valid;
    }

    Enemy FindAutoTarget()
    {
        var spawner = EnemySpawner.Instance;
        if (spawner == null || Weapons.Count == 0) return null;
        var w = Weapons[Mathf.Clamp(Selected, 0, Weapons.Count - 1)];
        var d = w.Data;
        float range = ComputeAutoAimRangePx(w);
        Vector2 from = ((Node2D)GetParent()).GlobalPosition;
        var arena = Arena.Instance;

        Enemy best = null;
        float bestSq = range * range;
        foreach (var e in spawner.Active)
        {
            if (e == null || !IsInstanceValid(e) || e.IsDead) continue;
            float sq = (e.GlobalPosition - from).LengthSquared();
            if (sq >= bestSq) continue;
            if (arena != null && !arena.ShotClear(from, e.GlobalPosition)) continue;
            // #110: Mine não mira inimigo com mina próxima (1.2u).
            if (d.Behavior == WeaponData.WeaponBehavior.Mine && Mine.HasMineNear(e.GlobalPosition, 1.2f * Units.Px))
                continue;
            bestSq = sq;
            best = e;
        }
        return best;
    }

    /// <summary>Alcance efetivo de mira automática por comportamento/evolução (cobre MeleeArc 3,1u–3,82u, Bastão de Choque 4,5u, Boomerang, Lob e Mine).</summary>
    public static float ComputeAutoAimRangePx(WeaponInstance w)
    {
        if (w?.Data == null) return 0f;
        var d = w.Data;
        if (d.Behavior == WeaponData.WeaponBehavior.MeleeArc)
        {
            float meleeUnits = d.MeleeRangeAt(w.Level);
            if (w.Evolution == WeaponEvolutionId.BastaoDeChoque)
                meleeUnits = Mathf.Max(meleeUnits, WeaponEvolutionCatalog.ShockBatonWaveRangeUnits);
            return meleeUnits * Units.Px;
        }
        if (d.Behavior == WeaponData.WeaponBehavior.Boomerang)
            return d.Range * Units.Px * w.BoomerangSpeedRangeMultiplier();
        if (d.Behavior == WeaponData.WeaponBehavior.ExplosiveLob ||
            d.Behavior == WeaponData.WeaponBehavior.HazardLob ||
            d.Behavior == WeaponData.WeaponBehavior.Mine ||
            w.Evolution == WeaponEvolutionId.MiraLaser)
            return d.Range * Units.Px;
        float projSpan = d.ProjectileSpeed * d.ProjectileLifetime;
        return projSpan > 0f ? Mathf.Min(d.Range * Units.Px, projSpan) : d.Range * Units.Px;
    }

    void Fire(WeaponInstance w)
    {
        var d = w.Data;

        // #110: comportamentos não-balísticos (ExplosiveLob, Mine, HazardLob)
        if (d.Behavior == WeaponData.WeaponBehavior.ExplosiveLob || d.Behavior == WeaponData.WeaponBehavior.HazardLob)
        {
            FireLob(w, leavePuddle: d.Behavior == WeaponData.WeaponBehavior.HazardLob);
            return;
        }
        if (d.Behavior == WeaponData.WeaponBehavior.Mine)
        {
            FireMine(w);
            return;
        }

        // #111: armas não-balísticas (Boomerang, MeleeArc)
        if (d.Behavior == WeaponData.WeaponBehavior.Boomerang)
        {
            FireBoomerang(w);
            return;
        }
        if (d.Behavior == WeaponData.WeaponBehavior.MeleeArc)
        {
            FireMeleeArc(w);
            return;
        }

        if (ProjectileScene == null) return;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        // Posição e direção vêm exclusivamente da arma orbitante (já atualizadas no frame atual).
        bool muzzleBlocked = false;
        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out muzzleBlocked) : player.GlobalPosition;
        if (!muzzleBlocked && Arena.Instance != null && Projectile.TrySweepSolid(Arena.Instance, player.GlobalPosition, muzzle, out Vector2 clampedMuzzle))
        {
            muzzle = clampedMuzzle;
            muzzleBlocked = true;
        }
        Vector2 baseDir = orbiting != null
            ? orbiting.GetAimDirection()
            : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        WeaponEvolutionId evo = w.Evolution;
        bool hasCritSource = RunState.Has(Passive.Critico777) || evo == WeaponEvolutionId.TamborDaFortuna;
        float critChance = (hasCritSource ? PassiveRules.CritChance : 0f) + RunState.DrinkCritChance;
        float extraBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);

        // 8. Mira Laser: feixe instantâneo hitscan atravessando inimigos até o primeiro sólido (-15%/alvo, piso 40%).
        if (evo == WeaponEvolutionId.MiraLaser)
        {
            FireMiraLaser(w, player.GlobalPosition, muzzleBlocked ? player.GlobalPosition : muzzle, baseDir, critChance, extraBonus);
            PlayFireSound(d);
            AudioManager.Instance?.PlayEvolution(evo);
            return;
        }

        if (ProjectileScene == null) return;

        bool isTwinPistols = evo == WeaponEvolutionId.PistolasGemeas;
        bool isHeavyAk = evo == WeaponEvolutionId.TiroPesado;
        int n = isTwinPistols ? WeaponEvolutionCatalog.TwinPistolsProjectileCount : Mathf.Max(1, d.ProjectilesPerShot);
        int nativePierce = d.PierceCount + (isHeavyAk ? WeaponEvolutionCatalog.HeavyAkExtraNativePierce : 0);
        int pierce = nativePierce + PassiveRules.ExtraPierce(RunState.Has(Passive.CalibrePesado));
        float damageScale = isTwinPistols ? WeaponEvolutionCatalog.TwinPistolsDamageMultiplier : 1f;
        float projScale = isHeavyAk ? d.ProjectileScale * WeaponEvolutionCatalog.HeavyAkProjectileScaleMultiplier : d.ProjectileScale;
        int ricochets = evo == WeaponEvolutionId.TamborDaFortuna ? WeaponEvolutionCatalog.FortuneDrumMaxRicochetsPerBullet : 0;
        Vector2 perp = baseDir.Orthogonal();

        for (int i = 0; i < n; i++)
        {
            bool isCrit = critChance > 0f && RunState.Rng.NextDouble() < critChance;
            // Fórmula aditiva (PDF, seção 4): DanoBase × (1 + BônusNível + Arsenal + MelhoriasDano + BebidaDano + SaqueRápido) × Crítico.
            float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f) * damageScale;

            // Zona de Roleta Dourada (#117): +20% de dano nos tiros do jogador dentro da zona.
            damage *= RouletteZone.PlayerDamageMultiplier(player.GlobalPosition);

            float offset;
            if (isTwinPistols)
                offset = 0f;
            else if (n > 1)
                offset = Mathf.DegToRad(d.SpreadAngle) * ((float)i / (n - 1) - 0.5f);
            else if (d.SpreadAngle > 0f)
                offset = Mathf.DegToRad((float)GD.RandRange(-d.SpreadAngle * 0.5, d.SpreadAngle * 0.5));
            else
                offset = 0f;

            Vector2 spawnPos = muzzle;
            bool spawnBlocked = muzzleBlocked;
            if (isTwinPistols)
            {
                float side = i == 0 ? -WeaponEvolutionCatalog.TwinPistolsLateralOffsetPx : WeaponEvolutionCatalog.TwinPistolsLateralOffsetPx;
                Vector2 candidate = muzzle + perp * side;
                if (Arena.Instance != null && Projectile.TrySweepSolid(Arena.Instance, player.GlobalPosition, candidate, out Vector2 safePos))
                {
                    spawnPos = safePos;
                    spawnBlocked = true;
                }
                else
                {
                    spawnPos = candidate;
                }
            }

            var v = baseDir.Rotated(offset) * d.ProjectileSpeed; // ProjectileSpeed já é px/s
            var p = ProjectileScene.Instantiate<Projectile>();
            GetTree().CurrentScene.AddChild(p);
            // Passa player.GlobalPosition como origem da varredura inicial para acertar inimigos colados ao jogador (queima-roupa)
            // sem atravessar obstáculos sólidos entre o jogador e a ponta do cano.
            p.Launch(
                spawnPos,
                v,
                damage,
                d.ProjectileLifetime,
                GetProjectileTexture(d),
                projScale,
                pierce,
                isCrit,
                sweepOrigin: player.GlobalPosition,
                blockedBySolid: spawnBlocked,
                nativePierce: nativePierce,
                evolution: evo,
                weaponInstance: w,
                ricochets: ricochets,
                projectileScene: ricochets > 0 ? ProjectileScene : null);
        }

        // 3. Cano Duplo: 1 única onda explosiva frontal em cone (4,5u, 35% do dano total do disparo).
        if (evo == WeaponEvolutionId.CanoDuplo)
        {
            float totalShotBaseDamage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, 1f) * n
                * RouletteZone.PlayerDamageMultiplier(player.GlobalPosition);
            FireRoyalFlushWave(player.GlobalPosition, muzzleBlocked ? player.GlobalPosition : muzzle, baseDir, totalShotBaseDamage);
        }

        PlayFireSound(d);
        if (evo is WeaponEvolutionId.PistolasGemeas or WeaponEvolutionId.CanoDuplo or WeaponEvolutionId.TiroPesado)
            AudioManager.Instance?.PlayEvolution(evo); // camada sobre o disparo; as demais soam no próprio efeito
    }

    #region #110 — Comportamentos explosivos/área

    /// <summary>Arremesso em linha reta (ExplosiveLob / HazardLob): detona em área ao atingir inimigo, sólido ou alcance.</summary>
    void FireLob(WeaponInstance w, bool leavePuddle)
    {
        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        bool muzzleBlocked = false;
        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out muzzleBlocked) : player.GlobalPosition;
        Vector2 spawnPos = muzzleBlocked ? player.GlobalPosition : muzzle;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        // Arremesso em linha reta (~11 u/s) na direção da mira (Spec, Seção 4).
        // A hitbox lógica segue o projétil; arco/sombra, se usados, são apenas offset visual.
        const float LobSpeedUnits = 11f; // u/s
        float flightTime = d.Range / LobSpeedUnits;
        Vector2 velocity = baseDir * LobSpeedUnits * Units.Px; // px/s

        // Bônus de dano, 777 Crítico, Bebida de Dano e Zona de Roleta: mesmo cálculo do disparo balístico.
        float critChance = (RunState.Has(Passive.Critico777) ? PassiveRules.CritChance : 0f) + RunState.DrinkCritChance;
        bool isCrit = critChance > 0f && RunState.Rng.NextDouble() < critChance;
        float extraBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);
        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f)
            * RouletteZone.PlayerDamageMultiplier(player.GlobalPosition);

        var lob = new LobProjectile();
        GetTree().CurrentScene.AddChild(lob);
        lob.Launch(spawnPos, velocity, damage, d.BlastRadius, flightTime, leavePuddle,
            d.PuddleRadius, d.PuddleDuration, d.PuddleDPS, d.PuddleTickInterval,
            isCrit: isCrit, evolution: w.Evolution, sweepOrigin: player.GlobalPosition);

        PlayFireSound(d);
    }

    /// <summary>Arremesso de ficha-mina (Mine): viaja até o alvo/cursor (máx. 3,5u, parando em sólidos) e arma no solo.</summary>
    void FireMine(WeaponInstance w)
    {
        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        bool muzzleBlocked = false;
        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out muzzleBlocked) : player.GlobalPosition;
        Vector2 spawnPos = muzzleBlocked ? player.GlobalPosition : muzzle;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        float maxThrowRange = d.Range * Units.Px;
        float desiredDist = maxThrowRange;
        if (AimSettings.Auto)
        {
            // Em mira automática, planta a ficha na distância do alvo (nunca arremessa 3,5u atrás de inimigos colados).
            if (TryGetAutoAim(out Vector2 autoTarget))
                desiredDist = Mathf.Clamp(player.GlobalPosition.DistanceTo(autoTarget), 0.45f * Units.Px, maxThrowRange);
        }
        else
        {
            // Em mira manual, permite plantar exatamente onde o cursor aponta (até 3,5u).
            desiredDist = Mathf.Clamp(player.GlobalPosition.DistanceTo(player.GetGlobalMousePosition()), 0.45f * Units.Px, maxThrowRange);
        }

        Vector2 end = player.GlobalPosition + baseDir * desiredDist;

        // Para em sólidos (Colisão Única a partir do jogador).
        var arena = Arena.Instance;
        Vector2 landPos = end;
        if (arena != null && Projectile.TrySweepSolid(arena, player.GlobalPosition, end, out Vector2 freePoint))
            landPos = freePoint;

        // Bônus de dano, 777 Crítico, Bebida de Dano e Zona de Roleta: mesmo cálculo do disparo balístico.
        float critChance = (RunState.Has(Passive.Critico777) ? PassiveRules.CritChance : 0f) + RunState.DrinkCritChance;
        bool isMineCrit = critChance > 0f && RunState.Rng.NextDouble() < critChance;
        float extraMineBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);
        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraMineBonus, isMineCrit ? PassiveRules.CritMultiplier : 1f)
            * RouletteZone.PlayerDamageMultiplier(player.GlobalPosition);
        var mine = new Mine();
        GetTree().CurrentScene.AddChild(mine);
        mine.Setup(landPos, damage, d.BlastRadius, d.MineTriggerRadius, d.MineSlowDuration,
            isCrit: isMineCrit, isMagnetic: w.Evolution == WeaponEvolutionId.MinaMagnetica,
            throwOrigin: spawnPos, slowMultiplier: d.MineSlowMultiplier > 0f ? d.MineSlowMultiplier : 0.75f);

        PlayFireSound(d);
    }

    #endregion

    void FireRoyalFlushWave(Vector2 origin, Vector2 visualOrigin, Vector2 baseDir, float totalShotDamage)
    {
        float rangePx = WeaponEvolutionCatalog.RoyalFlushWaveRangeUnits * Units.Px;
        float halfAngleRad = Mathf.DegToRad(WeaponEvolutionCatalog.RoyalFlushWaveHalfAngleDeg);
        float waveDamage = totalShotDamage * WeaponEvolutionCatalog.RoyalFlushWaveDamageFraction;

        EvolutionFx.SpawnRoyalFlushWave(this, visualOrigin, baseDir, rangePx, halfAngleRad);
        UnstableSlot.DamageInCone(origin, baseDir, rangePx, halfAngleRad, waveDamage);

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;
        var arena = Arena.Instance;

        var victims = new List<Enemy>(12);
        foreach (var enemy in spawner.Active)
        {
            if (enemy == null || !IsInstanceValid(enemy) || enemy.IsDead) continue;
            Vector2 delta = enemy.GlobalPosition - origin;
            float dist = delta.Length();
            if (dist > rangePx + enemy.Radius) continue;

            if (dist > enemy.Radius)
            {
                float forward = delta.Dot(baseDir);
                float angle = Mathf.Acos(Mathf.Clamp(forward / dist, -1f, 1f));
                float angularTol = Mathf.Asin(Mathf.Clamp(enemy.Radius / dist, 0f, 1f));
                if (angle > halfAngleRad + angularTol) continue;
            }

            if (arena != null && !arena.ShotClear(origin, enemy.GlobalPosition)) continue;
            victims.Add(enemy);
        }

        for (int i = 0; i < victims.Count; i++)
        {
            var enemy = victims[i];
            if (!IsInstanceValid(enemy) || enemy.IsDead) continue;
            float applied = enemy.TakeDamage(waveDamage, isCrit: false, source: EnemyDamageSource.OtherWeapon);
            if (applied <= 0f || !IsInstanceValid(enemy) || enemy.IsDead) continue;
            if (RunState.Has(Passive.GeloNoCopo)) enemy.ApplySlow();
            if (RunState.Has(Passive.MaoQuente)) enemy.ApplyBurn(applied);
            if (RunState.Has(Passive.AllIn)) enemy.ApplyAllInKnockback(baseDir);
        }
    }

    /// <summary>Alcance máximo do feixe da Mira Laser: cobre toda a diagonal da arena para sempre ir até o 1º sólido.</summary>
    public static float ComputeMiraLaserMaxRangePx(WeaponData d, Arena arena)
    {
        float weaponSpan = d != null
            ? Mathf.Max(d.Range * Units.Px, d.ProjectileSpeed * d.ProjectileLifetime)
            : 40f * Units.Px;
        float arenaDiag = arena != null ? arena.Bounds.Size.Length() + 4f * Units.Px : 45f * Units.Px;
        return Mathf.Max(weaponSpan, arenaDiag);
    }

    void FireMiraLaser(WeaponInstance w, Vector2 origin, Vector2 visualOrigin, Vector2 baseDir, float critChance, float extraBonus)
    {
        var d = w.Data;
        bool isCrit = critChance > 0f && RunState.Rng.NextDouble() < critChance;
        float baseShotDamage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f)
            * RouletteZone.PlayerDamageMultiplier(origin);

        var arena = Arena.Instance;
        float maxRangePx = ComputeMiraLaserMaxRangePx(d, arena);
        Vector2 maxEnd = origin + baseDir * maxRangePx;
        Projectile.TrySweepSolid(arena, origin, maxEnd, out Vector2 beamEnd);

        EvolutionFx.SpawnLaserBeam(this, visualOrigin, beamEnd, isCrit);
        GameFeel.Shake(isCrit ? 6f : 3.5f, 0.12f);
        UnstableSlot.DamageOnSegment(origin, beamEnd, WeaponEvolutionCatalog.MiraLaserBeamHalfWidthPx, baseShotDamage);

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        var hits = new List<(Enemy Enemy, float DistSq)>(16);
        foreach (var enemy in spawner.Active)
        {
            if (enemy == null || !IsInstanceValid(enemy) || enemy.ActiveIndex < 0 || enemy.IsDead) continue;
            Vector2 closest = Geometry2D.GetClosestPointToSegment(enemy.GlobalPosition, origin, beamEnd);
            float reach = WeaponEvolutionCatalog.MiraLaserBeamHalfWidthPx + enemy.Radius;
            if ((enemy.GlobalPosition - closest).LengthSquared() > reach * reach) continue;
            if (arena != null && arena.IsSolid(closest)) continue;
            hits.Add((enemy, (closest - origin).LengthSquared()));
        }

        if (hits.Count > 1) hits.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));

        int hitOrder = 0;
        for (int i = 0; i < hits.Count; i++)
        {
            var enemy = hits[i].Enemy;
            if (!IsInstanceValid(enemy) || enemy.IsDead) continue;

            float dmg = baseShotDamage * WeaponEvolutionCatalog.MiraLaserDamageMultiplier(hitOrder++);
            Vector2 hitPos = enemy.GlobalPosition;
            float applied = enemy.TakeDamage(dmg, isCrit: isCrit, forceFlash: true, source: EnemyDamageSource.OtherWeapon);
            if (applied <= 0f) continue;

            GameFeel.WorldBurst(this, hitPos, new Color(1f, 0.24f, 0.22f), 8, 185f);
            if (isCrit)
            {
                GameFeel.CritBurst(this, hitPos);
                Projectile.SpawnCritPopup(this, hitPos);
            }
            if (IsInstanceValid(enemy) && !enemy.IsDead)
            {
                if (RunState.Has(Passive.GeloNoCopo)) enemy.ApplySlow();
                if (RunState.Has(Passive.MaoQuente)) enemy.ApplyBurn(applied);
                if (RunState.Has(Passive.AllIn)) enemy.ApplyAllInKnockback(baseDir);
            }
        }
    }

    #region #111 — Bolsa VIP (Boomerang) e Cassetete Tático (MeleeArc)

    /// <summary>Atraso mínimo após o retorno da Bolsa VIP (spec Seção 4: retorno + 0,35s).</summary>
    public const float BoomerangPostReturnDelay = 0.35f;

    /// <summary>Bolsa em voo desta arma (1 por vez; null quando livre).</summary>
    Projectile activeBoomerang;
    bool boomerangWasInFlight;
    float boomerangReturnDelay;

    /// <summary>True enquanto a Bolsa VIP / Bolsa Giratória estiver fora da mão do jogador (em voo ou girando).</summary>
    public bool IsBoomerangInFlight => activeBoomerang != null && IsInstanceValid(activeBoomerang);
    public bool IsBoomerangSpinningNow => IsBoomerangInFlight && activeBoomerang.IsBoomerangSpinning;
    public float BoomerangCooldownRemaining => Mathf.Max(0f, boomerangReturnDelay);
    /// <summary>Cooldown interno do corta-projéteis do Cassetete Tático (0.45s).</summary>
    float projectileCutCooldown;

    /// <summary>
    /// #111 — Bolsa VIP (Boomerang): 22 de ida + 22 de volta, alcance 9.5u, inverte imediatamente ao tocar
    /// obstáculo sólido, 1 bolsa em voo por vez (timeout seguro 1.6s). Balas no Pente converte em +10% vel/alcance.
    /// </summary>
    internal void FireBoomerang(WeaponInstance w)
    {
        // Trava de 1 bolsa em voo por vez.
        if (activeBoomerang != null && IsInstanceValid(activeBoomerang))
        {
            activeBoomerang.StartBoomerangReturn(); // já em voo: antecipa a volta
            return;
        }
        activeBoomerang = null;
        if (ProjectileScene == null) return;

        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        bool muzzleBlocked = false;
        Vector2 muzzle = orbiting != null ? orbiting.GetMuzzleGlobalPosition(out muzzleBlocked) : player.GlobalPosition;
        Vector2 spawnPos = muzzleBlocked ? player.GlobalPosition : muzzle;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - player.GlobalPosition;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        // Balas no Pente (melhoria do Caça-níquel de Melhorias) converte em +10% vel/alcance.
        float boomScale = w.BoomerangSpeedRangeMultiplier();
        float speed = d.ProjectileSpeed * boomScale;
        float rangePx = d.Range * Units.Px * boomScale;

        float critChance = (RunState.Has(Passive.Critico777) ? PassiveRules.CritChance : 0f) + RunState.DrinkCritChance;
        bool isCrit = critChance > 0f && RunState.Rng.NextDouble() < critChance;
        float extraBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);
        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f)
            * RouletteZone.PlayerDamageMultiplier(player.GlobalPosition);
        int pierce = d.PierceCount + PassiveRules.ExtraPierce(RunState.Has(Passive.CalibrePesado));

        var p = ProjectileScene.Instantiate<Projectile>();
        GetTree().CurrentScene.AddChild(p);
        p.LaunchBoomerang(spawnPos, baseDir * speed, damage, d.ProjectileLifetime, GetProjectileTexture(d),
            d.ProjectileScale, rangePx, pierce, isCrit, player, sweepOrigin: player.GlobalPosition, evolution: w.Evolution);
        activeBoomerang = p;
        boomerangWasInFlight = true;
        EmitSignal(SignalName.WeaponsChanged);

        PlayFireSound(d);
    }

    /// <summary>
    /// #111 — Cassetete Tático (MeleeArc): dano 29, cone frontal 115°→151° (+4°/nv), alcance 3.1u→3.82u (+0.08u/nv),
    /// checagem ShotClear (não atravessa sólidos), empurrão firme e corta-projéteis no arco (cooldown 0.45s).
    /// O Fôlego (4 golpes + pausa 1.25s) é gerido pelo pente/recarga da arma.
    /// </summary>
    internal void FireMeleeArc(WeaponInstance w)
    {
        var d = w.Data;
        var player = (Node2D)GetParent();
        var orbiting = GetOrbitingWeapon();

        Vector2 origin = player.GlobalPosition;
        Vector2 baseDir = orbiting != null ? orbiting.GetAimDirection() : player.GetGlobalMousePosition() - origin;
        if (baseDir.LengthSquared() < 0.0001f) baseDir = Vector2.Right;
        baseDir = baseDir.Normalized();

        float rangePx = d.MeleeRangeAt(w.Level) * Units.Px;
        float halfAngle = Mathf.DegToRad(d.ArcAngleAt(w.Level)) * 0.5f;

        float critChance = (RunState.Has(Passive.Critico777) ? PassiveRules.CritChance : 0f) + RunState.DrinkCritChance;
        bool isCrit = critChance > 0f && RunState.Rng.NextDouble() < critChance;
        float extraBonus = RunState.WeaponDamageBonus(w.SlotIndex) + (w.HasQuickDrawBuff ? PassiveRules.QuickDrawDamageBonus : 0f);
        float damage = d.ComputeShotDamage(w.Level, MetaProgress.DamageBonus, extraBonus, isCrit ? PassiveRules.CritMultiplier : 1f)
            * RouletteZone.PlayerDamageMultiplier(origin);

        bool isShockBaton = w.Evolution == WeaponEvolutionId.BastaoDeChoque;
        int killWeight = isShockBaton ? WeaponEvolutionCatalog.ShockBatonBloodChangeKillWeight : 1;

        // #111 (4.4) / #115: nó visual do arco — leque translúcido (azul-diamante elétrico no Bastão de Choque).
        var visual = new MeleeArcVisual(rangePx, halfAngle, isShockBaton)
        {
            GlobalPosition = origin,
            Rotation = baseDir.Angle(),
            ZIndex = 40,
        };
        GetTree().CurrentScene.AddChild(visual);
        UnstableSlot.DamageInCone(origin, baseDir, rangePx, halfAngle, damage);

        var spawner = EnemySpawner.Instance;
        var arena = Arena.Instance;
        HashSet<Enemy> meleeCritPopped = isShockBaton && isCrit ? new HashSet<Enemy>(8) : null;
        if (spawner != null)
        {
            // #111 (4.4): snapshot de spawner.Active — divisão de Fichona durante o golpe não quebra a iteração.
            var enemies = new List<Enemy>(spawner.Active);
            foreach (var enemy in enemies)
            {
                if (enemy == null || !IsInstanceValid(enemy) || enemy.ActiveIndex < 0 || enemy.IsDead) continue;

                Vector2 toEnemy = enemy.GlobalPosition - origin;
                float dist = toEnemy.Length();
                // #111 (4.4): inclui enemy.Radius — não erra Bosses grandes parados na borda do alcance.
                float reach = rangePx + enemy.Radius;
                if (dist > reach) continue;

                // Cone frontal com tolerância pelo raio do inimigo (nunca erra inimigo colado ou na borda do arco).
                if (dist > enemy.Radius)
                {
                    float angle = Mathf.Abs(baseDir.AngleTo(toEnemy));
                    float angularTol = Mathf.Asin(Mathf.Clamp(enemy.Radius / dist, 0f, 1f));
                    if (angle > halfAngle + angularTol) continue;
                }

                // ShotClear (Colisão Única): golpe não atravessa sólidos.
                if (arena != null && !arena.ShotClear(origin, enemy.GlobalPosition)) continue;

                float applied = enemy.TakeDamage(damage, isCrit: isCrit, bloodChangeKillWeight: killWeight, source: EnemyDamageSource.MeleeArc);
                if (applied > 0f)
                {
                    if (isCrit)
                    {
                        GameFeel.CritBurst(this, enemy.GlobalPosition);
                        Projectile.SpawnCritPopup(this, enemy.GlobalPosition);
                        GameFeel.Shake(4f, 0.1f);
                        meleeCritPopped?.Add(enemy);
                    }
                    // Empurrão firme (respeita Paus/Bosses via ApplyKnockback).
                    enemy.ApplyKnockback(toEnemy.Normalized(), d.MeleePushSpeedPx, ignoreMass: true);
                    if (IsInstanceValid(enemy) && !enemy.IsDead)
                    {
                        if (RunState.Has(Passive.GeloNoCopo)) enemy.ApplySlow();
                        if (RunState.Has(Passive.MaoQuente)) enemy.ApplyBurn(applied);
                    }
                }
            }
        }

        // Corta-projéteis: ESTRITAMENTE restrito ao arco corpo a corpo (3,1u–3,82u) — nunca atua na onda frontal do Bastão de Choque.
        if (projectileCutCooldown <= 0f)
        {
            int cutCount = 0;
            foreach (Node child in GetTree().CurrentScene.GetChildren())
            {
                if (child is not EnemyProjectile ep || !IsInstanceValid(ep) || ep.IsQueuedForDeletion()) continue;
                Vector2 toProj = ep.GlobalPosition - origin;
                if (toProj.LengthSquared() > rangePx * rangePx) continue;
                if (Mathf.Abs(baseDir.AngleTo(toProj)) > halfAngle) continue;
                if (arena != null && !arena.ShotClear(origin, ep.GlobalPosition)) continue;
                ep.QueueFree();
                cutCount++;
            }
            if (cutCount > 0)
            {
                projectileCutCooldown = d.ProjectileCutCooldown;
                AudioManager.Instance?.PlayBatonCut();
                AchievementEngine.OnProjectilesCut(cutCount);
            }
        }

        // 13. Bastão de Choque (#115): lança onda de choque frontal em linha reta até 4,5u (parando no 1º sólido)
        // causando 55% do dano do Cassetete Tático e contando 2x para Troco em Sangue (sem cortar projéteis).
        if (isShockBaton)
        {
            FireShockBatonWave(origin, baseDir, damage * WeaponEvolutionCatalog.ShockBatonWaveDamageMultiplier, isCrit, meleeCritPopped);
            AudioManager.Instance?.PlayEvolution(WeaponEvolutionId.BastaoDeChoque);
        }

        PlayFireSound(d);
    }

    void FireShockBatonWave(Vector2 origin, Vector2 baseDir, float waveDamage, bool isCrit, HashSet<Enemy> alreadyCritPopped = null)
    {
        float waveRangePx = WeaponEvolutionCatalog.ShockBatonWaveRangeUnits * Units.Px;
        float halfWidthPx = WeaponEvolutionCatalog.ShockBatonWaveHalfWidthPx;
        var arena = Arena.Instance;
        Vector2 maxEnd = origin + baseDir * waveRangePx;
        Projectile.TrySweepSolid(arena, origin, maxEnd, out Vector2 waveEnd);

        EvolutionFx.SpawnShockBatonWave(this, origin, waveEnd, halfWidthPx, isCrit);
        UnstableSlot.DamageOnSegment(origin, waveEnd, halfWidthPx, waveDamage);

        var spawner = EnemySpawner.Instance;
        if (spawner == null) return;

        var enemies = new List<Enemy>(spawner.Active);
        foreach (var enemy in enemies)
        {
            if (enemy == null || !IsInstanceValid(enemy) || enemy.ActiveIndex < 0 || enemy.IsDead) continue;
            Vector2 closest = Geometry2D.GetClosestPointToSegment(enemy.GlobalPosition, origin, waveEnd);
            float reach = halfWidthPx + enemy.Radius;
            if ((enemy.GlobalPosition - closest).LengthSquared() > reach * reach) continue;
            if (arena != null && (arena.IsSolid(closest) || !arena.ShotClear(origin, enemy.GlobalPosition))) continue;

            float applied = enemy.TakeDamage(
                waveDamage,
                isCrit: isCrit,
                forceFlash: true,
                bloodChangeKillWeight: WeaponEvolutionCatalog.ShockBatonBloodChangeKillWeight,
                source: EnemyDamageSource.MeleeArc);
            if (applied <= 0f) continue;

            if (isCrit && (alreadyCritPopped == null || !alreadyCritPopped.Contains(enemy)))
            {
                GameFeel.CritBurst(this, enemy.GlobalPosition);
                Projectile.SpawnCritPopup(this, enemy.GlobalPosition);
                GameFeel.Shake(3.5f, 0.08f);
            }
            if (IsInstanceValid(enemy) && !enemy.IsDead)
            {
                if (RunState.Has(Passive.GeloNoCopo)) enemy.ApplySlow();
                if (RunState.Has(Passive.MaoQuente)) enemy.ApplyBurn(applied);
                if (RunState.Has(Passive.AllIn)) enemy.ApplyAllInKnockback(baseDir);
            }
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (GameManager.Instance != null && (GameManager.Instance.State != GameState.Playing || GameManager.Instance.IsSandboxWeaponsPaused))
            return;
        // Resfria o corta-projéteis e limpa a referência da bolsa quando ela é liberada.
        if (projectileCutCooldown > 0f) projectileCutCooldown = Mathf.Max(0f, projectileCutCooldown - (float)delta);
        if (activeBoomerang != null && !IsInstanceValid(activeBoomerang)) activeBoomerang = null;
    }

    /// <summary>#111: Fôlego atual do Cassetete Tático para o HUD (golpes restantes / total).</summary>
    public (int current, int max) GetStamina(WeaponInstance w)
    {
        if (w == null || w.Data.Behavior != WeaponData.WeaponBehavior.MeleeArc) return (0, 0);
        return (w.Ammo, w.MagazineSize);
    }

    #endregion

    Enemy autoTarget;
    ulong autoTargetFrame = ulong.MaxValue;
}

/// <summary>
/// #111 (4.4): nó visual temporário do arco do Cassetete Tático — leque translúcido desenhado via _Draw()
/// (crescimento 115°→151° / 3.1u→3.82u legível), auto-removido via QueueFree() após ~0,15s.
/// </summary>
public partial class MeleeArcVisual : Node2D
{
    readonly float rangePx;
    readonly float halfAngle;
    readonly bool isShockBaton;
    const float Duration = 0.17f;
    float elapsed;

    public MeleeArcVisual(float rangePx, float halfAngle, bool isShockBaton = false)
    {
        this.rangePx = rangePx;
        this.halfAngle = halfAngle;
        this.isShockBaton = isShockBaton;
    }

    public override void _Process(double delta)
    {
        elapsed += (float)delta;
        if (elapsed >= Duration)
        {
            QueueFree();
            return;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float t = Mathf.Clamp(elapsed / Duration, 0f, 1f);
        float alpha = 1f - t * t;
        // Varredura rápida da lâmina de impacto nos primeiros ~40% da animação (slash smear dinâmico, vazado no centro)
        float sweepEnd = Mathf.Lerp(-halfAngle * 0.25f, halfAngle, Mathf.Clamp(t / 0.36f, 0f, 1f));
        float sweepStart = Mathf.Lerp(-halfAngle, halfAngle * 0.25f, Mathf.Clamp((t - 0.18f) / 0.82f, 0f, 1f));
        if (sweepEnd <= sweepStart + 0.02f) return;

        const int steps = 22;
        var crescent = new Vector2[(steps + 1) * 2];
        var coreStrip = new Vector2[(steps + 1) * 2];
        float innerFrac = isShockBaton ? 0.56f : 0.58f;

        for (int i = 0; i <= steps; i++)
        {
            float frac = (float)i / steps;
            float ang = Mathf.Lerp(sweepStart, sweepEnd, frac);
            // Afila suavemente nas pontas da meia-lua (silhueta de golpe melee de verdade, sem "fatia de pizza")
            float taper = Mathf.Sin(Mathf.Pow(frac, 0.72f) * Mathf.Pi);
            float outerR = rangePx * (0.94f + 0.06f * taper);
            float innerR = rangePx * Mathf.Lerp(outerR / rangePx, innerFrac, taper);
            float coreInnerR = rangePx * Mathf.Lerp(outerR / rangePx, 0.84f, taper);

            Vector2 dir = Vector2.FromAngle(ang);
            crescent[i] = dir * outerR;
            crescent[(steps + 1) * 2 - 1 - i] = dir * innerR;
            coreStrip[i] = dir * outerR;
            coreStrip[(steps + 1) * 2 - 1 - i] = dir * coreInnerR;
        }

        // Paleta VIP Segurança de Cassino: ouro-âmbar metálico + champanhe (com carga de alta tensão dourado-violeta no Bastão de Choque)
        Color outerGlow = isShockBaton
            ? new Color(0.82f, 0.30f, 1.00f, alpha * 0.30f)
            : new Color(0.95f, 0.58f, 0.12f, alpha * 0.24f);
        Color bodyFill = isShockBaton
            ? new Color(1.00f, 0.76f, 0.22f, alpha * 0.46f)
            : new Color(1.00f, 0.78f, 0.28f, alpha * 0.36f);
        Color hotEdge = new Color(1.00f, 0.97f, 0.84f, alpha * (isShockBaton ? 0.92f : 0.78f));

        DrawColoredPolygon(crescent, bodyFill);
        DrawColoredPolygon(coreStrip, hotEdge);
        DrawArc(Vector2.Zero, rangePx + 2.5f, sweepStart, sweepEnd, steps, outerGlow, 7.0f * (1f - t * 0.4f), antialiased: true);
        DrawArc(Vector2.Zero, rangePx, sweepStart, sweepEnd, steps, hotEdge, (isShockBaton ? 3.2f : 2.4f) * (1f - t * 0.4f), antialiased: true);

        if (isShockBaton)
        {
            // Micro-faíscas de alta tensão percorrendo a borda externa da crescente
            int sparks = 4;
            for (int s = 0; s < sparks; s++)
            {
                float sf = (s + 0.5f) / sparks;
                float a = Mathf.Lerp(sweepStart, sweepEnd, sf);
                Vector2 p0 = Vector2.FromAngle(a) * (rangePx * 0.86f);
                Vector2 p1 = Vector2.FromAngle(a + 0.08f) * (rangePx * 1.03f);
                DrawLine(p0, p1, new Color(1f, 0.96f, 0.78f, alpha * 0.90f), 1.8f, antialiased: true);
            }
        }
    }
}
