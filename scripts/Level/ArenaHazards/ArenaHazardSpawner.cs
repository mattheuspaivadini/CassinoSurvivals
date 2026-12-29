using Godot;

/// <summary>
/// Instancia os Hazards interativos dos 3 Atos (#117) a partir dos marcadores `Marker2D` posicionados
/// na auditoria de Colisão Única (#109): `UnstableSlot_*` (Ato 1 — Caça-Níqueis Instáveis),
/// `RouletteZone_*` (Ato 2 — Zonas de Roleta) e `VipSpotlight_*` (Ato 3 — Holofotes VIP).
/// Anexado ao nó `Hazards` de cada arena normal; roda antes do `_Ready` da Arena (filhos primeiro),
/// então os slots já estão no grupo "solid" quando a Arena monta a grade de navegação.
/// </summary>
public partial class ArenaHazardSpawner : Node2D
{
    public override void _Ready()
    {
        foreach (var child in GetChildren())
        {
            if (child is not Marker2D marker) continue;
            string name = marker.Name.ToString();
            Vector2 pos = marker.GlobalPosition;

            // Despacho pelo prefixo do nome do marcador (#109).
            if (name.StartsWith("UnstableSlot_")) Spawn(new UnstableSlot(), pos);
            else if (name.StartsWith("RouletteZone_")) Spawn(new RouletteZone(), pos);
            else if (name.StartsWith("VipSpotlight_")) Spawn(new VipSpotlight(), pos);
        }
    }

    void Spawn(Node2D hazard, Vector2 pos)
    {
        AddChild(hazard); // entra na árvore antes do Setup (padrão do repo)
        switch (hazard)
        {
            case UnstableSlot slot: slot.Setup(pos); break;
            case RouletteZone zone: zone.Setup(pos); break;
            case VipSpotlight spotlight: spotlight.Setup(pos); break;
        }
    }
}
