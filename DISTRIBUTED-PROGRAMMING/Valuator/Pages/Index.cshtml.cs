using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Valuator.Pages;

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

    public IActionResult OnPost(string text)
    {
        if (string.IsNullOrEmpty(text))
            return Page();

        var id = Guid.NewGuid().ToString();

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
            item.StartsWith("TEXT-", StringComparison.Ordinal) && _redisStorage.Load(item) == text) ? 1 : 0;
    }
}