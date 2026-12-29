using Godot;

/// <summary>Definição de um personagem jogável: id, nome, spritesheets compatíveis com <see cref="PlayerController"/>,
/// arma inicial e metadados de passiva/desbloqueio (issue #126). Os níveis de passiva (Nv 1–5) e a economia
/// da loja de personagens ficam para #127/#128; este recurso apenas expõe os metadados para a UI de seleção.</summary>
[GlobalClass]
public partial class CharacterData : Resource
{
    [Export] public string Id { get; set; } = "dicehead";
    [Export] public string DisplayName { get; set; } = "Dicehead";
    [Export] public string Title { get; set; } = "O Profissional";

    [ExportGroup("Spritesheets (PlayerController)")]
    [Export] public Texture2D IdleSheet { get; set; }
    [Export] public Texture2D WalkSheet { get; set; }
    [Export] public Texture2D RollSheet { get; set; }
    [Export] public Texture2D Portrait { get; set; }

    [ExportGroup("Run")]
    /// <summary>Caminho da .tres da arma inicial; validado contra WeaponSystem.OfficialWeaponPaths.</summary>
    [Export] public string StarterWeaponPath { get; set; } = string.Empty;

    [ExportGroup("Passiva / Desbloqueio")]
    [Export] public string PassiveName { get; set; } = string.Empty;
    [Export] public string PassiveSummary { get; set; } = string.Empty;
    [Export] public int UnlockCostDollars { get; set; } = 0;
    [Export] public string UnlockAchievementId { get; set; } = string.Empty;
    [Export] public bool IsStarter { get; set; } = false;

    /// <summary>Personagem disponível para seleção na tela inicial. Gancho para #128: consultar MetaProgress/loja.</summary>
    public bool IsUnlocked => IsStarter;
}
