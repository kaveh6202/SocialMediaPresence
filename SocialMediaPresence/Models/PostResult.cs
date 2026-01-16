namespace SocialMediaPresence.Models;

public class PostResult
{
    // Status
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }

    // Core Metadata for Tracking
    public string Platform { get; set; } = string.Empty;
    public string? PostId { get; set; }
    public DateTime? PostedAt { get; set; }
    public string? PostUrl { get; set; }

    // Author Info (your account that posted)
    public string? AuthorId { get; set; }
    public string? AuthorUsername { get; set; }

    // Engagement Metrics (initial state)
    public int LikeCount { get; set; }
    public int ReplyCount { get; set; }
    public int ShareCount { get; set; }

    // Platform-Specific Metadata (flexible dictionary for anything else)
    public Dictionary<string, object>? Metadata { get; set; }
}

