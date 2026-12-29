using System;
using Godot;

/// <summary>Estado de runtime de uma arma equipada: nível, evolução, munição e timers.</summary>
public class WeaponInstance
{
    public readonly WeaponData Data;
    public readonly string ColorHex; // cache para o HUD não alocar a cada refresh
    public readonly int SlotIndex;

    /// <summary>PDF, seção 4: nível máximo por arma.</summary>
    public const int MaxLevel = 10;

    public int Level { get; private set; }
    public WeaponEvolutionId Evolution { get; private set; }
    public bool IsEvolved => Evolution != WeaponEvolutionId.None;
    public string DisplayName => IsEvolved ? WeaponEvolutionCatalog.GetName(Evolution) : Data.WeaponName;
    public int M4BurnHitCounter { get; private set; }
    public int Ammo { get; private set; }
    public bool IsGolden => Level >= MaxLevel;
    public bool IsReloading => reloadTimer > 0f;
    public float ReloadDuration => reloadDuration;
    public float ReloadProgress => IsReloading ? 1f - reloadTimer / reloadDuration : 1f;
    public float FireCooldownRemaining => Mathf.Max(0f, fireTimer);
    /// <summary>True quando a arma não está recarregando e tem espaço no pente para recarga manual (#59).</summary>
    public bool CanManualReload => !IsReloading && Ammo < MagazineSize;
    public bool HasQuickDrawBuff => quickDrawBuffTimer > 0f;
    /// <summary>Pente com o bônus de "Balas no Pente" do Caça-níquel de Melhorias.</summary>
    public int MagazineSize
    {
        get
        {
            if (Data.Behavior == WeaponData.WeaponBehavior.ExplosiveLob)
            {
                // Bomba de Pavio: +1 carga a cada +25% acumulados de Balas no Pente, teto de 3 cargas.
                float magBonus = RunState.WeaponMagazineMultiplier(SlotIndex) - 1f;
                return Mathf.Clamp(1 + Mathf.FloorToInt(magBonus / 0.25f), 1, 3);
            }
            if (Data.Behavior == WeaponData.WeaponBehavior.Boomerang)
                return 1; // Bolsa VIP: sempre 1 bolsa em voo por vez (Balas no Pente converte-se em +10% vel/alcance).
            return Mathf.CeilToInt(Data.Magazine(Level) * RunState.WeaponMagazineMultiplier(SlotIndex) - 0.0001f);
        }
    }

    /// <summary>Bolsa VIP (Boomerang): converte melhorias de "Balas no Pente" em +10% de velocidade de voo e alcance.</summary>
    public float BoomerangSpeedRangeMultiplier()
    {
        if (Data.Behavior != WeaponData.WeaponBehavior.Boomerang) return 1f;
        int virtualMag = Mathf.CeilToInt(Data.Magazine(Level) * RunState.WeaponMagazineMultiplier(SlotIndex) - 0.0001f);
        int extraSteps = Mathf.Max(0, virtualMag - Data.BaseMagazine);
        float stepBonus = extraSteps * Data.BoomerangBonusPerMagazine;
        float directBonus = Mathf.Max(0f, RunState.WeaponMagazineMultiplier(SlotIndex) - 1f);
        return 1f + Mathf.Max(stepBonus, directBonus);
    }

    float fireTimer, reloadTimer, reloadDuration = 1f, holsterTimer, quickDrawBuffTimer;

    public WeaponInstance(WeaponData data, int level, int slotIndex = 0, WeaponEvolutionId evolution = WeaponEvolutionId.None)
    {
        Data = data;
        ColorHex = data.ProjectileColor.ToHtml(false);
        SlotIndex = Mathf.Max(0, slotIndex);
        Level = Mathf.Clamp(level, 1, MaxLevel);
        Evolution = WeaponEvolutionCatalog.Sanitize((int)evolution);
        Ammo = MagazineSize;
    }

    /// <summary>Tempo de recarga efetivo da instância, incluindo -15% das Pistolas Gêmeas.</summary>
    public float EffectiveReloadTime()
    {
        float time = Data.ReloadTime(Level) * RunState.WeaponReloadMultiplier(SlotIndex);
        if (Evolution == WeaponEvolutionId.PistolasGemeas)
            time = Mathf.Max(0.15f, time * WeaponEvolutionCatalog.TwinPistolsReloadMultiplier);
        return time;
    }

    /// <summary>Tenta evoluir automaticamente quando Nv 5+ e passiva correspondente estiverem satisfeitos.</summary>
    public bool TryAutoEvolve(Func<Passive, bool> hasPassive)
    {
        if (!WeaponEvolutionCatalog.CanEvolve(Data, Level, Evolution, hasPassive, out var evolvedId))
            return false;
        Evolution = evolvedId;
        M4BurnHitCounter = 0;
        return true;
    }

    /// <summary>Ativa diretamente uma evolução na instância (uso do Modo Sandbox / restauração).</summary>
    public bool ForceEvolve(WeaponEvolutionId id)
    {
        id = WeaponEvolutionCatalog.Sanitize((int)id);
        if (id == WeaponEvolutionId.None || Evolution == id) return false;
        Evolution = id;
        M4BurnHitCounter = 0;
        return true;
    }

    /// <summary>Rajada de Fogo: contabiliza acerto em alvo em chamas e retorna true exatamente a cada 4º acerto.</summary>
    public bool RegisterM4BurnHit()
    {
        if (Evolution != WeaponEvolutionId.RajadaDeFogo) return false;
        M4BurnHitCounter++;
        if (M4BurnHitCounter < WeaponEvolutionCatalog.M4IncendiaryHitsRequired) return false;
        M4BurnHitCounter = 0;
        return true;
    }

    /// <summary>Sobe níveis e recarrega o pente na hora (recompensa do caça-níquel).</summary>
    public void AddLevels(int levels)
    {
        Level = Mathf.Min(MaxLevel, Level + levels);
        Ammo = MagazineSize;
        reloadTimer = 0f;
        holsterTimer = 0f;
    }

    /// <summary>Inicia recarga manual (tecla R) se o pente não estiver cheio nem já recarregando.</summary>
    public bool TryManualReload()
    {
        if (!CanManualReload) return false;
        reloadTimer = reloadDuration = EffectiveReloadTime();
        holsterTimer = 0f;
        return true;
    }

    public void ResetHolsterTimer() => holsterTimer = 0f;

    public void ActivateQuickDrawBuff() => quickDrawBuffTimer = PassiveRules.QuickDrawBuffDuration;

    /// <summary>
    /// Saque Rápido (passiva #6): arma no slot inativo recarrega automaticamente após 2s fora da mão.
    /// Retorna true no frame em que completa a recarga no coldre.
    /// </summary>
    public bool TickInactive(float dt, bool quickDrawActive)
    {
        if (!quickDrawActive || (!IsReloading && Ammo >= MagazineSize))
        {
            holsterTimer = 0f;
            return false;
        }

        holsterTimer += dt;
        if (holsterTimer < PassiveRules.QuickDrawDelay) return false;

        Ammo = MagazineSize;
        reloadTimer = 0f;
        holsterTimer = 0f;
        return true;
    }

    /// <summary>Avança timers. Retorna true se deve disparar neste frame.</summary>
    public bool Tick(float dt, bool hasTarget)
    {
        holsterTimer = 0f;
        if (quickDrawBuffTimer > 0f) quickDrawBuffTimer = Mathf.Max(0f, quickDrawBuffTimer - dt);
        if (reloadTimer > 0f)
        {
            reloadTimer -= dt;
            if (reloadTimer <= 0f) Ammo = MagazineSize;
            return false;
        }

        if (fireTimer > 0f) fireTimer -= dt;
        if (!hasTarget || fireTimer > 0f || Ammo <= 0) return false;

        if (Data.Behavior == WeaponData.WeaponBehavior.Boomerang)
        {
            // Bolsa VIP: cooldown mínimo fixo de 1,05s (Data.FireInterval) mesmo em Nv 5+ ou com Bebida de Velocidade.
            fireTimer = Data.FireInterval;
            return true;
        }

        fireTimer = Data.FireIntervalAt(Level) / RunState.FireRateMultiplier; // Marco Nv 5 + Bebida de Velocidade
        Ammo--;
        if (Ammo <= 0) reloadTimer = reloadDuration = EffectiveReloadTime();
        return true;
    }
}
