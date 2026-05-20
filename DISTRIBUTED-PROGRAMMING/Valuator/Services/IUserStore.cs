using Valuator.Redis.Domain;

namespace Valuator.Services;

public interface IUserStore
{
    bool Register(string login, string password, out string? error);
    bool TryAuthenticate(string login, string password, out StoredUser? user);
}
