using System.Collections.Generic;
using Godot;

/// <summary>
/// Modal do Caça-níquel de Armas: pausa o jogo, cobra o giro, sorteia o tier pela Tabela A de Sorte
/// e só então anima os 3 rolos. O jogador escolhe 1 slot ou RECUSA o giro (a ficha não volta).
/// </summary>
public partial class SlotMachineUI : CanvasLayer
{
    public static SlotMachineUI Instance { get; private set; }
    public static bool IsOpen => Instance != null && IsInstanceValid(Instance) && Instance.panel != null && Instance.panel.Visible;

    /// <summary>Banco de armas sorteáveis.</summary>
    [Export] public Godot.Collections.Array<WeaponData> WeaponPool { get; set; }
    [Export] public WeaponSystem WeaponSystem { get; set; }

    [Export] public float SpinDuration { get; set; } = 1.2f;
    [Export] public float SpinTick { get; set; } = 0.06f;
    [Export] public float CloseDelay { get; set; } = 1.3f;

    WeaponData[] reels = new WeaponData[3];
    readonly Button[] buttons = new Button[3];
    readonly ColorRect[] colors = new ColorRect[3];
    readonly TextureRect[] icons = new TextureRect[3];
    readonly Label[] labels = new Label[3];
    readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
    Control panel;
    Label resultText;
    Button declineButton;
    Control replaceBox;
    Label replacePrompt;
    Button replaceSlot1Button, replaceSlot2Button, discardWeaponButton;
    WeaponData pendingWeapon;
    int pendingMatches, pendingLevels;
    bool choosing;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always; // roda com o jogo pausado
        panel = GetNode<Control>("Panel");
        resultText = GetNode<Label>("Panel/Result");
        resultText.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        resultText.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(resultText, 5);
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            buttons[i] = GetNode<Button>($"Panel/Slot{i}");
            colors[i] = GetNode<ColorRect>($"Panel/Slot{i}/Color");
            labels[i] = GetNode<Label>($"Panel/Slot{i}/Label");
            CasinoUiTheme.StyleOptionCardButton(buttons[i], CasinoUiTheme.Gold, highlighted: true);
            labels[i].AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
            CasinoUiTheme.ApplyOutline(labels[i], 4);

            icons[i] = new TextureRect
            {
                AnchorLeft = 0f, AnchorRight = 1f, AnchorTop = 0f, AnchorBottom = 1f,
                OffsetLeft = 14f, OffsetRight = -14f, OffsetTop = 10f, OffsetBottom = -48f,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            buttons[i].AddChild(icons[i]);
            buttons[i].MoveChild(icons[i], labels[i].GetIndex());

            labels[i].AnchorLeft = 0f; labels[i].AnchorRight = 1f;
            labels[i].AnchorTop = 1f; labels[i].AnchorBottom = 1f;
            labels[i].OffsetLeft = 8f; labels[i].OffsetRight = -8f;
            labels[i].OffsetTop = -44f; labels[i].OffsetBottom = -6f;
            labels[i].AddThemeFontSizeOverride("font_size", 22);
            labels[i].AddThemeColorOverride("font_color", Colors.White);

            buttons[i].Pressed += () => Choose(idx);
        }

        declineButton = new Button
        {
            Text = "RECUSAR GIRO",
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -165f, OffsetRight = 165f, OffsetTop = 122f, OffsetBottom = 172f,
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(declineButton, UiTone.Slate, fontSize: 20, minHeight: 50f);
        declineButton.Pressed += Decline;
        panel.AddChild(declineButton);

        BuildReplacementModal();
        panel.Visible = false;
    }

    void BuildReplacementModal()
    {
        var box = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -460f, OffsetRight = 460f, OffsetTop = -170f, OffsetBottom = 170f,
            Visible = false,
        };
        CasinoUiTheme.StylePanel(box, CasinoUiTheme.Gold, marginH: 28, marginV: 22, bgAlpha: 0.98f);
        panel.AddChild(box);
        replaceBox = box;

        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 18);
        box.AddChild(col);

        replacePrompt = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        replacePrompt.AddThemeFontSizeOverride("font_size", 23);
        replacePrompt.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        replacePrompt.AddThemeColorOverride("font_color", CasinoUiTheme.GoldBright);
        CasinoUiTheme.ApplyOutline(replacePrompt, 4);
        col.AddChild(replacePrompt);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 16);
        col.AddChild(row);

        replaceSlot1Button = MakeReplaceButton(row, () => ConfirmReplace(0), UiTone.Cyan);
        replaceSlot2Button = MakeReplaceButton(row, () => ConfirmReplace(1), UiTone.Purple);
        discardWeaponButton = MakeReplaceButton(row, DiscardPending, UiTone.Slate);
        discardWeaponButton.Text = "DESCARTAR";
    }

    static Button MakeReplaceButton(Container parent, System.Action onPressed, UiTone tone)
    {
        var b = new Button
        {
            CustomMinimumSize = new Vector2(265f, 80f),
            FocusMode = Control.FocusModeEnum.None,
        };
        CasinoUiTheme.StyleButton(b, tone, fontSize: 19, minHeight: 80f);
        b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        AudioManager.Instance?.StopSlotSpin(); // o player é do autoload: sem isto o loop sobreviveria à cena
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (panel == null || !panel.Visible || !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled(); // impede o PauseMenu de abrir por cima durante giro/escolha
    }

    /// <summary>Sem estação (máquina antiga da arena/sandbox): custa 1 ficha.</summary>
    public void Open(LoungeStation fromStation = null)
    {
        var gm = GameManager.Instance;
        if (panel.Visible || WeaponPool == null || WeaponPool.Count == 0) return;
        if (fromStation != null ? !fromStation.CanInteract(gm.Chips) : gm.Chips <= 0) return;
        bool paid = fromStation != null ? fromStation.TryPay() : gm.TrySpendChip();
        if (!paid) return;
        gm.SaveLoungeCheckpoint(); // giro pago: o gasto fica salvo mesmo se fechar durante a animação

        gm.SetPaused(true);
        pendingWeapon = null;
        if (replaceBox != null) replaceBox.Visible = false;
        panel.Visible = true;
        Spin();
    }

    async void Spin()
    {
        SetButtons(false);
        resultText.Text = "Girando...";
        AudioManager.Instance?.StartSlotSpin();

        // Sorte (Tabela A) decide o tier ANTES da animação; os rolos só exibem o resultado.
        int tier = LuckTables.RollWeaponTier(MetaProgress.LuckLevel, RunState.Rng);
        reels = WeaponSlotRoll.BuildReels(new List<WeaponData>(WeaponPool), tier, RunState.Rng);

        for (float t = 0f; t < SpinDuration; t += SpinTick)
        {
            for (int i = 0; i < 3; i++) ShowReel(i, RandomWeapon());
            await ToSignal(GetTree().CreateTimer(SpinTick), SceneTreeTimer.SignalName.Timeout);
        }

        for (int i = 0; i < 3; i++) ShowReel(i, reels[i]);
        AudioManager.Instance?.StopSlotSpin();

        bool jackpot = SlotRules.IsJackpot(reels);
        resultText.Text = jackpot ? "JACKPOT!!! Escolha sua arma" : "Escolha uma arma ou recuse o giro";
        if (jackpot)
        {
            AudioManager.Instance?.PlayJackpot();
            JackpotFx();
        }
        else AudioManager.Instance?.PlaySlotWin();
        SetButtons(true);
        choosing = true;
    }

    void Choose(int index)
    {
        if (!choosing) return;
        choosing = false;
        SetButtons(false);

        var chosen = reels[index];
        int matches = SlotRules.CountMatches(reels, chosen);
        int levels = SlotRules.LevelsFor(matches);

        if (WeaponSystem.NeedsSlotReplacement(chosen))
        {
            ShowReplacementModal(chosen, matches, levels);
            return;
        }

        bool owned = WeaponSystem.Find(chosen) != null;
        WeaponSystem.AddOrUpgrade(chosen, levels);
        GameManager.Instance?.SaveLoungeCheckpoint();

        int now = WeaponSystem.Find(chosen).Level;
        string golden = now >= WeaponInstance.MaxLevel ? " (ARMA DOURADA!)" : "";
        resultText.Text = owned
            ? $"{chosen.WeaponName} x{matches}: +{levels} nível(is)! Agora Nv {now}{golden}"
            : $"{chosen.WeaponName} x{matches}: EQUIPADA no Slot {WeaponSystem.Weapons.Count} (Nv {now})!";
        CloseLater();
    }

    void ShowReplacementModal(WeaponData chosen, int matches, int levels)
    {
        pendingWeapon = chosen;
        pendingMatches = matches;
        pendingLevels = levels;

        var s1 = WeaponSystem.Weapons[0];
        var s2 = WeaponSystem.Weapons[1];
        replacePrompt.Text = $"2 SLOTS OCUPADOS!\n{chosen.WeaponName} x{matches} (Nv {levels})\nSubstituir Slot 1, Slot 2 ou Descartar?";
        replaceSlot1Button.Text = $"SUBSTITUIR SLOT 1\n{s1.Data.WeaponName} (Nv {s1.Level})";
        replaceSlot2Button.Text = $"SUBSTITUIR SLOT 2\n{s2.Data.WeaponName} (Nv {s2.Level})";
        replaceBox.Visible = true;
    }

    void ConfirmReplace(int slotIndex)
    {
        if (pendingWeapon == null) return;
        string oldName = slotIndex < WeaponSystem.Weapons.Count ? WeaponSystem.Weapons[slotIndex].Data.WeaponName : $"Slot {slotIndex + 1}";
        var w = pendingWeapon;
        int matches = pendingMatches;
        int levels = pendingLevels;
        pendingWeapon = null;
        replaceBox.Visible = false;

        WeaponSystem.ReplaceSlot(slotIndex, w, levels);
        GameManager.Instance?.SaveLoungeCheckpoint();
        resultText.Text = $"Slot {slotIndex + 1} ({oldName}) substituído por {w.WeaponName} x{matches} (Nv {levels})!";
        CloseLater();
    }

    void DiscardPending()
    {
        if (pendingWeapon == null) return;
        var w = pendingWeapon;
        pendingWeapon = null;
        replaceBox.Visible = false;
        resultText.Text = $"{w.WeaponName} descartada. Suas armas continuam as mesmas.";
        CloseLater();
    }

    void Decline()
    {
        if (!choosing) return;
        choosing = false;
        SetButtons(false);
        resultText.Text = "Giro recusado. Suas armas continuam as mesmas.";
        CloseLater();
    }

    async void CloseLater()
    {
        await ToSignal(GetTree().CreateTimer(CloseDelay), SceneTreeTimer.SignalName.Timeout);
        panel.Visible = false;
        GameManager.Instance.SetPaused(false);
    }

    /// <summary>Jackpot: clarão dourado e confete saindo dos 3 rolos.</summary>
    void JackpotFx()
    {
        GameFeel.Flash(this, GameFeel.Gold);
        GameFeel.Shake(10f, 0.4f);
        for (int i = 0; i < 3; i++)
            GameFeel.Burst(this, buttons[i].GetGlobalRect().GetCenter(), i == 1 ? GameFeel.Gold : GameFeel.Neon, 40, 520f, 1.1f, 16f);
        GameFeel.Burst(this, buttons[1].GetGlobalRect().GetCenter(), GameFeel.Cyan, 24, 620f, 1.0f, 14f);
    }

    WeaponData RandomWeapon() => WeaponPool[RunState.Rng.Next(WeaponPool.Count)];

    void ShowReel(int i, WeaponData w)
    {
        var tex = LoadTexture(WeaponFramePath(w));
        icons[i].Texture = tex;
        icons[i].Visible = tex != null;
        colors[i].Color = tex != null ? new Color(0.10f, 0.06f, 0.16f, 0.92f) : w.ProjectileColor;
        labels[i].AddThemeColorOverride("font_color", tex != null ? Colors.White : Colors.Black);
        labels[i].Text = w.WeaponName;
    }

    public static string WeaponFramePath(WeaponData w)
    {
        if (w == null) return "res://assets/molduras/armas/pistola.png";
        string key = (w.WeaponName + " " + w.ResourcePath).ToLowerInvariant();
        if (key.Contains("revolver") || key.Contains("revólver")) return "res://assets/molduras/armas/revolver.png";
        if (key.Contains("escopeta") || key.Contains("shotgun")) return "res://assets/molduras/armas/escopeta.png";
        if (key.Contains("metralhadora") || key.Contains("smg") || key.Contains("machine")) return "res://assets/molduras/armas/metralhadora.png";
        if (key.Contains("ak47") || key.Contains("ak-47")) return "res://assets/molduras/armas/ak47.png";
        if (key.Contains("m4")) return "res://assets/molduras/armas/m4.png";
        if (key.Contains("sniper")) return "res://assets/molduras/armas/sniper.png";
        if (key.Contains("rifle") || key.Contains("fuzil") || key.Contains("lancadados")) return "res://assets/molduras/armas/rifle.png";
        return "res://assets/molduras/armas/pistola.png";
    }

    Texture2D LoadTexture(string resPath)
    {
        if (string.IsNullOrEmpty(resPath)) return null;
        if (texCache.TryGetValue(resPath, out var cached)) return cached;
        var tex = ResourceLoader.Exists(resPath) ? GD.Load<Texture2D>(resPath) : null;
        if (tex == null)
        {
            string abs = ProjectSettings.GlobalizePath(resPath);
            if (System.IO.File.Exists(abs))
            {
                var img = new Image();
                if (img.Load(abs) == Error.Ok) tex = ImageTexture.CreateFromImage(img);
            }
        }
        texCache[resPath] = tex;
        return tex;
    }

    void SetButtons(bool on)
    {
        for (int i = 0; i < 3; i++)
        {
            buttons[i].Disabled = !on;
            colors[i].Modulate = new Color(1f, 1f, 1f, on ? 1f : 0.6f);
        }
        declineButton.Disabled = !on;
    }
}
