namespace SocialMediaPresence.Models;

public class PublishBatchResult
{
    public DateTime PublishedAt { get; set; }
    public PostContent OriginalContent { get; set; } = new();
    public List<PostResult> Results { get; set; } = new();

    public int SuccessCount => Results.Count(r => r.Success);
    public int FailureCount => Results.Count(r => !r.Success);
    public bool AllSucceeded => Results.All(r => r.Success);
    public IEnumerable<PostResult> FailedResults => Results.Where(r => !r.Success);
}

