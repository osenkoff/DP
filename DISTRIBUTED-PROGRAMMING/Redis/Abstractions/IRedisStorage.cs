using System.Collections.Generic;

namespace Valuator.Redis.Abstractions;

public interface IRedisStorage
{
    /// <summary>Записать соответствие id текста → ShardKey только в DB_MAIN.</summary>
    void SetShardMap(string textId, string shardKey);

    void Store(string key, string value, bool suppressLookupLog = false);

    /// <param name="requireShardMap">
    /// Если false (например, при сканировании для similarity), при отсутствии карты в DB_MAIN возвращается null вместо исключения (устаревшие или «осиротевшие» ключи).
    /// </param>
    string? Load(string key, bool suppressLookupLog = false, bool requireShardMap = true);

    List<string> GetKeys();
}
