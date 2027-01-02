using Godot;
using static SandboxWidgets;

public sealed class SandboxPlayerTab : SandboxTab
{
    const float HpStepFraction = 0.20f;
    const float HitFraction = 0.10f;

    public override string Title => "JOGADOR";

    Label hpLabel, scoreLabel;

    protected override void Build(VBoxContainer page)
    {
        page.AddChild(MakeSectionHeader("VIDA E ESTADOS"));
        hpLabel = MakeLabel("", 13, CasinoUiTheme.TextPrimary);
        page.AddChild(hpLabel);
        var hpRow = AddRow(page);
        hpRow.AddChild(MakeButton("-20% HP", LoseHpStep, UiTone.Slate, 12));
        hpRow.AddChild(MakeButton("HP = 1", () => SetHp(1f), UiTone.Crimson, 12));
        hpRow.AddChild(MakeButton("LEVAR HIT", ForceHit, UiTone.Crimson, 12));
        var endRow = AddRow(page);
        endRow.AddChild(MakeButton("FORÇAR GAME OVER", () => GameManager.Instance?.GameOver(), UiTone.Crimson, 11));
        endRow.AddChild(MakeButton("FORÇAR VITÓRIA", () => GameManager.Instance?.Victory(), UiTone.Gold, 11));

        page.AddChild(MakeSectionHeader("PONTOS E MARCOS"));
        scoreLabel = MakeLabel("", 13, CasinoUiTheme.TextPrimary);
        page.AddChild(scoreLabel);
        var scoreRow = AddRow(page);
        scoreRow.AddChild(MakeButton("+1.000 pts", () => AddPoints(1000), UiTone.Cyan, 12));
        scoreRow.AddChild(MakeButton("+5.000 pts", () => AddPoints(5000), UiTone.Cyan, 12));
        page.AddChild(MakeButton("IR P/ PRÓXIMO MARCO (+1 FICHA)", GoToNextMilestone, UiTone.Gold, 12));

        page.AddChild(MakeSectionHeader("DROPS NO CHÃO"));
        var dropRow = AddRow(page);
        dropRow.AddChild(MakeButton("FICHA", () => SpawnDrop(DropType.Chip), UiTone.Gold, 12));
        dropRow.AddChild(MakeButton($"${DropManager.DollarsAmount}", () => SpawnDrop(DropType.Dollars), UiTone.Emerald, 12));
        var drinkDropRow = AddRow(page);
        foreach (DrinkType drink in System.Enum.GetValues(typeof(DrinkType)))
        {
            var captured = drink;
            drinkDropRow.AddChild(MakeButton(DrinkRules.Name(captured), () => SpawnDrop(DropType.Drink, captured), UiTone.Purple, 11));
        }

        page.AddChild(MakeSectionHeader("BEBIDAS"));
        page.AddChild(MakeButton("ENCHER INVENTÁRIO [Z/X/C]", FillDrinkInventory, UiTone.Emerald, 12));
        foreach (DrinkType drink in System.Enum.GetValues(typeof(DrinkType)))
        {
            var captured = drink;
            page.AddChild(MakeEntityButton($"Tomar Bebida de {DrinkRules.Name(captured)}", CasinoUiTheme.LoadTexture(DrinkIconPath(captured)), () =>
            {
                RunState.Consume(captured);
                SetStatus($"Bebida: {DrinkRules.Name(captured)}");
            }, UiTone.Purple, 26));
        }
    }

    public override void Tick()
    {
        var player = CurrentPlayer();
        hpLabel.Text = player == null
            ? "Sem jogador na sala"
            : $"HP: {player.CurrentHp:0}/{player.MaxHp:0} · Escudo: {RunState.ShieldCharges} · Imortalidade: {ReviveStatus()}";
        var gm = GameManager.Instance;
        if (gm == null) return;
        scoreLabel.Text = $"Pontos: {gm.Score} · Próximo marco: {GameManager.ScoreMilestoneAt(gm.ScoreMilestoneIndex)}";
    }

    static string ReviveStatus()
    {
        if (MetaProgress.ReviveChance <= 0f) return "não comprada";
        return RunState.ReviveUsed ? "usada" : "disponível";
    }

    static HBoxContainer AddRow(VBoxContainer page)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        page.AddChild(row);
        return row;
    }

    static string DrinkIconPath(DrinkType drink) => drink switch
    {
        DrinkType.Heal => "res://assets/molduras/bar/cura.png",
        DrinkType.Damage => "res://assets/molduras/bar/dano.png",
        _ => "res://assets/molduras/bar/velocidade.png",
    };

    static PlayerController CurrentPlayer()
    {
        var player = PlayerController.Instance;
        return player != null && GodotObject.IsInstanceValid(player) ? player : null;
    }

    void LoseHpStep()
    {
        var player = CurrentPlayer();
        if (player != null) SetHp(player.CurrentHp - player.MaxHp * HpStepFraction);
    }

    void SetHp(float hp)
    {
        var player = CurrentPlayer();
        if (player == null) return;
        player.DebugSetHp(hp);
        Tick();
        SetStatus($"HP: {player.CurrentHp:0}/{player.MaxHp:0}");
    }

    void ForceHit()
    {
        var player = CurrentPlayer();
        if (player == null) return;
        float before = player.CurrentHp;
        player.DebugForceHit(player.MaxHp * HitFraction);
        Tick();
        SetStatus($"Hit aplicado: HP {before:0} para {player.CurrentHp:0}");
    }

    void AddPoints(int points)
    {
        GameManager.Instance?.SandboxAddScore(points);
        Tick();
        SetStatus($"Pontos: {GameManager.Instance?.Score}");
    }

    void GoToNextMilestone()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        gm.SandboxAddScore(GameManager.ScoreMilestoneAt(gm.ScoreMilestoneIndex) - gm.Score);
        Tick();
        SetStatus($"Marco de {gm.Score} pts atingido. Fichas: {gm.Chips}");
    }

    void SpawnDrop(DropType type, DrinkType? drink = null)
    {
        var drops = DropManager.Instance;
        if (drops == null || !GodotObject.IsInstanceValid(drops))
        {
            SetStatus("Esta sala não aceita drops");
            return;
        }
        drops.Spawn(type, SandboxSpawnPoints.NearPlayer(), drink);
        SetStatus("Drop criado perto do jogador");
    }

    void FillDrinkInventory()
    {
        foreach (DrinkType drink in System.Enum.GetValues(typeof(DrinkType))) RunState.StoreDrink(drink);
        SetStatus("Inventário de bebidas cheio [Z/X/C]");
    }
}
