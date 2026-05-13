namespace Valuator.Redis.Domain;

/// <summary>Коды регионов-сегментов (ShardKey), совпадают с суффиксами DB_{REGION}.</summary>
public static class ShardRegions
{
    public const string Ru = "RU";
    public const string Eu = "EU";
    public const string Asia = "ASIA";
}
