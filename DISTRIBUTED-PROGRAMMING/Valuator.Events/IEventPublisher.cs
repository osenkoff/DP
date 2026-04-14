namespace Valuator;

public interface IEventPublisher
{
    void PublishSimilarityCalculated(string textId, int similarity);

    void PublishRankCalculated(string textId, double rank);
}
