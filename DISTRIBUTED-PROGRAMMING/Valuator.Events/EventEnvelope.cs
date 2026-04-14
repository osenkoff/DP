using System.Text.Json.Serialization;

namespace Valuator;

public sealed class EventEnvelope
{
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = "";

    [JsonPropertyName("textId")]
    public string TextId { get; set; } = "";

    [JsonPropertyName("rank")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Rank { get; set; }

    [JsonPropertyName("similarity")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Similarity { get; set; }
}
