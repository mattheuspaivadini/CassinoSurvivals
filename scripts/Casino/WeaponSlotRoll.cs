using System;
using System.Collections.Generic;

/// <summary>Monta os 3 rolos do Caça-níquel de Armas a partir do tier já sorteado (Tabela A).</summary>
public static class WeaponSlotRoll
{
    /// <summary>
    /// Tier 1: 3 armas diferentes. Tier 2: 1 arma em 2 slots aleatórios + 1 diferente no restante.
    /// Tier 3: a mesma arma nos 3 slots. Pool menor que o tier pede cai para o tier possível.
    /// Quando <paramref name="weights"/> é informado, cada índice é sorteado proporcionalmente ao seu peso.
    /// </summary>
    public static T[] BuildReels<T>(IReadOnlyList<T> pool, int tier, Random rng, IReadOnlyList<float> weights = null)
    {
        if (pool == null || pool.Count == 0) throw new ArgumentException("pool vazio");
        var reels = new T[3];
        int a = PickWeightedIndex(pool.Count, weights, rng);

        if (tier >= 3 || pool.Count == 1)
        {
            reels[0] = reels[1] = reels[2] = pool[a];
            return reels;
        }

        int b = PickWeightedIndex(pool.Count, weights, rng, a);
        if (tier == 2 || pool.Count == 2)
        {
            int odd = rng.Next(3);
            for (int i = 0; i < 3; i++) reels[i] = i == odd ? pool[b] : pool[a];
            return reels;
        }

        int c = PickWeightedIndex(pool.Count, weights, rng, a, b);
        reels[0] = pool[a];
        reels[1] = pool[b];
        reels[2] = pool[c];
        return reels;
    }

    static int PickWeightedIndex(int count, IReadOnlyList<float> weights, Random rng, int excludeA = -1, int excludeB = -1)
    {
        if (weights == null || weights.Count != count)
        {
            int n;
            do n = rng.Next(count); while (n == excludeA || n == excludeB);
            return n;
        }

        float total = 0f;
        for (int i = 0; i < count; i++)
        {
            if (i == excludeA || i == excludeB) continue;
            total += Math.Max(0f, weights[i]);
        }
        if (total <= 0f)
        {
            int n;
            do n = rng.Next(count); while (n == excludeA || n == excludeB);
            return n;
        }

        double roll = rng.NextDouble() * total;
        float acc = 0f;
        int lastValid = -1;
        for (int i = 0; i < count; i++)
        {
            if (i == excludeA || i == excludeB) continue;
            lastValid = i;
            acc += Math.Max(0f, weights[i]);
            if (roll <= acc) return i;
        }
        return lastValid;
    }
}
