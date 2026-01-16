using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;

namespace SocialMediaPresence.Services.News;

public class RssNewsSource : INewsSource
{
    public string SourceName => "RSS";

    public Task<List<NewsItem>> FetchNewsAsync(string topic, int count = 10)
    {
        // TODO: Implement RSS feed parsing
        throw new NotImplementedException("RSS news source is not yet implemented.");
    }
}

