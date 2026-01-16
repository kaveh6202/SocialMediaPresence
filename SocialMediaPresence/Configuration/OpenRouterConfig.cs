namespace SocialMediaPresence.Configuration;

public class OpenRouterConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "openai/gpt-4o-mini";  // Default model
    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1";
}

