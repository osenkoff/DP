using System.Collections.Concurrent;

namespace Valuator.Redis.Storage;

/// <summary>
/// Для веб-приложения: одна строка LOOKUP в консоли на текст, пока ранг не вычислен
/// (чтобы опрос Summary не дублировал сообщение).
/// </summary>
internal static class LookupLogCoordinator
{
    private static readonly ConcurrentDictionary<string, byte> LookupPrintedWhileRankPending = new();

    public static bool TryConsumeFirstLookupSlot(string textId) =>
        LookupPrintedWhileRankPending.TryAdd(textId, 0);

    public static void OnRankAvailable(string textId) =>
        LookupPrintedWhileRankPending.TryRemove(textId, out _);
}
