using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Valuator;
using Valuator.Redis.Abstractions;
using Valuator.Redis.Domain;

namespace Valuator.Pages;

[Authorize]
public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;
    private readonly IRedisStorage _redisStorage;

    private readonly IMessageSender _messageSender;
    private readonly IEventPublisher _eventPublisher;

    public IndexModel(ILogger<IndexModel> logger, IRedisStorage storage, IMessageSender messageSender, IEventPublisher eventPublisher)
    {
        _logger = logger;
        _redisStorage = storage;
        _messageSender = messageSender;
        _eventPublisher = eventPublisher;
    }

    public void OnGet()
    {
    }

    public IActionResult OnPost(string text, string citizenshipCountry)
    {
        if (string.IsNullOrEmpty(text))
            return Page();

        if (string.IsNullOrWhiteSpace(citizenshipCountry) ||
            !CitizenshipCountries.All.Any(c =>
                string.Equals(c.Code, citizenshipCountry, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(string.Empty, "Выберите страну гражданства.");
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new InvalidOperationException("Authenticated user id is missing.");

        var id = Guid.NewGuid().ToString();
        var shardKey = CitizenshipCountries.GetRegionForCountryCode(citizenshipCountry);

        _redisStorage.SetShardMap(id, shardKey);
        _redisStorage.SetTextAuthor(id, userId);

        var similarity = GetSimilarity(text, id);
        var similarityKey = "SIMILARITY-" + id;
        _redisStorage.Store(similarityKey, similarity.ToString());

        var textKey = "TEXT-" + id;
        _redisStorage.Store(textKey, text);

        _eventPublisher.PublishSimilarityCalculated(id, similarity);

        _messageSender.SendRankCalculationTask(id);

        return Redirect($"summary?id={id}");
    }

    private int GetSimilarity(string text, string id)
    {
        var keys = _redisStorage.GetKeys();

        return keys.Any(item =>
            item.StartsWith("TEXT-", StringComparison.Ordinal) &&
            _redisStorage.Load(item, suppressLookupLog: true, requireShardMap: false) == text) ? 1 : 0;
    }
}
