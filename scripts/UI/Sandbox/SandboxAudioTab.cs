using System;
using Godot;
using static SandboxWidgets;

public sealed class SandboxAudioTab : SandboxTab
{
    static readonly (string Label, Action<AudioManager> Play)[] Tracks =
    {
        ("Fase", a => a.PlayMainMusic()),
        ("Sala de Descanso", a => a.PlayLoungeMusic()),
        ("Rainha", a => a.PlayBossMusic(BossKind.Rainha)),
        ("Rei Tigre", a => a.PlayBossMusic(BossKind.Rei)),
        ("Máquina", a => a.PlayBossMusic(BossKind.MaquinaCacaNiquel)),
    };

    static readonly (string Label, Action<AudioManager> Play)[] Effects =
    {
        ("Entrada do boss", a => a.PlayBossSpawn()),
        ("Fase concluída", a => a.PlayStageClear()),
        ("Jackpot", a => a.PlayJackpot()),
        ("Roleta", a => a.PlayRouletteSpin()),
        ("Reroll", a => a.PlayReroll()),
        ("Reciclar giro", a => a.PlayRecycle()),
        ("Evolução", a => a.PlayEvolutionJingle()),
        ("Conquista", a => a.PlayAchievementUnlock()),
        ("Voucher", a => a.PlayVoucherClaim()),
        ("Bebida", a => a.PlayDrink()),
        ("Cura", a => a.PlayHeal()),
        ("Coleta", a => a.PlayPickup()),
        ("Dano no jogador", a => a.PlayPlayerHurt()),
        ("Dash", a => a.PlayDodgeRoll()),
        ("Explosão", a => a.PlayExplosion()),
        ("Bomba", a => a.PlayBombExplosion()),
        ("Mina", a => a.PlayMineExplosion()),
        ("Molotov", a => a.PlayMolotovBreak()),
        ("Alerta do slot", a => a.PlayUnstableSlotAlert()),
        ("Holofote VIP", a => a.PlaySpotlightEnter()),
    };

    public override string Title => "ÁUDIO";

    protected override void Build(VBoxContainer page)
    {
        AddGrid(page, "TRILHAS", Tracks, UiTone.Purple);
        page.AddChild(MakeButton("PARAR MÚSICA", () => Play("música parada", a => a.StopMusic()), UiTone.Crimson, 12));
        AddGrid(page, "EFEITOS", Effects, UiTone.Slate);
    }

    void AddGrid(VBoxContainer page, string header, (string Label, Action<AudioManager> Play)[] entries, UiTone tone)
    {
        page.AddChild(MakeSectionHeader(header));
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        page.AddChild(grid);
        foreach (var (label, play) in entries)
            grid.AddChild(MakeButton(label, () => Play(label, play), tone, 12));
    }

    void Play(string label, Action<AudioManager> play)
    {
        var audio = AudioManager.Instance;
        if (audio == null) return;
        play(audio);
        SetStatus($"Áudio: {label}");
    }
}
