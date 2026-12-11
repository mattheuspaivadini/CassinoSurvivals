using System.Collections.Generic;
using Godot;

/// <summary>
/// Caminhos padrão e cache dos .tres de inimigos/bosses.
/// Manter referência forte aos templates carregados evita a corrida de GC do Godot 4 .NET
/// (SwapGCHandleForType) quando múltiplos GD.Load&lt;EnemyData&gt; ocorrem em sequência.
/// </summary>
public static class EnemyCatalog
{
    public const string RainhaPath = "res://resources/enemies/Rainha.tres";
    public const string ReiPath = "res://resources/enemies/ReiDePaus.tres";
    public const string TigrinhoPath = "res://resources/enemies/Tigrinho.tres";
    public const string MaquinaPath = "res://resources/enemies/MaquinaCacaNiquel.tres";

    static readonly Dictionary<string, EnemyData> cache = new Dictionary<string, EnemyData>();

    public static string PathFor(EnemyKind kind) => kind switch
    {
        EnemyKind.Ficha => "res://resources/enemies/CrupieVeloz.tres",
        EnemyKind.Fichona => "res://resources/enemies/Capanga.tres",
        EnemyKind.Champanhe => "res://resources/enemies/Garrafa.tres",
        EnemyKind.CartaEspadas => "res://resources/enemies/CartaEspadas.tres",
        EnemyKind.CartaOuros => "res://resources/enemies/CartaOuros.tres",
        EnemyKind.CartaPaus => "res://resources/enemies/CartaPaus.tres",
        EnemyKind.CartaCopas => "res://resources/enemies/CartaCopas.tres",
        _ => null,
    };

    public static string BossPath(BossKind boss) => boss switch
    {
        BossKind.Rainha => RainhaPath,
        BossKind.Rei => ReiPath,
        BossKind.MaquinaCacaNiquel => MaquinaPath,
        _ => TigrinhoPath,
    };

    public static EnemyData Load(EnemyKind kind) => LoadCached(PathFor(kind));

    public static EnemyData LoadBoss(BossKind boss) => LoadCached(BossPath(boss));

    static EnemyData LoadCached(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (cache.TryGetValue(path, out var cached) && GodotObject.IsInstanceValid(cached))
            return cached;
        if (!ResourceLoader.Exists(path)) return null;
        var data = GD.Load<EnemyData>(path);
        if (data != null) cache[path] = data;
        return data;
    }

    /// <summary>Libera o cache ao encerrar o jogo para evitar vazamento de Resources na saída.</summary>
    public static void ClearCache() => cache.Clear();
}
