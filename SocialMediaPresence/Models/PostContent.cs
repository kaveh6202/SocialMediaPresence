namespace SocialMediaPresence.Models;

public class PostContent
{
    public string Text { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public List<string>? Hashtags { get; set; }
}

