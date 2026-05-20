namespace Valuator.Redis.Domain;

public sealed class StoredUser
{
    public required string Id { get; init; }
    public required string Login { get; init; }
    public required string PasswordHash { get; init; }
}
