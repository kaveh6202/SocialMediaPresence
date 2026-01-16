using SocialMediaPresence.Models;

namespace SocialMediaPresence.Interfaces;

public interface INewsSource
{
    string SourceName { get; }

    Task<List<NewsItem>> FetchNewsAsync(string topic, int count = 10);
}

