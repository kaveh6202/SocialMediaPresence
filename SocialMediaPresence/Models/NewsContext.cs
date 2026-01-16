namespace SocialMediaPresence.Models;

public class NewsContext
{
    public string Topic { get; set; } = string.Empty;
    public DateTime FetchedAt { get; set; }
    public List<NewsItem> Items { get; set; } = new();
    public string SourceName { get; set; } = string.Empty;

    public int ItemCount => Items.Count;

    /// <summary>
    /// Generates a text summary suitable for AI content generation prompts
    /// </summary>
    public string ToPromptContext()
    {
        if (Items.Count == 0)
            return $"No news found about {Topic}.";

        var lines = new List<string>
        {
            $"Latest news about {Topic} (fetched {FetchedAt:yyyy-MM-dd HH:mm} UTC from {SourceName}):",
            ""
        };

        for (int i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            lines.Add($"{i + 1}. {item.Title}");
            if (!string.IsNullOrEmpty(item.Summary))
                lines.Add($"   {item.Summary}");
            lines.Add("");
        }

        return string.Join("\n", lines);
    }
}

