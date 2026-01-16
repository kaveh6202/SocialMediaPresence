namespace SocialMediaPresence.Models;

public class InteractionSettings
{
    public string Position { get; set; } = string.Empty;
    public string Tone { get; set; } = "professional";
    public string? AdditionalInstructions { get; set; }
    public List<string>? Hashtags { get; set; }
    public bool ShouldLike { get; set; } = true;
    public bool ShouldComment { get; set; } = true;
    public bool ShouldRetweet { get; set; } = false;
    public int DelayBetweenActionsMs { get; set; } = 3000;
    public string TweetsFilePath { get; set; } = "tweets.txt";
    
    // Account configuration
    public string AccountName { get; set; } = "default";
}

