using Godot;

/// <summary>
/// Ponto único de áudio. Os clipes são atribuídos em AudioManager.tscn; Play ignora os que ainda estão vazios.
/// </summary>
public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; }

    [Export] public AudioStream Shoot { get; set; }
    [Export] public AudioStream EnemyHit { get; set; }
    [Export] public AudioStream EnemyDeath { get; set; }
    [Export] public AudioStream PlayerHurt { get; set; }
    [Export] public AudioStream Pickup { get; set; }
    [Export] public AudioStream Heal { get; set; }
    [Export] public AudioStream SlotSpin { get; set; }
    [Export] public AudioStream SlotWin { get; set; }
    [Export] public AudioStream Drink { get; set; }
    [Export] public float DrinkVolumeDb { get; set; } = 10f;
    [Export] public AudioStream Jackpot { get; set; }
    [Export] public AudioStream BossSpawn { get; set; }
    [Export] public AudioStream GameOver { get; set; }
    [Export] public AudioStream Victory { get; set; }
    [Export] public AudioStream Explosion { get; set; }
    [Export] public AudioStream WeaponReload { get; set; }
    [Export] public AudioStream DodgeRoll { get; set; }
    [Export] public AudioStream RouletteSpin { get; set; }
    [Export] public AudioStream StageClear { get; set; }
    /// <summary>Carga do leque da Rainha; é cortada pelo QueenRelease quando ela atira.</summary>
    [Export] public AudioStream QueenCharge { get; set; }
    [Export] public AudioStream QueenRelease { get; set; }
    [Export] public AudioStream QueenSpiral { get; set; }
    /// <summary>Barra de carga de qualquer inimigo comum (a Rainha tem a dela).</summary>
    [Export] public AudioStream EnemyCharge { get; set; }
    [Export] public AudioStream KingFoots { get; set; }
    [Export] public AudioStream KingStop { get; set; }
    /// <summary>Clique de escolha de item nas máquinas da sala de descanso.</summary>
    [Export] public AudioStream Select { get; set; }
    [Export] public AudioStream EnterRoom { get; set; }

    [ExportGroup("Checkpoint 7 (#122)")]
    [Export] public AudioStream BombExplosion { get; set; }
    [Export] public AudioStream MineBeep { get; set; }
    [Export] public AudioStream MineExplosion { get; set; }
    [Export] public AudioStream MolotovBreak { get; set; }
    [Export] public AudioStream MolotovPuddleLoop { get; set; }
    [Export] public AudioStream BagBounce { get; set; }
    [Export] public AudioStream BatonCut { get; set; }
    [Export] public AudioStream EvolutionJingle { get; set; }
    /// <summary>Um clipe por evolução, na ordem de WeaponEvolutionId (índice = id - 1).</summary>
    [Export] public Godot.Collections.Array<AudioStream> EvolutionSfx { get; set; } = new();
    [Export] public AudioStream Reroll { get; set; }
    [Export] public AudioStream Recycle { get; set; }
    [Export] public AudioStream UnstableSlotAlert { get; set; }
    [Export] public AudioStream UnstableSlotExplosion { get; set; }
    /// <summary>Dura os 2s de RouletteZone.WarnSeconds: toca sem variação de pitch.</summary>
    [Export] public AudioStream RouletteZoneWarn { get; set; }
    [Export] public AudioStream RouletteZoneGolden { get; set; }
    [Export] public AudioStream RouletteZoneInactive { get; set; }
    [Export] public AudioStream SpotlightEnter { get; set; }

    [ExportGroup("Checkpoint 8 (#135)")]
    /// <summary>Jingle dedicado de Conquista Desbloqueada (#135); usa Jackpot como fallback enquanto vazio.</summary>
    [Export] public AudioStream AchievementUnlock { get; set; }
    /// <summary>SFX dedicado de resgate/conversão de Voucher (#135); usa SlotWin como fallback enquanto vazio.</summary>
    [Export] public AudioStream VoucherClaim { get; set; }

    [ExportGroup("Música")]
    /// <summary>Trilha de fundo em loop. Toca desde o início e não para no reload da cena.</summary>
    [Export] public AudioStream Music { get; set; }
    /// <summary>Trilha dos rounds de boss.</summary>
    [Export] public AudioStream BossMusic { get; set; }
    /// <summary>Trilha da Rainha: substitui a principal desde que ela aparece até morrer.</summary>
    [Export] public AudioStream QueenMusic { get; set; }
    /// <summary>Trilha do Rei Tigre, da aparição até morrer.</summary>
    [Export] public AudioStream KingMusic { get; set; }
    /// <summary>Trilha calma do Menu e da Sala de Descanso.</summary>
    [Export] public AudioStream LoungeMusic { get; set; }
    /// <summary>Volume da trilha de boss.</summary>
    [Export] public float MusicVolumeDb { get; set; } = -4f;
    /// <summary>Volume da trilha principal (a gravação é mais baixa que a do boss).</summary>
    [Export] public float MainMusicVolumeDb { get; set; } = 3f;
    /// <summary>Trecho da trilha principal que fica em loop (s). Fim &lt;= 0 = faixa inteira.</summary>
    [Export] public float MainLoopStart { get; set; } = 0f;
    [Export] public float MainLoopEnd { get; set; } = 0f;
    /// <summary>Tempo de troca entre as trilhas (s).</summary>
    [Export] public float MusicFade { get; set; } = 0.8f;

    AudioStreamPlayer source, music, slotSpin, queenCharge, kingFoots, bossIntro;
    AudioStreamPlayer puddleLoop, houseDrinkLoop, magneticMineLoop, rouletteWarn;
    readonly System.Collections.Generic.Dictionary<AudioStream, ulong> lastPlayedMsec = new();

    public const string MusicBus = "Music";
    public const string SfxBus = "SFX";
    const string SettingsPath = "user://settings.cfg";
    static readonly string[] VolumeBuses = { "Master", MusicBus, SfxBus };

    public override void _Ready()
    {
        Instance = this;
        EnsureBuses();
        LoadVolumes();
        ProcessMode = ProcessModeEnum.Always; // o caça-níquel toca com o jogo pausado
        source = GetNode<AudioStreamPlayer>("Source");
        source.Bus = SfxBus;
        // Polifônico: trocar o Stream de um player comum cortaria o efeito anterior.
        // 32 vozes: sem voz livre a Godot recusa o som em silêncio, e a explosão é pedida depois dos acertos.
        source.Stream = new AudioStreamPolyphonic { Polyphony = 32 };
        slotSpin = new AudioStreamPlayer { Bus = SfxBus, Stream = LoopCopy(SlotSpin) };
        AddChild(slotSpin);
        queenCharge = new AudioStreamPlayer { Bus = SfxBus, Stream = QueenCharge, ProcessMode = ProcessModeEnum.Pausable };
        AddChild(queenCharge);
        kingFoots = new AudioStreamPlayer { Bus = SfxBus, Stream = LoopCopy(KingFoots), ProcessMode = ProcessModeEnum.Pausable };
        AddChild(kingFoots);
        bossIntro = new AudioStreamPlayer { Bus = SfxBus, Stream = BossSpawn };
        AddChild(bossIntro);
        puddleLoop = AddLoop(MolotovPuddleLoop);
        houseDrinkLoop = AddLoop(EvolutionClip(WeaponEvolutionId.DrinkDaCasa));
        magneticMineLoop = AddLoop(EvolutionClip(WeaponEvolutionId.MinaMagnetica));
        // Player próprio: o aviso pausa junto com o ciclo da zona (UpdateWeaponLoops), senão terminaria antes da troca.
        rouletteWarn = new AudioStreamPlayer { Bus = SfxBus, Stream = RouletteZoneWarn };
        AddChild(rouletteWarn);
        StartMusic();
    }

    Tween musicFade;
    AudioStream targetStream;

    void StartMusic()
    {
        music = new AudioStreamPlayer { Bus = MusicBus };
        AddChild(music);
        // Loop garantido mesmo se a flag do MP3 não pegar: ao terminar, recomeça a mesma faixa.
        music.Finished += OnMusicFinished;
        SwitchMusic(LoungeMusic ?? Music, fade: false);
    }

    void OnMusicFinished()
    {
        if (music == null || music.Stream == null || !IsInsideTree()) return;
        music.Play(StartOf(music.Stream));
    }

    public override void _ExitTree()
    {
        musicFade?.Kill();
        musicFade = null;
        targetStream = null;

        if (music != null)
        {
            music.Finished -= OnMusicFinished;
            StopAndClear(music);
        }
        StopAndClear(source);
        StopAndClear(slotSpin);
        StopAndClear(queenCharge);
        StopAndClear(kingFoots);
        StopAndClear(bossIntro);

        if (Instance == this) Instance = null;
    }

    static void StopAndClear(AudioStreamPlayer player)
    {
        if (player == null) return;
        player.Stop();
        player.Stream = null;
    }

    /// <summary>Trilha normal da fase.</summary>
    public void PlayMainMusic() => SwitchMusic(Music, true);

    /// <summary>Trilha calma (cai na normal se não houver).</summary>
    public void PlayLoungeMusic() => SwitchMusic(LoungeMusic ?? Music, true);

    /// <summary>Trilha do boss (cai na normal se não houver).</summary>
    public void PlayBossMusic(BossKind kind) => SwitchMusic(BossTrack(kind) ?? Music, true);

    public AudioStream BossTrack(BossKind kind) => kind switch
    {
        BossKind.Rainha => QueenMusic ?? BossMusic,
        BossKind.Rei => KingMusic ?? BossMusic,
        _ => BossMusic,
    };

    public void StopMusic()
    {
        musicFade?.Kill();
        musicFade = null;
        targetStream = null;
        music?.Stop();
    }

    /// <summary>Duração do som que trava o jogo; 0 sem áudio (self-check/headless), para não travar.</summary>
    public double JingleSeconds(AudioStream clip) =>
        AudioServer.GetDriverName() == "Dummy" || System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--selfcheck") >= 0
            ? 0 : clip?.GetLength() ?? 0;

    public void PlayBossJingle(AudioStream clip)
    {
        StopMusic();
        if (bossIntro == null) return;
        bossIntro.Stream = clip;
        bossIntro.Play();
    }

    public void StopBossIntro() => bossIntro?.Stop();

    void SwitchMusic(AudioStream stream, bool fade)
    {
        if (music == null || stream == null) return;
        if (AudioServer.GetDriverName() == "Dummy" || System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--selfcheck") >= 0) return;
        if (targetStream == stream && music.Playing) return;
        if (stream is AudioStreamMP3 mp3) mp3.Loop = true;

        targetStream = stream;
        musicFade?.Kill();
        musicFade = null;

        if (music.Stream == stream && music.Playing)
        {
            if (!fade)
            {
                music.VolumeDb = VolumeOf(stream);
                return;
            }
            musicFade = CreateTween();
            musicFade.TweenProperty(music, "volume_db", VolumeOf(stream), MusicFade * 0.5f);
            return;
        }

        if (!fade || !music.Playing)
        {
            music.Stream = stream;
            music.VolumeDb = VolumeOf(stream);
            music.Play(StartOf(stream));
            return;
        }
        musicFade = CreateTween();
        musicFade.TweenProperty(music, "volume_db", -40f, MusicFade * 0.5f);
        musicFade.TweenCallback(Callable.From(() =>
        {
            if (music == null || !IsInstanceValid(music) || !IsInsideTree()) return;
            music.Stream = stream;
            music.Play(StartOf(stream));
        }));
        musicFade.TweenProperty(music, "volume_db", VolumeOf(stream), MusicFade * 0.5f);
    }

    /// <summary>Canais Music e SFX (enviam para o Master) para o menu de pausa controlar separado.</summary>
    static void EnsureBuses()
    {
        foreach (string name in new[] { MusicBus, SfxBus })
        {
            if (AudioServer.GetBusIndex(name) >= 0) continue;
            int i = AudioServer.BusCount;
            AudioServer.AddBus(i);
            AudioServer.SetBusName(i, name);
            AudioServer.SetBusSend(i, "Master");
        }
    }

    /// <summary>Volume linear (0 a 1) de "Master", "Music" ou "SFX".</summary>
    public static float GetVolume(string bus)
    {
        int i = AudioServer.GetBusIndex(bus);
        if (i < 0 || AudioServer.IsBusMute(i)) return 0f;
        return Mathf.DbToLinear(AudioServer.GetBusVolumeDb(i));
    }

    public static void SetVolume(string bus, float linear, bool save = true)
    {
        int i = AudioServer.GetBusIndex(bus);
        if (i < 0) return;
        linear = Mathf.Clamp(linear, 0f, 1f);
        AudioServer.SetBusMute(i, linear <= 0.001f);
        AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb(Mathf.Max(linear, 0.001f)));
        if (save) SaveVolumes();
    }

    static void LoadVolumes()
    {
        try
        {
            var cfg = new ConfigFile();
            if (cfg.Load(SettingsPath) != Error.Ok) return;
            foreach (string bus in VolumeBuses)
            {
                Variant val = cfg.GetValue("audio", bus, 1f);
                float linear = val.VariantType == Variant.Type.Float ? (float)val
                    : val.VariantType == Variant.Type.Int ? (int)val
                    : 1f;
                if (float.IsNaN(linear) || float.IsInfinity(linear)) linear = 1f;
                SetVolume(bus, linear, save: false);
            }
        }
        catch (System.Exception e)
        {
            GD.PushWarning($"[AudioManager] Falha ao ler volumes de '{SettingsPath}', usando padrão: {e.Message}");
        }
    }

    static void SaveVolumes()
    {
        var cfg = new ConfigFile();
        cfg.Load(SettingsPath); // preserva outras seções
        foreach (string bus in VolumeBuses) cfg.SetValue("audio", bus, GetVolume(bus));
        cfg.Save(SettingsPath);
    }

    float VolumeOf(AudioStream stream) => stream == Music ? MainMusicVolumeDb : MusicVolumeDb;
    float StartOf(AudioStream stream) => stream == Music ? MainLoopStart : 0f;

    /// <summary>Trilha principal: ao passar do fim do trecho, volta para o início dele.</summary>
    public override void _Process(double delta)
    {
        UpdateWeaponLoops();
        if (music == null || !music.Playing || music.Stream != Music || MainLoopEnd <= 0f) return;
        if (music.GetPlaybackPosition() >= MainLoopEnd) music.Seek(MainLoopStart);
    }

    /// <summary>Cópia em loop: o original segue tocando uma vez só (SlotSpin e RouletteSpin usam o mesmo arquivo).</summary>
    public static AudioStream LoopCopy(AudioStream clip)
    {
        var copy = (AudioStream)clip?.Duplicate();
        if (copy is AudioStreamMP3 mp3) mp3.Loop = true;
        else if (copy is AudioStreamWav wav)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopBegin = 0;
            wav.LoopEnd = Mathf.RoundToInt(wav.GetLength() * wav.MixRate); // em amostras; 0 não repetiria nada
        }
        return copy;
    }

    AudioStreamPlayer AddLoop(AudioStream clip)
    {
        var player = new AudioStreamPlayer { Bus = SfxBus, Stream = clip };
        AddChild(player);
        return player;
    }

    /// <summary>
    /// Poças e minas magnéticas: um loop por tipo, por mais que haja várias. Segue o estado do jogo a cada frame,
    /// então pausa, troca de cena e fim de run silenciam sem depender de quem criou ou removeu o nó.
    /// </summary>
    void UpdateWeaponLoops()
    {
        var gm = GameManager.Instance;
        bool running = gm != null && gm.State == GameState.Playing && !gm.IsSandboxEnemiesPaused && !GetTree().Paused;
        SetLoop(puddleLoop, running && AllyPuddle.AnyActive(houseDrink: false));
        SetLoop(houseDrinkLoop, running && AllyPuddle.AnyActive(houseDrink: true));
        SetLoop(magneticMineLoop, running && Mine.AnyMagneticPulling);
        rouletteWarn.StreamPaused = GetTree().Paused || (gm != null && gm.IsSandboxEnemiesPaused);
        if (!RouletteZonesAudible) rouletteWarn.Stop();
    }

    /// <summary>As zonas seguem alternando depois da fase concluída, mas em silêncio.</summary>
    static bool RouletteZonesAudible => RouletteZone.ActiveZones.Count > 0 && HordeDirector.Instance?.IsCleared != true;

    static void SetLoop(AudioStreamPlayer player, bool on)
    {
        if (player == null || player.Stream == null || player.Playing == on) return;
        if (on) player.Play();
        else player.Stop();
    }

    /// <summary>Falso se o mesmo clipe tocou há menos de minMsec: mini-bombas e Zonas de Roleta disparam juntas no mesmo frame.</summary>
    public bool TryReserve(AudioStream clip, ulong nowMsec, ulong minMsec = 50)
    {
        if (clip == null || (lastPlayedMsec.TryGetValue(clip, out ulong last) && nowMsec - last < minMsec)) return false;
        lastPlayedMsec[clip] = nowMsec;
        return true;
    }

    /// <summary>Efeito com intervalo mínimo por clipe e leve variação de pitch (±4%, como nos disparos).</summary>
    void PlaySfx(AudioStream clip, float pitchJitter = 0.04f, ulong minMsec = 50)
    {
        if (!TryReserve(clip, Time.GetTicksMsec(), minMsec)) return;
        Play(clip, pitch: 1f + (float)GD.RandRange(-pitchJitter, pitchJitter));
    }

    public AudioStream EvolutionClip(WeaponEvolutionId id)
    {
        int i = (int)id - 1;
        return i >= 0 && i < EvolutionSfx.Count ? EvolutionSfx[i] : null;
    }

    void Play(AudioStream clip, float volumeDb = 0f, float pitch = 1f)
    {
        if (clip == null || source == null || source.Stream == null) return;
        if (!source.Playing) source.Play();
        if (source.GetStreamPlayback() is AudioStreamPlaybackPolyphonic poly)
            poly.PlayStream(clip, volumeDb: volumeDb, pitchScale: pitch);
    }

    public void PlayShoot() => Play(Shoot);
    public void PlayEnemyHit() => PlaySfx(EnemyHit);
    public void PlayEnemyDeath() => PlaySfx(EnemyDeath);
    public void PlayPlayerHurt() => Play(PlayerHurt);
    public void PlayPickup() => Play(Pickup);
    public void PlayHeal() => Play(Heal);
    public void StartSlotSpin() => slotSpin?.Play();
    public void StopSlotSpin() => slotSpin?.Stop();
    public void PlaySlotWin() => Play(SlotWin);
    public void PlayDrink() => Play(Drink, DrinkVolumeDb);
    public void PlayJackpot() => Play(Jackpot);
    public void PlayBossSpawn() => Play(BossSpawn);
    public void PlayGameOver() { StopMusic(); Play(GameOver); }
    public void PlayVictory() { StopMusic(); Play(Victory); }
    public void PlayExplosion() => PlaySfx(Explosion);
    public void PlayWeaponReload() => Play(WeaponReload);
    public void PlayDodgeRoll() => Play(DodgeRoll);
    public void PlayRouletteSpin() => Play(RouletteSpin);
    public void PlayStageClear() => Play(StageClear);
    public void PlayEnemyCharge() => Play(EnemyCharge);
    public void PlaySelect() => Play(Select);
    public void PlayEnterRoom() => Play(EnterRoom);
    public void StartKingFoots() { if (kingFoots != null && !kingFoots.Playing) kingFoots.Play(); }
    public void PlayKingStop() { kingFoots?.Stop(); Play(KingStop); }
    public void StartQueenCharge() => queenCharge?.Play();
    public void PlayQueenSpiral() { queenCharge?.Stop(); Play(QueenSpiral); }
    public void PlayQueenRelease() { queenCharge?.Stop(); Play(QueenRelease); }

    public void PlayBombExplosion() => PlaySfx(BombExplosion);
    public void PlayMineBeep() => PlaySfx(MineBeep);
    public void PlayMineExplosion() => PlaySfx(MineExplosion);
    public void PlayMolotovBreak() => PlaySfx(MolotovBreak);
    public void PlayBagBounce() => PlaySfx(BagBounce);
    public void PlayBatonCut() => PlaySfx(BatonCut);
    public void PlayEvolutionJingle() => PlaySfx(EvolutionJingle, pitchJitter: 0f);
    public void PlayEvolution(WeaponEvolutionId id) => PlaySfx(EvolutionClip(id));
    public void PlayReroll() => PlaySfx(Reroll);
    public void PlayRecycle() => PlaySfx(Recycle, pitchJitter: 0f);
    public void PlayUnstableSlotAlert() => PlaySfx(UnstableSlotAlert);
    public void PlayUnstableSlotExplosion() => PlaySfx(UnstableSlotExplosion);
    public void PlayRouletteZoneWarn()
    {
        if (RouletteZonesAudible && !rouletteWarn.Playing) rouletteWarn.Play(); // as zonas do Ato 2 avisam juntas
    }
    public void PlayRouletteZonePhase(bool golden)
    {
        if (RouletteZonesAudible) PlaySfx(golden ? RouletteZoneGolden : RouletteZoneInactive, pitchJitter: 0f);
    }
    public void PlaySpotlightEnter() => PlaySfx(SpotlightEnter, minMsec: 1500);
    public void PlayAchievementUnlock() => PlaySfx(AchievementUnlock ?? Jackpot, pitchJitter: 0f);
    public void PlayVoucherClaim() => PlaySfx(VoucherClaim ?? SlotWin, pitchJitter: 0f);

    /// <summary>Para loops/cargas contínuas de combate (Rei, Rainha) sem afetar música ou UI.</summary>
    public void StopCombatLoops()
    {
        kingFoots?.Stop();
        queenCharge?.Stop();
    }
}
