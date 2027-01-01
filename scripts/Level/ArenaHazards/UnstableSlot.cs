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
        QueueRedraw(); // desenha o placeholder imediatamente
    }

    /// <summary>Dano do jogador acumula; ao esgotar o HP a máquina explode (uso único por fase).</summary>
    public void TakeDamage(float amount)
    {
        if (exploded || amount <= 0f) return;
        bool wasCritical = hp <= MaxHp / 4;
        hp -= Mathf.CeilToInt(amount);
        QueueRedraw(); // feedback visual de dano (barra de HP / flash crítico)
        if (hp <= 0) Explode();
        else if (!wasCritical && hp <= MaxHp / 4) AudioManager.Instance?.PlayUnstableSlotAlert();
    }

    /// <summary>
    /// Placeholder visual da máquina (até a arte final do #124): corpo alinhado à colisão (ShapeSize),
    /// display central de caça-níquel, barra de HP acima quando danificada e flash crítico com HP baixo.
    /// Some junto ao QueueFree() da explosão (uso único por fase).
    /// </summary>
    public override void _Draw()
    {
        if (exploded) return;

        // Corpo da máquina: retângulo alinhado à colisão física (64×72).
        var body = new Rect2(-ShapeSize / 2f, ShapeSize);
        DrawRect(body, new Color(0.28f, 0.28f, 0.34f, 1f));
        DrawRect(body, new Color(0.75f, 0.75f, 0.85f, 1f), false); // borda

        // Display central do caça-níquel (detalhe visual de máquina).
        var display = new Rect2(-ShapeSize.X / 2f + 8f, -10f, ShapeSize.X - 16f, 20f);
        DrawRect(display, new Color(0.1f, 0.1f, 0.15f, 1f));
        DrawRect(display, new Color(0.4f, 0.4f, 0.5f, 1f), false);
        DrawCircle(Vector2.Zero, 5f, new Color(1f, 0.8f, 0.2f, 1f)); // lâmpada

        // Barra de HP acima da máquina: visível apenas quando danificada.
        if (hp < MaxHp)
        {
            float hpFraction = Mathf.Clamp((float)hp / MaxHp, 0f, 1f);
            var barBg = new Rect2(-ShapeSize.X / 2f - 4f, -ShapeSize.Y / 2f - 12f, ShapeSize.X + 8f, 6f);
            DrawRect(barBg, new Color(0.15f, 0.15f, 0.15f, 1f));
            var barFill = new Rect2(-ShapeSize.X / 2f - 4f, -ShapeSize.Y / 2f - 12f, (ShapeSize.X + 8f) * hpFraction, 6f);
            DrawRect(barFill, hpFraction > 0.5f ? new Color(0.4f, 1f, 0.4f, 1f) : new Color(1f, 0.4f, 0.4f, 1f));
        }

        // Flash crítico: halo vermelho translúcido quando o HP chega ao quarto (≤ 25%).
        if (hp <= MaxHp / 4)
            DrawCircle(Vector2.Zero, ShapeSize.X / 2f + 6f, new Color(1f, 0.3f, 0.3f, 0.45f));
    }

    void Explode()
    {
        if (exploded) return;
        exploded = true;

        GameFeel.PulseRing(this, GlobalPosition, ExplosionRadiusPx, new Color(1f, 0.55f, 0.16f), 0.24f);
        GameFeel.WorldBurst(this, GlobalPosition, new Color(1f, 0.82f, 0.25f), 22, 300f);
        GameFeel.Shake(10f, 0.3f);
        AudioManager.Instance?.PlayUnstableSlotExplosion();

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
                if (IsInstanceValid(v) && !v.IsDead) v.TakeDamage(ExplosionDamage, source: EnemyDamageSource.PassiveOrHazard);
            }
        }

        // Uso único: remove da colisão e abre caminho na grade de navegação.
        Arena.Instance?.UnregisterSolid(new Rect2(GlobalPosition - ShapeSize / 2f, ShapeSize));
        QueueFree();
    }

    /// <summary>Aplica dano a Caça-Níqueis Instáveis alcançados por explosão/impacto em área (Bomba, Mina, Molotov).</summary>
    public static void DamageInRadius(Vector2 center, float radiusPx, float damage)
    {
        if (damage <= 0f || ActiveSlots.Count == 0) return;
        var snapshot = new List<UnstableSlot>(ActiveSlots);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var slot = snapshot[i];
            if (slot == null || !IsInstanceValid(slot) || slot.IsExploded) continue;
            float reach = Mathf.Max(0f, radiusPx) + HitRadiusPx;
            if ((slot.GlobalPosition - center).LengthSquared() <= reach * reach)
                slot.TakeDamage(damage);
        }
    }

    /// <summary>Aplica dano a Caça-Níqueis Instáveis dentro de um cone frontal (Cassetete Tático, Cano Duplo).</summary>
    public static void DamageInCone(Vector2 origin, Vector2 dir, float rangePx, float halfAngleRad, float damage)
    {
        if (damage <= 0f || ActiveSlots.Count == 0) return;
        var snapshot = new List<UnstableSlot>(ActiveSlots);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var slot = snapshot[i];
            if (slot == null || !IsInstanceValid(slot) || slot.IsExploded) continue;
            Vector2 delta = slot.GlobalPosition - origin;
            float dist = delta.Length();
            if (dist > rangePx + HitRadiusPx) continue;
            if (dist > HitRadiusPx)
            {
                float forward = delta.Dot(dir);
                float angle = Mathf.Acos(Mathf.Clamp(forward / dist, -1f, 1f));
                float angularTol = Mathf.Asin(Mathf.Clamp(HitRadiusPx / dist, 0f, 1f));
                if (angle > halfAngleRad + angularTol) continue;
            }
            slot.TakeDamage(damage);
        }
    }

    /// <summary>Aplica dano a Caça-Níqueis Instáveis atingidos ao longo de um segmento (Mira Laser).</summary>
    public static void DamageOnSegment(Vector2 from, Vector2 to, float halfWidthPx, float damage)
    {
        if (damage <= 0f || ActiveSlots.Count == 0 || (to - from).LengthSquared() <= 1f) return;
        var snapshot = new List<UnstableSlot>(ActiveSlots);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var slot = snapshot[i];
            if (slot == null || !IsInstanceValid(slot) || slot.IsExploded) continue;
            float reach = Mathf.Max(0f, halfWidthPx) + HitRadiusPx;
            Vector2 closest = Geometry2D.GetClosestPointToSegment(slot.GlobalPosition, from, to);
            if ((slot.GlobalPosition - closest).LengthSquared() <= reach * reach)
                slot.TakeDamage(damage);
        }
    }
}
