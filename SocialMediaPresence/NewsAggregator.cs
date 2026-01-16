using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;

namespace SocialMediaPresence;

public class NewsAggregator
{
    private readonly IEnumerable<INewsSource> _sources;

    public NewsAggregator(IEnumerable<INewsSource> sources)
    {
        _sources = sources;
    }

    public IEnumerable<string> AvailableSources => _sources.Select(s => s.SourceName);

    public async Task<NewsContext> FetchFromAsync(string sourceName, string topic, int count = 10)
    {
        var source = _sources.FirstOrDefault(s =>
            s.SourceName.Equals(sourceName, StringComparison.OrdinalIgnoreCase));

        if (source == null)
        {
            return new NewsContext
            {
                Topic = topic,
                FetchedAt = DateTime.UtcNow,
                SourceName = sourceName,
                Items = new List<NewsItem>
                {
                    new()
                    {
                        Title = "Source not found",
                        Summary = $"News source '{sourceName}' is not available. Available sources: {string.Join(", ", AvailableSources)}",
                        Source = "System"
                    }
                }
            };
        }

        var items = await source.FetchNewsAsync(topic, count);

        return new NewsContext
        {
            Topic = topic,
            FetchedAt = DateTime.UtcNow,
            SourceName = source.SourceName,
            Items = items
        };
    }

    public async Task<List<NewsContext>> FetchFromAllAsync(string topic, int countPerSource = 10)
    {
        var tasks = _sources.Select(async source =>
        {
            try
            {
                var items = await source.FetchNewsAsync(topic, countPerSource);
                return new NewsContext
                {
                    Topic = topic,
                    FetchedAt = DateTime.UtcNow,
                    SourceName = source.SourceName,
                    Items = items
                };
            }
            catch (Exception ex)
            {
                return new NewsContext
                {
                    Topic = topic,
                    FetchedAt = DateTime.UtcNow,
                    SourceName = source.SourceName,
                    Items = new List<NewsItem>
                    {
                        new()
                        {
                            Title = "Error fetching news",
                            Summary = ex.Message,
                            Source = source.SourceName
                        }
                    }
                };
            }
        });

        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    public async Task<NewsContext> FetchCombinedAsync(string topic, int totalCount = 10)
    {
        var allContexts = await FetchFromAllAsync(topic, totalCount);

        var combinedItems = allContexts
            .SelectMany(c => c.Items)
            .Take(totalCount)
            .ToList();

        return new NewsContext
        {
            Topic = topic,
            FetchedAt = DateTime.UtcNow,
            SourceName = "Combined",
            Items = combinedItems
        };
    }
}

