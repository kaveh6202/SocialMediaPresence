namespace SocialMediaPresence.Models;

public class NewsItem
{
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? Url { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string Source { get; set; } = string.Empty;
    public Dictionary<string, object>? Metadata { get; set; }
}

