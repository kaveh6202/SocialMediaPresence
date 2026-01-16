namespace SocialMediaPresence.Models;

public class LocalizedPost
{
    public string Language { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public List<string>? Hashtags { get; set; }
    public string? ImageUrl { get; set; }

    public PostContent ToPostContent()
    {
        return new PostContent
        {
            Text = Text,
            Hashtags = Hashtags,
            ImageUrl = ImageUrl
        };
    }
}

