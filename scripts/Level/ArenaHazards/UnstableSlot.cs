using System.Collections.Generic;
using Godot;

/// <summary>
/// Caça-Níquel Instável (Ato 1, #117): máquina sólida do grupo "solid" (Colisão Única) que explode após
/// sofrer 40 de dano do jogador, causando 120 de dano aos inimigos num raio de 3.2u. Uso único por fase:
/// ao explodir, sai da lista de sólidos da Arena (UnregisterSolid) e libera a passagem na grade/flow field.
/// Criado em tempo de execução pelo ArenaHazardSpawner a partir dos marcadores UnstableSlot_* (#109).
/// </summary>
public partial class UnstableSlot : StaticBody2D
{
    /// <summary>Dano acumulado que detona a máquina (spec #117).</summary>
    public const int MaxHp = 40;
    /// <summary>Dano causado aos inimigos na explosão (spec #117).</summary>
    public const float ExplosionDamage = 120f;
    /// <summary>Raio da explosão: 3.2u = 192px (spec #117).</summary>
    public const float ExplosionRadiusUnits = 3.2f;
    public const float ExplosionRadiusPx = ExplosionRadiusUnits * Units.Px;
    /// <summary>Raio de acerto dos projéteis contra a máquina (placeholder até a arte final do #124).</summary>
    public const float HitRadiusPx = 40f;
    /// <summary>Caixa de colisão da máquina (placeholder até a arte final do #124).</summary>
    public static readonly Vector2 ShapeSize = new Vector2(64f, 72f);

    /// <summary>Todos os slots vivos na fase: projéteis consultam para aplicar dano (#117).</summary>
    public static readonly List<UnstableSlot> ActiveSlots = new List<UnstableSlot>();

    int hp;
    bool exploded;

    /// <summary>True depois da explosão de uso único (projetéis param de consultar este slot).</summary>
    public bool IsExploded => exploded;

    public override void _ExitTree() => ActiveSlots.Remove(this);

    /// <summary>Chamar depois de AddChild: posiciona, cria a colisão e registra no grupo "solid".</summary>
    public void Setup(Vector2 pos)
    {
        GlobalPosition = pos;
        hp = MaxHp;
        exploded = false;

        var shape = new CollisionShape2D { Shape = new RectangleShape2D { Size = ShapeSize } };
        AddChild(shape);
        AddToGroup("solid");
        if (!ActiveSlots.Contains(this)) ActiveSlots.Add(this);
    }

    /// <summary>Dano do jogador acumula; ao esgotar o HP a máquina explode (uso único por fase).</summary>
    public void TakeDamage(float amount)
    {
        if (exploded || amount <= 0f) return;
        hp -= Mathf.CeilToInt(amount);
        if (hp <= 0) Explode();
    }

    void Explode()
    {
        if (exploded) return;
        exploded = true;

        GameFeel.PulseRing(this, GlobalPosition, ExplosionRadiusPx, new Color(1f, 0.55f, 0.16f), 0.24f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.82f, 0.25f), 22, 300f);
        GameFeel.Shake(10f, 0.3f);
        AudioManager.Instance?.PlayExplosion();

        // Snapshot evita alterar a lista ativa do spawner durante a iteração (padrão do repo).
        var spawner = EnemySpawner.Instance;
        if (spawner != null)
        {
            var victims = new List<Enemy>(8);
            foreach (var other in spawner.Active)
            {
                if (other == null || !IsInstanceValid(other) || other.IsDead) continue;
                float reach = ExplosionRadiusPx + other.Radius;
                if ((other.GlobalPosition - GlobalPosition).LengthSquared() <= reach * reach) victims.Add(other);
            }
            for (int i = 0; i < victims.Count; i++)
            {
                var v = victims[i];
                if (IsInstanceValid(v) && !v.IsDead) v.TakeDamage(ExplosionDamage);
            }
        }

        // Uso único: remove da colisão e abre caminho na grade de navegação.
        Arena.Instance?.UnregisterSolid(new Rect2(GlobalPosition - ShapeSize / 2f, ShapeSize));
        QueueFree();
    }
}
