using System.Collections.Generic;
using System.Text.Json;
using StackExchange.Redis;
using Valuator.Redis.Abstractions;
using Valuator.Redis.Configuration;
using Valuator.Redis.Domain;

namespace Valuator.Redis.Storage;

/// <summary>
/// DB_MAIN — только карта сегментов (id → ShardKey). Остальные ключи — на региональных Redis.
/// </summary>
public sealed class ShardedRedisStorage : IRedisStorage, IDisposable
{
    private static readonly JsonSerializerOptions UserJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IConnectionMultiplexer _main;
    private readonly IReadOnlyDictionary<string, IConnectionMultiplexer> _shardsByRegion;
    private readonly bool _coalesceLookupLogsWhileRankPending;

    public ShardedRedisStorage(bool coalesceLookupLogsWhileRankPending = false)
    {
        _coalesceLookupLogsWhileRankPending = coalesceLookupLogsWhileRankPending;

        var mainVar = Environment.GetEnvironmentVariable("DB_MAIN")
                      ?? throw new InvalidOperationException("Environment variable DB_MAIN is required (host:port).");
        _main = ConnectionMultiplexer.Connect(RedisEndpoint.ToConfigurationOptions(mainVar));

        _shardsByRegion = new Dictionary<string, IConnectionMultiplexer>(StringComparer.OrdinalIgnoreCase)
        {
            [ShardRegions.Ru] = ConnectShard("DB_RU"),
            [ShardRegions.Eu] = ConnectShard("DB_EU"),
            [ShardRegions.Asia] = ConnectShard("DB_ASIA"),
        };
    }

    private static IConnectionMultiplexer ConnectShard(string envName)
    {
        var v = Environment.GetEnvironmentVariable(envName)
                ?? throw new InvalidOperationException($"Environment variable {envName} is required (host:port).");
        return ConnectionMultiplexer.Connect(RedisEndpoint.ToConfigurationOptions(v));
    }

    public void SetShardMap(string textId, string shardKey)
    {
        if (string.IsNullOrWhiteSpace(textId))
            throw new ArgumentException("Text id is required.", nameof(textId));
        if (!_shardsByRegion.ContainsKey(shardKey))
            throw new ArgumentOutOfRangeException(nameof(shardKey), shardKey, "Unknown shard region.");

        _main.GetDatabase().StringSet(textId, shardKey);
    }

    public void Store(string key, string value, bool suppressLookupLog = false)
    {
        var textId = TryGetTextId(key);
        if (textId == null)
            throw new InvalidOperationException($"Key must be TEXT-, SIMILARITY- or RANK- prefixed with id: {key}");

        var shardKey = GetShardKeyFromMain(textId);
        EmitLookup(textId, shardKey, rankLoaded: null, suppressLookupLog);

        var db = _shardsByRegion[shardKey].GetDatabase();
        db.StringSet(key, value);
    }

    public string? Load(string key, bool suppressLookupLog = false, bool requireShardMap = true)
    {
        var textId = TryGetTextId(key);
        if (textId == null)
            throw new InvalidOperationException($"Key must be TEXT-, SIMILARITY- or RANK- prefixed with id: {key}");

        if (requireShardMap)
        {
            var shardKey = GetShardKeyFromMain(textId);
            return LoadOnShard(key, textId, shardKey, suppressLookupLog);
        }

        if (!TryGetShardKeyFromMain(textId, out var shardKeyOrNull) || shardKeyOrNull == null)
            return null;

        return LoadOnShard(key, textId, shardKeyOrNull, suppressLookupLog);
    }

    private string? LoadOnShard(string key, string textId, string shardKey, bool suppressLookupLog)
    {
        var db = _shardsByRegion[shardKey].GetDatabase();
        var raw = db.StringGet(key);

        var rankLoaded = key.StartsWith("RANK-", StringComparison.Ordinal) && !raw.IsNullOrEmpty
            ? true
            : (bool?)null;

        EmitLookup(textId, shardKey, rankLoaded, suppressLookupLog);

        if (rankLoaded == true && _coalesceLookupLogsWhileRankPending)
            LookupLogCoordinator.OnRankAvailable(textId);

        return raw.IsNull ? null : raw.ToString();
    }

    /// <summary>Карта в MAIN есть и сегмент известен.</summary>
    private bool TryGetShardKeyFromMain(string textId, out string? shardKey)
    {
        shardKey = null;
        var v = _main.GetDatabase().StringGet(textId);
        if (v.IsNullOrEmpty)
            return false;

        var sk = (string)v!;
        if (!_shardsByRegion.ContainsKey(sk))
            return false;

        shardKey = sk;
        return true;
    }

    public void SetTextAuthor(string textId, string userId) =>
        _main.GetDatabase().StringSet($"AUTHOR:{textId}", userId);

    public string? GetTextAuthor(string textId)
    {
        if (string.IsNullOrWhiteSpace(textId))
            return null;

        var v = _main.GetDatabase().StringGet($"AUTHOR:{textId}");
        return v.IsNullOrEmpty ? null : (string)v!;
    }

    public bool TryRegisterUser(string login, string passwordHash, out string userId)
    {
        userId = "";
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(passwordHash))
            return false;

        var normalizedLogin = login.Trim();
        var db = _main.GetDatabase();
        userId = Guid.NewGuid().ToString();

        if (!db.StringSet($"USERLOGIN:{normalizedLogin}", userId, when: When.NotExists))
            return false;

        var user = new StoredUser
        {
            Id = userId,
            Login = normalizedLogin,
            PasswordHash = passwordHash
        };

        db.StringSet($"USER:{userId}", JsonSerializer.Serialize(user, UserJsonOptions));
        return true;
    }

    public bool TryGetUserByLogin(string login, out StoredUser? user)
    {
        user = null;
        if (string.IsNullOrWhiteSpace(login))
            return false;

        var db = _main.GetDatabase();
        var userId = db.StringGet($"USERLOGIN:{login.Trim()}");
        if (userId.IsNullOrEmpty)
            return false;

        var raw = db.StringGet($"USER:{(string)userId!}");
        if (raw.IsNullOrEmpty)
            return false;

        user = JsonSerializer.Deserialize<StoredUser>((string)raw!, UserJsonOptions);
        return user != null;
    }

    public List<string> GetKeys()
    {
        var result = new List<string>();
        foreach (var mux in _shardsByRegion.Values)
        {
            var endpoints = mux.GetEndPoints();
            foreach (var ep in endpoints)
            {
                var server = mux.GetServer(ep);
                foreach (var key in server.Keys(pattern: "TEXT-*"))
                    result.Add(key!);
            }
        }

        return result;
    }

    private string GetShardKeyFromMain(string textId)
    {
        if (TryGetShardKeyFromMain(textId, out var sk) && sk != null)
            return sk;

        var v = _main.GetDatabase().StringGet(textId);
        if (v.IsNullOrEmpty)
            throw new InvalidOperationException($"Shard map entry not found for text id: {textId}");

        throw new InvalidOperationException($"Unknown shard key in main DB for {textId}: {(string)v!}");
    }

    private void EmitLookup(string textId, string shardKey, bool? rankLoaded, bool suppressLookupLog)
    {
        if (suppressLookupLog)
            return;

        if (_coalesceLookupLogsWhileRankPending)
        {
            if (rankLoaded == true)
                return;

            if (!LookupLogCoordinator.TryConsumeFirstLookupSlot(textId))
                return;
        }

        Console.WriteLine($"LOOKUP: {textId}, {shardKey}");
    }

    private static string? TryGetTextId(string key)
    {
        if (key.StartsWith("TEXT-", StringComparison.Ordinal))
            return key["TEXT-".Length..];

        if (key.StartsWith("RANK-", StringComparison.Ordinal))
            return key["RANK-".Length..];

        if (key.StartsWith("SIMILARITY-", StringComparison.Ordinal))
            return key["SIMILARITY-".Length..];

        return null;
    }

    public void Dispose()
    {
        _main.Dispose();
        foreach (var s in _shardsByRegion.Values)
            s.Dispose();
    }
}
