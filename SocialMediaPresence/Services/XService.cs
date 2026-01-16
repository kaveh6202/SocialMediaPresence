using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SocialMediaPresence.Configuration;
using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;

namespace SocialMediaPresence.Services;

public class XService : ISocialMediaService
{
    private readonly XApiConfig _config;
    private readonly HttpClient _httpClient;
    private string? _userId;
    private string? _username;

    public string ServiceName => "X";

    public XService(XApiConfig config)
    {
        _config = config;
        _httpClient = new HttpClient();
    }

    public async Task<(string? UserId, string? Username)> GetCurrentUserAsync()
    {
        await EnsureUserInfoAsync();
        return (_userId, _username);
    }

    public async Task<PostResult> PostAsync(PostContent content)
    {
        try
        {
            var text = content.Text;

            if (content.Hashtags?.Any() == true)
            {
                text += " " + string.Join(" ", content.Hashtags.Select(h => h.StartsWith("#") ? h : $"#{h}"));
            }

            var url = "https://api.twitter.com/2/tweets";
            var payload = new { text };

            var response = await SendAuthenticatedRequestAsync(HttpMethod.Post, url, payload);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new PostResult
                {
                    Success = false,
                    Platform = ServiceName,
                    ErrorMessage = $"Failed to post: {response.StatusCode} - {errorContent}"
                };
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var tweetResponse = JsonSerializer.Deserialize<TweetResponse>(responseContent);

            await EnsureUserInfoAsync();

            return new PostResult
            {
                Success = true,
                Platform = ServiceName,
                PostId = tweetResponse?.Data?.Id ?? "unknown",
                PostedAt = DateTime.UtcNow,
                PostUrl = $"https://x.com/{_username}/status/{tweetResponse?.Data?.Id}",
                AuthorId = _userId,
                AuthorUsername = _username,
                LikeCount = 0,
                ReplyCount = 0,
                ShareCount = 0,
                Metadata = new Dictionary<string, object>
                {
                    { "Text", tweetResponse?.Data?.Text ?? text }
                }
            };
        }
        catch (Exception ex)
        {
            return new PostResult
            {
                Success = false,
                Platform = ServiceName,
                ErrorMessage = $"Failed to post tweet: {ex.Message}"
            };
        }
    }

    public async Task<PostResult> LikeAsync(string postId)
    {
        try
        {
            await EnsureUserInfoAsync();

            var url = $"https://api.twitter.com/2/users/{_userId}/likes";
            var payload = new { tweet_id = postId };

            var response = await SendAuthenticatedRequestAsync(HttpMethod.Post, url, payload);

            return new PostResult
            {
                Success = response.IsSuccessStatusCode,
                Platform = ServiceName,
                PostId = postId,
                PostedAt = DateTime.UtcNow,
                ErrorMessage = response.IsSuccessStatusCode ? null : await response.Content.ReadAsStringAsync(),
                Metadata = new Dictionary<string, object>
                {
                    { "Action", "Like" }
                }
            };
        }
        catch (Exception ex)
        {
            return new PostResult
            {
                Success = false,
                Platform = ServiceName,
                PostId = postId,
                ErrorMessage = $"Failed to like tweet: {ex.Message}"
            };
        }
    }

    public async Task<PostResult> ReplyAsync(string postId, PostContent content)
    {
        try
        {
            var text = content.Text;

            if (content.Hashtags?.Any() == true)
            {
                text += " " + string.Join(" ", content.Hashtags.Select(h => h.StartsWith("#") ? h : $"#{h}"));
            }

            var url = "https://api.twitter.com/2/tweets";
            
            // Use Dictionary to ensure exact JSON property names for Twitter API
            var payload = new Dictionary<string, object>
            {
                { "text", text },
                { "reply", new Dictionary<string, string> { { "in_reply_to_tweet_id", postId } } }
            };

            var response = await SendAuthenticatedRequestAsync(HttpMethod.Post, url, payload);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new PostResult
                {
                    Success = false,
                    Platform = ServiceName,
                    ErrorMessage = $"Failed to reply: {errorContent}"
                };
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var tweetResponse = JsonSerializer.Deserialize<TweetResponse>(responseContent);

            await EnsureUserInfoAsync();

            return new PostResult
            {
                Success = true,
                Platform = ServiceName,
                PostId = tweetResponse?.Data?.Id ?? "unknown",
                PostedAt = DateTime.UtcNow,
                PostUrl = $"https://x.com/{_username}/status/{tweetResponse?.Data?.Id}",
                AuthorId = _userId,
                AuthorUsername = _username,
                Metadata = new Dictionary<string, object>
                {
                    { "InReplyToId", postId },
                    { "IsReply", true }
                }
            };
        }
        catch (Exception ex)
        {
            return new PostResult
            {
                Success = false,
                Platform = ServiceName,
                ErrorMessage = $"Failed to post reply: {ex.Message}"
            };
        }
    }

    public async Task<PostResult> RetweetAsync(string postId)
    {
        try
        {
            await EnsureUserInfoAsync();

            var url = $"https://api.twitter.com/2/users/{_userId}/retweets";
            var payload = new { tweet_id = postId };

            var response = await SendAuthenticatedRequestAsync(HttpMethod.Post, url, payload);

            return new PostResult
            {
                Success = response.IsSuccessStatusCode,
                Platform = ServiceName,
                PostId = postId,
                PostedAt = DateTime.UtcNow,
                ErrorMessage = response.IsSuccessStatusCode ? null : await response.Content.ReadAsStringAsync(),
                Metadata = new Dictionary<string, object>
                {
                    { "RetweetedPostId", postId },
                    { "Action", "Retweet" }
                }
            };
        }
        catch (Exception ex)
        {
            return new PostResult
            {
                Success = false,
                Platform = ServiceName,
                PostId = postId,
                ErrorMessage = $"Failed to retweet: {ex.Message}"
            };
        }
    }

    public async Task<List<PostResult>> GetUserTimelineAsync(string username)
    {
        try
        {
            // Get user ID first
            var userUrl = $"https://api.twitter.com/2/users/by/username/{username}";
            var userResponse = await SendBearerRequestAsync(userUrl);

            if (!userResponse.IsSuccessStatusCode)
            {
                return new List<PostResult>
                {
                    new()
                    {
                        Success = false,
                        Platform = ServiceName,
                        ErrorMessage = $"User '{username}' not found"
                    }
                };
            }

            var userContent = await userResponse.Content.ReadAsStringAsync();
            var userData = JsonSerializer.Deserialize<UserResponse>(userContent);

            if (userData?.Data?.Id == null)
            {
                return new List<PostResult>();
            }

            // Get user tweets
            var tweetsUrl = $"https://api.twitter.com/2/users/{userData.Data.Id}/tweets?max_results=10&tweet.fields=created_at,public_metrics";
            var tweetsResponse = await SendBearerRequestAsync(tweetsUrl);

            if (!tweetsResponse.IsSuccessStatusCode)
            {
                return new List<PostResult>();
            }

            var tweetsContent = await tweetsResponse.Content.ReadAsStringAsync();
            var tweetsData = JsonSerializer.Deserialize<TweetsResponse>(tweetsContent);

            return tweetsData?.Data?.Select(tweet => new PostResult
            {
                Success = true,
                Platform = ServiceName,
                PostId = tweet.Id ?? "",
                PostedAt = tweet.CreatedAt,
                PostUrl = $"https://x.com/{username}/status/{tweet.Id}",
                AuthorId = userData.Data.Id,
                AuthorUsername = username,
                LikeCount = tweet.PublicMetrics?.LikeCount ?? 0,
                ReplyCount = tweet.PublicMetrics?.ReplyCount ?? 0,
                ShareCount = tweet.PublicMetrics?.RetweetCount ?? 0,
                Metadata = new Dictionary<string, object>
                {
                    { "Text", tweet.Text ?? "" }
                }
            }).ToList() ?? new List<PostResult>();
        }
        catch (Exception ex)
        {
            return new List<PostResult>
            {
                new()
                {
                    Success = false,
                    Platform = ServiceName,
                    ErrorMessage = $"Failed to get timeline: {ex.Message}"
                }
            };
        }
    }

    public Task<PostResult> GetPostAsync(string postId) => GetTweetByIdAsync(postId);

    public async Task<PostResult> GetTweetByIdAsync(string tweetId)
    {
        try
        {
            var url = $"https://api.twitter.com/2/tweets/{tweetId}?tweet.fields=created_at,author_id,public_metrics&expansions=author_id&user.fields=username";
            var response = await SendBearerRequestAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new PostResult
                {
                    Success = false,
                    Platform = ServiceName,
                    PostId = tweetId,
                    ErrorMessage = $"Failed to fetch tweet: {response.StatusCode} - {errorContent}"
                };
            }

            var content = await response.Content.ReadAsStringAsync();
            var tweetData = JsonSerializer.Deserialize<SingleTweetResponse>(content);

            if (tweetData?.Data == null)
            {
                return new PostResult
                {
                    Success = false,
                    Platform = ServiceName,
                    PostId = tweetId,
                    ErrorMessage = "Tweet not found"
                };
            }

            var authorUsername = tweetData.Includes?.Users?.FirstOrDefault()?.Username;

            return new PostResult
            {
                Success = true,
                Platform = ServiceName,
                PostId = tweetData.Data.Id ?? tweetId,
                PostedAt = tweetData.Data.CreatedAt,
                PostUrl = $"https://x.com/{authorUsername ?? "i"}/status/{tweetData.Data.Id}",
                AuthorId = tweetData.Data.AuthorId,
                AuthorUsername = authorUsername,
                LikeCount = tweetData.Data.PublicMetrics?.LikeCount ?? 0,
                ReplyCount = tweetData.Data.PublicMetrics?.ReplyCount ?? 0,
                ShareCount = tweetData.Data.PublicMetrics?.RetweetCount ?? 0,
                Metadata = new Dictionary<string, object>
                {
                    { "Text", tweetData.Data.Text ?? "" }
                }
            };
        }
        catch (Exception ex)
        {
            return new PostResult
            {
                Success = false,
                Platform = ServiceName,
                PostId = tweetId,
                ErrorMessage = $"Failed to fetch tweet: {ex.Message}"
            };
        }
    }

    public async Task<List<PostResult>> SearchTweetsAsync(string query)
    {
        try
        {
            var url = $"https://api.twitter.com/2/tweets/search/recent?query={Uri.EscapeDataString(query)}&max_results=10&tweet.fields=created_at,author_id,public_metrics";
            var response = await SendBearerRequestAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new List<PostResult>
                {
                    new()
                    {
                        Success = false,
                        Platform = ServiceName,
                        ErrorMessage = $"Search failed: {errorContent}"
                    }
                };
            }

            var content = await response.Content.ReadAsStringAsync();
            var tweetsData = JsonSerializer.Deserialize<TweetsResponse>(content);

            return tweetsData?.Data?.Select(tweet => new PostResult
            {
                Success = true,
                Platform = ServiceName,
                PostId = tweet.Id ?? "",
                PostedAt = tweet.CreatedAt,
                AuthorId = tweet.AuthorId,
                LikeCount = tweet.PublicMetrics?.LikeCount ?? 0,
                ReplyCount = tweet.PublicMetrics?.ReplyCount ?? 0,
                ShareCount = tweet.PublicMetrics?.RetweetCount ?? 0,
                Metadata = new Dictionary<string, object>
                {
                    { "Text", tweet.Text ?? "" },
                    { "SearchQuery", query }
                }
            }).ToList() ?? new List<PostResult>();
        }
        catch (Exception ex)
        {
            return new List<PostResult>
            {
                new()
                {
                    Success = false,
                    Platform = ServiceName,
                    ErrorMessage = $"Failed to search tweets: {ex.Message}"
                }
            };
        }
    }

    private async Task EnsureUserInfoAsync()
    {
        if (_userId != null && _username != null)
            return;

        var url = "https://api.twitter.com/2/users/me";
        var response = await SendAuthenticatedRequestAsync(HttpMethod.Get, url);

        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            var userData = JsonSerializer.Deserialize<UserResponse>(content);
            _userId = userData?.Data?.Id;
            _username = userData?.Data?.Username;
        }
    }

    private async Task<HttpResponseMessage> SendAuthenticatedRequestAsync(HttpMethod method, string url, object? payload = null)
    {
        var request = new HttpRequestMessage(method, url);

        // Generate OAuth 1.0a signature
        var authHeader = GenerateOAuthHeader(method.Method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("OAuth", authHeader);

        if (payload != null)
        {
            var json = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return await _httpClient.SendAsync(request);
    }

    private async Task<HttpResponseMessage> SendBearerRequestAsync(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.BearerToken);
        return await _httpClient.SendAsync(request);
    }

    private string GenerateOAuthHeader(string httpMethod, string url)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var nonce = Guid.NewGuid().ToString("N");

        var parameters = new SortedDictionary<string, string>
        {
            { "oauth_consumer_key", _config.ConsumerKey },
            { "oauth_nonce", nonce },
            { "oauth_signature_method", "HMAC-SHA1" },
            { "oauth_timestamp", timestamp },
            { "oauth_token", _config.AccessToken },
            { "oauth_version", "1.0" }
        };

        // Create signature base string
        var paramString = string.Join("&", parameters.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));
        var baseUrl = url.Contains('?') ? url.Substring(0, url.IndexOf('?')) : url;
        var signatureBase = $"{httpMethod.ToUpper()}&{Uri.EscapeDataString(baseUrl)}&{Uri.EscapeDataString(paramString)}";

        // Create signing key
        var signingKey = $"{Uri.EscapeDataString(_config.ConsumerSecret)}&{Uri.EscapeDataString(_config.AccessTokenSecret)}";

        // Generate signature
        using var hmac = new HMACSHA1(Encoding.ASCII.GetBytes(signingKey));
        var hash = hmac.ComputeHash(Encoding.ASCII.GetBytes(signatureBase));
        var signature = Convert.ToBase64String(hash);

        parameters.Add("oauth_signature", signature);

        // Build header
        return string.Join(", ", parameters.Select(p => $"{Uri.EscapeDataString(p.Key)}=\"{Uri.EscapeDataString(p.Value)}\""));
    }

    // Response models
    private class TweetResponse
    {
        [JsonPropertyName("data")]
        public TweetData? Data { get; set; }
    }

    private class TweetsResponse
    {
        [JsonPropertyName("data")]
        public List<TweetData>? Data { get; set; }
    }

    private class TweetData
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("author_id")]
        public string? AuthorId { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime? CreatedAt { get; set; }

        [JsonPropertyName("public_metrics")]
        public PublicMetrics? PublicMetrics { get; set; }
    }

    private class PublicMetrics
    {
        [JsonPropertyName("like_count")]
        public int LikeCount { get; set; }

        [JsonPropertyName("reply_count")]
        public int ReplyCount { get; set; }

        [JsonPropertyName("retweet_count")]
        public int RetweetCount { get; set; }
    }

    private class UserResponse
    {
        [JsonPropertyName("data")]
        public UserData? Data { get; set; }
    }

    private class UserData
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("username")]
        public string? Username { get; set; }
    }

    private class SingleTweetResponse
    {
        [JsonPropertyName("data")]
        public TweetData? Data { get; set; }

        [JsonPropertyName("includes")]
        public TweetIncludes? Includes { get; set; }
    }

    private class TweetIncludes
    {
        [JsonPropertyName("users")]
        public List<UserData>? Users { get; set; }
    }
}
