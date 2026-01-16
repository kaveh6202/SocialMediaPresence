using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;
using SocialMediaPresence.Services;

namespace SocialMediaPresence.Pipelines;

public class TweetInteractionPipeline : IPipeline
{
    private readonly ISocialMediaService _service;
    private readonly LlmService _llmService;
    private readonly TweetQueueService _queueService;
    private readonly InteractionSettings _settings;

    public string Name => "TweetInteraction";

    public TweetInteractionPipeline(
        ISocialMediaService service,
        LlmService llmService,
        InteractionSettings settings)
    {
        _service = service;
        _llmService = llmService;
        _settings = settings;
        _queueService = new TweetQueueService(settings.TweetsFilePath);
    }

    public async Task<PipelineResult> ExecuteAsync()
    {
        var result = new PipelineResult
        {
            PipelineName = Name,
            ExecutedAt = DateTime.UtcNow,
            Results = new Dictionary<string, object>()
        };

        // Load tweets from file
        var tweets = _queueService.LoadTweets();

        result.Log($"Starting {Name} pipeline");
        result.Log($"Tweets loaded from file: {tweets.Count}");
        result.Log($"Account: {_settings.AccountName}");
        result.Log($"Position: {_settings.Position}");
        result.Log($"Tone: {_settings.Tone}");
        result.Log($"Actions: Like={_settings.ShouldLike}, Comment={_settings.ShouldComment}, Retweet={_settings.ShouldRetweet}");

        if (tweets.Count == 0)
        {
            result.Log("No tweets to process. Add tweets to the tweets file.");
            result.Success = true;
            result.Results["SuccessCount"] = 0;
            result.Results["FailureCount"] = 0;
            return result;
        }

        var successCount = 0;
        var failureCount = 0;
        var interactionResults = new List<object>();

        foreach (var tweet in tweets)
        {
            result.Log($"\n--- Processing tweet {tweet.TweetId} ---");

            var tweetResult = new Dictionary<string, object>
            {
                { "TweetId", tweet.TweetId }
            };

            var tweetSuccess = true;

            try
            {
                // Step 1: Fetch the tweet to get its text
                string? tweetText = null;
                if (_settings.ShouldComment)
                {
                    result.Log("Fetching tweet content...");
                    var fetchResult = await _service.GetPostAsync(tweet.TweetId);
                    
                    if (fetchResult.Success && fetchResult.Metadata?.ContainsKey("Text") == true)
                    {
                        tweetText = fetchResult.Metadata["Text"]?.ToString();
                        result.Log($"Tweet: \"{Truncate(tweetText ?? "", 80)}\"");
                        tweetResult["TweetText"] = tweetText ?? "";
                        tweetResult["Author"] = fetchResult.AuthorUsername ?? "";
                    }
                    else
                    {
                        result.Log($"⚠ Failed to fetch tweet: {fetchResult.ErrorMessage}");
                        tweetResult["FetchError"] = fetchResult.ErrorMessage ?? "Unknown error";
                    }

                    await Task.Delay(_settings.DelayBetweenActionsMs);
                }

                // Step 2: Generate AI response
                string? generatedComment = null;
                if (_settings.ShouldComment && !string.IsNullOrEmpty(tweetText))
                {
                    result.Log("Generating AI response...");
                    
                    var llmResponse = await _llmService.GenerateTweetResponseAsync(
                        tweetText,
                        _settings.Position,
                        _settings.Tone,
                        _settings.AdditionalInstructions
                    );

                    if (llmResponse.Success && !string.IsNullOrEmpty(llmResponse.Content))
                    {
                        generatedComment = llmResponse.Content;
                        result.Log($"Generated: \"{Truncate(generatedComment, 60)}\"");
                        tweetResult["GeneratedComment"] = generatedComment;
                    }
                    else
                    {
                        result.Log($"⚠ LLM failed: {llmResponse.ErrorMessage}");
                        tweetResult["LlmError"] = llmResponse.ErrorMessage ?? "Unknown error";
                        tweetSuccess = false;
                    }

                    await Task.Delay(_settings.DelayBetweenActionsMs);
                }

                // Step 3: Like the tweet
                if (_settings.ShouldLike)
                {
                    result.Log("Liking tweet...");
                    var likeResult = await _service.LikeAsync(tweet.TweetId);
                    
                    if (likeResult.Success)
                    {
                        result.Log("✓ Liked");
                        tweetResult["Liked"] = true;
                    }
                    else
                    {
                        result.Log($"✗ Like failed: {likeResult.ErrorMessage}");
                        tweetResult["Liked"] = false;
                        tweetResult["LikeError"] = likeResult.ErrorMessage ?? "Unknown error";
                    }

                    await Task.Delay(_settings.DelayBetweenActionsMs);
                }

                // Step 4: Comment/Reply
                if (_settings.ShouldComment && !string.IsNullOrEmpty(generatedComment))
                {
                    result.Log("Posting comment...");
                    var content = new PostContent 
                    { 
                        Text = generatedComment,
                        Hashtags = _settings.Hashtags
                    };
                    var replyResult = await _service.ReplyAsync(tweet.TweetId, content);
                    
                    if (replyResult.Success)
                    {
                        result.Log($"✓ Commented: {replyResult.PostUrl}");
                        tweetResult["Commented"] = true;
                        tweetResult["CommentUrl"] = replyResult.PostUrl ?? "";
                    }
                    else
                    {
                        result.Log($"✗ Comment failed: {replyResult.ErrorMessage}");
                        tweetResult["Commented"] = false;
                        tweetResult["CommentError"] = replyResult.ErrorMessage ?? "Unknown error";
                        tweetSuccess = false;
                    }

                    await Task.Delay(_settings.DelayBetweenActionsMs);
                }

                // Step 5: Retweet (optional)
                if (_settings.ShouldRetweet)
                {
                    result.Log("Retweeting...");
                    var retweetResult = await _service.RetweetAsync(tweet.TweetId);
                    
                    if (retweetResult.Success)
                    {
                        result.Log("✓ Retweeted");
                        tweetResult["Retweeted"] = true;
                    }
                    else
                    {
                        result.Log($"✗ Retweet failed: {retweetResult.ErrorMessage}");
                        tweetResult["Retweeted"] = false;
                        tweetResult["RetweetError"] = retweetResult.ErrorMessage ?? "Unknown error";
                    }

                    await Task.Delay(_settings.DelayBetweenActionsMs);
                }

                // Remove processed tweet from file
                _queueService.RemoveTweet(tweet.TweetId);
                result.Log($"✓ Removed from queue");

                if (tweetSuccess)
                {
                    successCount++;
                }
                else
                {
                    failureCount++;
                }
                
                tweetResult["Success"] = tweetSuccess;
            }
            catch (Exception ex)
            {
                result.Log($"✗ Error: {ex.Message}");
                tweetResult["Success"] = false;
                tweetResult["Error"] = ex.Message;
                failureCount++;
                
                // Still remove from queue to avoid infinite retry
                _queueService.RemoveTweet(tweet.TweetId);
                result.Log($"✓ Removed from queue (despite error)");
            }

            interactionResults.Add(tweetResult);
        }

        result.Success = failureCount == 0;
        result.Results["SuccessCount"] = successCount;
        result.Results["FailureCount"] = failureCount;
        result.Results["InteractionResults"] = interactionResults;
        result.Results["RemainingInQueue"] = _queueService.GetQueueCount();

        result.Log($"\n=== Pipeline completed: {successCount} succeeded, {failureCount} failed ===");
        result.Log($"Remaining tweets in queue: {_queueService.GetQueueCount()}");

        return result;
    }

    public async Task<SingleInteractionResult> ProcessSingleTweetAsync(string tweetId)
    {
        var result = new SingleInteractionResult
        {
            TweetId = tweetId,
            Hashtags = _settings.Hashtags
        };

        try
        {
            // Step 1: Fetch the tweet to get its text
            string? tweetText = null;
            var fetchResult = await _service.GetPostAsync(tweetId);
            
            if (fetchResult.Success && fetchResult.Metadata?.ContainsKey("Text") == true)
            {
                tweetText = fetchResult.Metadata["Text"]?.ToString();
                result.OriginalTweetText = tweetText;
                result.OriginalAuthor = fetchResult.AuthorUsername;
                result.OriginalTweetUrl = fetchResult.PostUrl;
            }
            else
            {
                result.Success = false;
                result.ErrorMessage = $"Failed to fetch tweet: {fetchResult.ErrorMessage}";
                return result;
            }

            await Task.Delay(_settings.DelayBetweenActionsMs);

            // Step 2: Generate AI response
            string? generatedComment = null;
            if (_settings.ShouldComment && !string.IsNullOrEmpty(tweetText))
            {
                var llmResponse = await _llmService.GenerateTweetResponseAsync(
                    tweetText,
                    _settings.Position,
                    _settings.Tone,
                    _settings.AdditionalInstructions
                );

                if (llmResponse.Success && !string.IsNullOrEmpty(llmResponse.Content))
                {
                    generatedComment = llmResponse.Content;
                    result.GeneratedComment = generatedComment;
                }
                else
                {
                    result.Success = false;
                    result.ErrorMessage = $"LLM failed: {llmResponse.ErrorMessage}";
                    return result;
                }

                await Task.Delay(_settings.DelayBetweenActionsMs);
            }

            // Step 3: Like the tweet
            if (_settings.ShouldLike)
            {
                var likeResult = await _service.LikeAsync(tweetId);
                result.Liked = likeResult.Success;
                await Task.Delay(_settings.DelayBetweenActionsMs);
            }

            // Step 4: Comment/Reply
            if (_settings.ShouldComment && !string.IsNullOrEmpty(generatedComment))
            {
                var content = new PostContent 
                { 
                    Text = generatedComment,
                    Hashtags = _settings.Hashtags
                };
                var replyResult = await _service.ReplyAsync(tweetId, content);
                
                result.Commented = replyResult.Success;
                if (replyResult.Success)
                {
                    result.CommentUrl = replyResult.PostUrl;
                }
                else
                {
                    result.ErrorMessage = $"Reply failed: {replyResult.ErrorMessage}";
                }

                await Task.Delay(_settings.DelayBetweenActionsMs);
            }

            // Step 5: Retweet (optional)
            if (_settings.ShouldRetweet)
            {
                var retweetResult = await _service.RetweetAsync(tweetId);
                result.Retweeted = retweetResult.Success;
                await Task.Delay(_settings.DelayBetweenActionsMs);
            }

            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    private static string Truncate(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Length <= maxLength ? text : text.Substring(0, maxLength) + "...";
    }
}
