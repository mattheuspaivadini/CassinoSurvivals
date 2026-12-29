using System;
using System.Collections.Generic;

/// <summary>Catálogo fechado das 12 Passivas Únicas da Mesa de Roleta (PDF, seção 6), na ordem do documento.</summary>
public enum Passive
{
    CalibrePesado,
    EfeitoDomino,
    GeloNoCopo,
    MaoQuente,
    AllIn,
    SaqueRapido,
    VirarAMesa,
    BlefePerfeito,
    OpenBar,
    TrocoEmSangue,
    Critico777,
    SangueFrio,
}

/// <summary>Nomes, descrições e sorteio sem repetição das 12 Passivas Únicas (regras de combate em PassiveRules).</summary>
public static class PassiveCatalog
{
    public const int Count = 12;

    static readonly string[] Names =
    {
        "Calibre Pesado", "Efeito Dominó", "Gelo no Copo", "Mão Quente", "All-In", "Saque Rápido",
        "Virar a Mesa", "Blefe Perfeito", "Open Bar", "Troco em Sangue", "777 Crítico", "Sangue Frio",
    };

    static readonly string[] Descriptions =
    {
        "Todas as armas ganham +1 de perfuração (70% de dano no alvo extra)",
        "Inimigos abatidos explodem em área curta causando 25% da vida do alvo (escala por Ato)",
        "Projéteis aplicam -30% de velocidade (-15% em Bosses) por 1,5s",
        "Projéteis queimam: +25% do dano ao longo de 1,5s",
        "Balas aplicam empurrão leve (cooldown de 0,25s por inimigo)",
        "Arma guardada recarrega em 2s; +25% dano por 3s ao trocar (2s de recarga após o bônus)",
        "Ao sofrer dano: empurra inimigos ao redor, destrói projéteis próximos e dá +0,35s de invulnerabilidade",
        "A cada 7s, o dash ganha imunidade total e +15% de velocidade por 1,5s ao atravessar ataques",
        "Bebidas +50% eficientes, dobro de drops e +1 bebida aleatória ao entrar em nova fase",
        "Cura 4% a cada 20 abates e 4% por Dourado",
        "20% de chance de crítico (2x de dano)",
        "Menos HP, mais cadência (até +30%) e movimento (+25%); -15% dano recebido abaixo de 35% HP",
    };

    public static string Name(Passive p) => Names[(int)p];
    public static string Description(Passive p) => Descriptions[(int)p];

    public static int Remaining(IReadOnlyCollection<Passive> owned) => Count - owned.Count;

    /// <summary>Até <paramref name="count"/> passivas distintas, todas fora de <paramref name="owned"/>, com peso igual.</summary>
    public static List<Passive> Draw(IEnumerable<Passive> owned, int count, Random rng) =>
        DrawWeighted(owned, count, rng, weightResolver: null);

    /// <summary>
    /// Sorteia até <paramref name="count"/> passivas distintas fora de <paramref name="owned"/> sem reposição,
    /// aplicando <paramref name="weightResolver"/> (ex.: +25% para passivas que evoluem uma arma equipada).
    /// </summary>
    public static List<Passive> DrawWeighted(IEnumerable<Passive> owned, int count, Random rng, Func<Passive, float> weightResolver)
    {
        var have = new HashSet<Passive>(owned);
        var pool = new List<Passive>(Count);
        for (int i = 0; i < Count; i++)
            if (!have.Contains((Passive)i)) pool.Add((Passive)i);

        var result = new List<Passive>(count);
        while (result.Count < count && pool.Count > 0)
        {
            int chosenIndex;
            if (weightResolver == null)
            {
                chosenIndex = rng.Next(pool.Count);
            }
            else
            {
                double totalWeight = 0.0;
                for (int i = 0; i < pool.Count; i++)
                    totalWeight += Math.Max(0.001f, weightResolver(pool[i]));

                double roll = rng.NextDouble() * totalWeight;
                chosenIndex = pool.Count - 1;
                double acc = 0.0;
                for (int i = 0; i < pool.Count; i++)
                {
                    acc += Math.Max(0.001f, weightResolver(pool[i]));
                    if (roll < acc)
                    {
                        chosenIndex = i;
                        break;
                    }
                }
            }

            result.Add(pool[chosenIndex]);
            pool.RemoveAt(chosenIndex);
        }
        return result;
    }
}
