using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Valuator.Redis.Abstractions;

namespace Valuator.Pages;

[Authorize]
public class SummaryModel : PageModel
{
    private readonly IRedisStorage _redis;

    public SummaryModel(IRedisStorage redis) => _redis = redis;

    public double Rank { get; set; }
    public double Similarity { get; set; }
    public bool RankReady { get; set; }
    public string TextId { get; set; } = "";

    public IActionResult OnGet(string id)
    {
        if (!IsMyText(id))
            return RedirectToPage("/AccessDenied");

        TextId = id;
        LoadResults(id);
        return Page();
    }

    public IActionResult OnGetStatus(string id)
    {
        if (!IsMyText(id))
            return Forbid();

        var rankValue = _redis.Load($"RANK-{id}");
        var similarityRaw = _redis.Load($"SIMILARITY-{id}");
        var similarity = similarityRaw != null ? Convert.ToDouble(similarityRaw) : 0d;

        if (rankValue == null)
            return new JsonResult(new { rankReady = false, rank = -1d, similarity });

        return new JsonResult(new { rankReady = true, rank = Convert.ToDouble(rankValue), similarity });
    }

    private bool IsMyText(string? textId)
    {
        if (string.IsNullOrEmpty(textId))
            return false;

        var myId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var authorId = _redis.GetTextAuthor(textId);
        return myId != null && authorId == myId;
    }

    private void LoadResults(string id)
    {
        var rankValue = _redis.Load($"RANK-{id}");
        if (rankValue == null)
        {
            RankReady = false;
            Rank = -1;
        }
        else
        {
            RankReady = true;
            Rank = Convert.ToDouble(rankValue);
        }

        var similarityRaw = _redis.Load($"SIMILARITY-{id}");
        Similarity = similarityRaw != null ? Convert.ToDouble(similarityRaw) : 0;
    }
}
