namespace SocialMediaPresence.Models;

public class SingleInteractionResult
{
    public bool Success { get; set; }
    public string TweetId { get; set; } = string.Empty;
    
    // Original tweet info
    public string? OriginalTweetText { get; set; }
    public string? OriginalAuthor { get; set; }
    public string? OriginalTweetUrl { get; set; }
    
    // Generated response
    public string? GeneratedComment { get; set; }
    
    // Action results
    public bool Liked { get; set; }
    public bool Commented { get; set; }
    public bool Retweeted { get; set; }
    public string? CommentUrl { get; set; }
    
    // Hashtags used
    public List<string>? Hashtags { get; set; }
    
    // Error info
    public string? ErrorMessage { get; set; }
    
    public string ToFormattedString()
    {
        var sb = new System.Text.StringBuilder();
        
        if (!Success)
        {
            sb.AppendLine($"❌ Failed: {ErrorMessage}");
            return sb.ToString();
        }
        
        // Original tweet
        if (!string.IsNullOrEmpty(OriginalTweetText))
        {
            sb.AppendLine($"📝 Original Tweet by @{OriginalAuthor}:");
            sb.AppendLine($"\"{OriginalTweetText}\"");
            sb.AppendLine();
        }
        
        // Generated response
        if (!string.IsNullOrEmpty(GeneratedComment))
        {
            sb.AppendLine("💬 Generated Response:");
            sb.AppendLine($"\"{GeneratedComment}\"");
            sb.AppendLine();
        }
        
        // Actions
        sb.AppendLine("✅ Actions:");
        if (Liked) sb.AppendLine("  • Liked");
        if (Commented) sb.AppendLine($"  • Commented: {CommentUrl}");
        if (Retweeted) sb.AppendLine("  • Retweeted");
        
        // Hashtags
        if (Hashtags?.Any() == true)
        {
            sb.AppendLine();
            sb.AppendLine(string.Join(" ", Hashtags.Select(h => h.StartsWith("#") ? h : $"#{h}")));
        }
        
        return sb.ToString();
    }
}

