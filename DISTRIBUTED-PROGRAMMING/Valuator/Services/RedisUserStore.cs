using Valuator.Redis.Abstractions;
using Valuator.Redis.Domain;

namespace Valuator.Services;

public sealed class RedisUserStore(IRedisStorage storage) : IUserStore
{
    public bool Register(string login, string password, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(login))
        {
            error = "Укажите логин.";
            return false;
        }

        if (string.IsNullOrEmpty(password))
        {
            error = "Укажите пароль.";
            return false;
        }

        if (storage.TryRegisterUser(login.Trim(), PasswordUtil.Hash(password), out _))
            return true;

        error = "Пользователь с таким логином уже существует.";
        return false;
    }

    public bool TryAuthenticate(string login, string password, out StoredUser? user)
    {
        user = null;
        if (!storage.TryGetUserByLogin(login, out var stored) || stored == null)
            return false;

        if (!PasswordUtil.Verify(password, stored.PasswordHash))
            return false;

        user = stored;
        return true;
    }
}
