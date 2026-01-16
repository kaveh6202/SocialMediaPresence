using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;

namespace SocialMediaPresence.Services;

public class InstagramService : ISocialMediaService
{
    public string ServiceName => "Instagram";

    public async Task<PostResult> PostAsync(PostContent content)
    {
        // TODO: Implement actual Instagram Graph API integration
        await Task.Delay(100); // Simulate API call

        return new PostResult
        {
            Success = true,
            Platform = ServiceName,
            PostId = Guid.NewGuid().ToString(),
            PostedAt = DateTime.UtcNow,
            PostUrl = $"https://instagram.com/p/{Guid.NewGuid()}",
            AuthorId = "stub_author_id",
            AuthorUsername = "stub_username",
            LikeCount = 0,
            ReplyCount = 0,
            ShareCount = 0,
            Metadata = new Dictionary<string, object>
            {
                { "MediaType", "IMAGE" },
                { "Permalink", $"https://instagram.com/p/{Guid.NewGuid()}" }
            }
        };
    }

    public async Task<PostResult> CommentAsync(string postId, PostContent content)
    {
        // TODO: Implement actual Instagram Graph API integration
        await Task.Delay(100);

        return new PostResult
        {
            Success = true,
            Platform = ServiceName,
            PostId = Guid.NewGuid().ToString(),
            PostedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                { "ParentPostId", postId },
                { "CommentText", content.Text }
            }
        };
    }

    public async Task<List<PostResult>> GetMediaAsync(string userId)
    {
        // TODO: Implement actual Instagram Graph API integration
        await Task.Delay(100);

        return new List<PostResult>();
    }

    public async Task<PostResult> GetPostAsync(string postId)
    {
        // TODO: Implement actual Instagram Graph API integration
        await Task.Delay(100);

        return new PostResult
        {
            Success = true,
            Platform = ServiceName,
            PostId = postId,
            Metadata = new Dictionary<string, object>
            {
                { "Text", "Stub post content" }
            }
        };
    }

    public async Task<PostResult> ReplyAsync(string postId, PostContent content)
    {
        // Instagram uses Comments instead of Replies
        return await CommentAsync(postId, content);
    }

    public async Task<PostResult> LikeAsync(string postId)
    {
        // TODO: Implement actual Instagram Graph API integration
        await Task.Delay(100);

        return new PostResult
        {
            Success = true,
            Platform = ServiceName,
            PostId = postId,
            PostedAt = DateTime.UtcNow
        };
    }

    public Task<PostResult> RetweetAsync(string postId)
    {
        // Instagram doesn't have retweet - return not supported
        return Task.FromResult(new PostResult
        {
            Success = false,
            Platform = ServiceName,
            PostId = postId,
            ErrorMessage = "Instagram does not support reposting/retweeting"
        });
    }
}

