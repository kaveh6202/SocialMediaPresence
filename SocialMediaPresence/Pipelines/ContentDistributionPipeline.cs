using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;

namespace SocialMediaPresence.Pipelines;

public class ContentDistributionPipeline : IPipeline
{
    private readonly List<SocialProfile> _profiles;
    private readonly SocialMediaPublisher _publisher;
    private readonly List<LocalizedPost> _posts;

    public string Name => "ContentDistribution";

    public ContentDistributionPipeline(
        IEnumerable<SocialProfile> profiles,
        SocialMediaPublisher publisher,
        IEnumerable<LocalizedPost> posts)
    {
        _profiles = profiles.Where(p => p.IsActive).ToList();
        _publisher = publisher;
        _posts = posts.ToList();
    }

    public async Task<PipelineResult> ExecuteAsync()
    {
        var result = new PipelineResult
        {
            PipelineName = Name,
            ExecutedAt = DateTime.UtcNow,
            Results = new Dictionary<string, object>()
        };

        result.Log($"Starting {Name} pipeline");
        result.Log($"Profiles: {_profiles.Count}, Posts: {_posts.Count} languages");

        var successCount = 0;
        var failureCount = 0;
        var postResults = new List<PostResult>();

        foreach (var profile in _profiles)
        {
            result.Log($"Processing profile: {profile.Name} ({profile.Platform.ToString()}, {profile.Language})");

            // Find post matching profile's language
            var matchingPost = _posts.FirstOrDefault(p => 
                p.Language.Equals(profile.Language, StringComparison.OrdinalIgnoreCase));

            if (matchingPost == null)
            {
                result.Log($"  ⚠ No post found for language '{profile.Language}', skipping");
                failureCount++;
                continue;
            }

            result.Log($"  Found matching post in '{matchingPost.Language}'");

            // Publish to the profile's platform
            var content = matchingPost.ToPostContent();
            var publishResult = await _publisher.PublishToAsync(profile.Platform.ToString(), content);

            postResults.Add(publishResult);

            if (publishResult.Success)
            {
                result.Log($"  ✓ Published successfully: {publishResult.PostUrl}");
                successCount++;
            }
            else
            {
                result.Log($"  ✗ Failed: {publishResult.ErrorMessage}");
                failureCount++;
            }
        }

        result.Success = failureCount == 0;
        result.Results["SuccessCount"] = successCount;
        result.Results["FailureCount"] = failureCount;
        result.Results["PostResults"] = postResults;

        result.Log($"Pipeline completed: {successCount} succeeded, {failureCount} failed");

        return result;
    }
}

