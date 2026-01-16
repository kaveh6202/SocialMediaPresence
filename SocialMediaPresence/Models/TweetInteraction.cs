using SocialMediaPresence.Enums;

namespace SocialMediaPresence.Models;

public class TweetInteraction
{
    public string TweetId { get; set; } = string.Empty;
    public string? TweetUrl { get; set; }
    public string? TweetText { get; set; }  // The actual tweet content for LLM context
}
