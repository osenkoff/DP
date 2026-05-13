using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Valuator.Redis.Abstractions;

namespace Valuator.Pages;

public class SummaryModel : PageModel
{
    private readonly ILogger<SummaryModel> _logger;
    private readonly IRedisStorage _redisStorage;

    public SummaryModel(ILogger<SummaryModel> logger, IRedisStorage storage)
    {
        _logger = logger;
        _redisStorage = storage;
    }

    public double Rank { get; set; }
    public double Similarity { get; set; }

    public bool RankReady { get; set; }
    public string TextId { get; set; } = "";

    public void OnGet(string id)
    {
        TextId = id;
        _logger.LogDebug(id);

        var rankValue = _redisStorage.Load($"RANK-{id}");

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

        var similarityRaw = _redisStorage.Load($"SIMILARITY-{id}");
        Similarity = similarityRaw != null ? Convert.ToDouble(similarityRaw) : 0;
    }

    public IActionResult OnGetStatus(string id)
    {
        var rankValue = _redisStorage.Load($"RANK-{id}");
        var similarityRaw = _redisStorage.Load($"SIMILARITY-{id}");

        if (rankValue == null)
        {
            return new JsonResult(new
            {
                rankReady = false,
                rank = -1d,
                similarity = similarityRaw != null ? Convert.ToDouble(similarityRaw) : 0d
            });
        }

        return new JsonResult(new
        {
            rankReady = true,
            rank = Convert.ToDouble(rankValue),
            similarity = similarityRaw != null ? Convert.ToDouble(similarityRaw) : 0d
        });
    }
}