namespace Valuator.Redis.Domain;

/// <summary>Страна гражданства и регион-сегмент для PA6.</summary>
public static class CitizenshipCountries
{
    public sealed record CountryOption(string Code, string DisplayName, string RegionCode);

    public static readonly IReadOnlyList<CountryOption> All = new[]
    {
        new CountryOption("RU", "Russia", ShardRegions.Ru),
        new CountryOption("FR", "France", ShardRegions.Eu),
        new CountryOption("DE", "Germany", ShardRegions.Eu),
        new CountryOption("AE", "UAE", ShardRegions.Asia),
        new CountryOption("IN", "India", ShardRegions.Asia),
    };

    public static string GetRegionForCountryCode(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
            throw new ArgumentException("Country code is required.", nameof(countryCode));

        var region = All.FirstOrDefault(c =>
            string.Equals(c.Code, countryCode, StringComparison.OrdinalIgnoreCase))?.RegionCode;

        return region ?? throw new ArgumentException($"Unknown country code: {countryCode}", nameof(countryCode));
    }
}
