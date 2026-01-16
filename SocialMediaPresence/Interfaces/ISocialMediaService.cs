using SocialMediaPresence.Models;

namespace SocialMediaPresence.Interfaces;

public interface ISocialMediaService
{
    string ServiceName { get; }

    Task<PostResult> PostAsync(PostContent content);
    
    Task<PostResult> GetPostAsync(string postId);
    
    Task<PostResult> ReplyAsync(string postId, PostContent content);
    
    Task<PostResult> LikeAsync(string postId);
    
    Task<PostResult> RetweetAsync(string postId);
}

