namespace Valuator.Redis.Configuration;

internal static class RedisEndpoint
{
    /// <summary>Парсит значение вида host:port для StackExchange.Redis.</summary>
    public static string ToConfiguration(string hostPort)
    {
        if (string.IsNullOrWhiteSpace(hostPort))
            throw new ArgumentException("Connection string is empty.", nameof(hostPort));

        var trimmed = hostPort.Trim();
        var colon = trimmed.LastIndexOf(':');
        if (colon <= 0 || colon >= trimmed.Length - 1)
            throw new ArgumentException($"Expected host:port, got: {hostPort}", nameof(hostPort));

        if (!int.TryParse(trimmed[(colon + 1)..], out var port) || port <= 0)
            throw new ArgumentException($"Invalid port in: {hostPort}", nameof(hostPort));

        return trimmed;
    }
}
