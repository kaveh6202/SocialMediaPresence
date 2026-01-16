using SocialMediaPresence.Enums;

namespace SocialMediaPresence.Models;

public class SocialProfile
{
    public string Name { get; set; } = string.Empty;
    public Platform Platform { get; set; }
    public string Language { get; set; } = string.Empty;
    public Dictionary<string, string>? Credentials { get; set; }
    public bool IsActive { get; set; } = true;
}

