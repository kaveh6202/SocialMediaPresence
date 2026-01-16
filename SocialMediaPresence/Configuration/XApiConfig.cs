namespace SocialMediaPresence.Configuration;

public class XApiConfig
{
    // Account identifier
    public string Name { get; set; } = string.Empty;

    // OAuth 1.0a - Required for posting, liking, retweeting
    public string ConsumerKey { get; set; } = string.Empty;
    public string ConsumerSecret { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string AccessTokenSecret { get; set; } = string.Empty;

    // OAuth 2.0 - Used for read operations (search, timelines)
    public string BearerToken { get; set; } = string.Empty;
}

