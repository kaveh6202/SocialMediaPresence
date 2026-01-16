namespace SocialMediaPresence.Models;

public class PipelineResult
{
    public bool Success { get; set; }
    public string PipelineName { get; set; } = string.Empty;
    public DateTime ExecutedAt { get; set; }
    public List<string> Logs { get; set; } = new();
    public Dictionary<string, object>? Results { get; set; }

    public int SuccessCount => Results?.ContainsKey("SuccessCount") == true 
        ? Convert.ToInt32(Results["SuccessCount"]) 
        : 0;

    public int FailureCount => Results?.ContainsKey("FailureCount") == true 
        ? Convert.ToInt32(Results["FailureCount"]) 
        : 0;

    public void Log(string message)
    {
        Logs.Add($"[{DateTime.UtcNow:HH:mm:ss}] {message}");
    }
}

