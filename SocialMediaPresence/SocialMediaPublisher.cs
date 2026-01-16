using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;

namespace SocialMediaPresence;

public class SocialMediaPublisher
{
    private readonly IEnumerable<ISocialMediaService> _services;

    public SocialMediaPublisher(IEnumerable<ISocialMediaService> services)
    {
        _services = services;
    }

    public async Task<PublishBatchResult> PublishToAllAsync(PostContent content)
    {
        var tasks = _services.Select(s => s.PostAsync(content));
        var results = await Task.WhenAll(tasks);

        return new PublishBatchResult
        {
            PublishedAt = DateTime.UtcNow,
            OriginalContent = content,
            Results = results.ToList()
        };
    }

    public async Task<PostResult> PublishToAsync(string platform, PostContent content)
    {
        var service = _services.FirstOrDefault(s =>
            s.ServiceName.Equals(platform, StringComparison.OrdinalIgnoreCase));

        if (service == null)
        {
            return new PostResult
            {
                Success = false,
                Platform = platform,
                ErrorMessage = $"Platform '{platform}' not found"
            };
        }

        return await service.PostAsync(content);
    }
}

