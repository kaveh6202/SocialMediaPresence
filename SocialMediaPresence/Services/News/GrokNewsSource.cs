using System.Text.RegularExpressions;
using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;

namespace SocialMediaPresence.Services.News;

public class GrokNewsSource : INewsSource
{
    private readonly XService _xService;
    private readonly int _pollIntervalMs;
    private readonly int _maxPollAttempts;

    public string SourceName => "Grok";

    public GrokNewsSource(XService xService, int pollIntervalMs = 10000, int maxPollAttempts = 10)
    {
        _xService = xService;
        _pollIntervalMs = pollIntervalMs;
        _maxPollAttempts = maxPollAttempts;
    }

    public async Task<List<NewsItem>> FetchNewsAsync(string topic, int count = 10)
    {
        // Step 1: Post a question to Grok
        var query = $"@grok What are the {count} most important recent news about {topic}? Please list them with brief summaries.";
        
        var postResult = await _xService.PostAsync(new PostContent { Text = query });

        if (!postResult.Success || string.IsNullOrEmpty(postResult.PostId))
        {
            return new List<NewsItem>
            {
                new()
                {
                    Title = "Failed to query Grok",
                    Summary = postResult.ErrorMessage ?? "Unknown error",
                    Source = SourceName
                }
            };
        }

        // Step 2: Wait for and fetch Grok's reply
        var grokReply = await WaitForGrokReplyAsync(postResult.PostId);

        if (string.IsNullOrEmpty(grokReply))
        {
            return new List<NewsItem>
            {
                new()
                {
                    Title = "No response from Grok",
                    Summary = "Grok did not reply within the timeout period",
                    Source = SourceName
                }
            };
        }

        // Step 3: Parse the response into NewsItems
        var newsItems = ParseGrokResponse(grokReply, topic);

        return newsItems;
    }

    private async Task<string?> WaitForGrokReplyAsync(string tweetId)
    {
        // Initial wait - give Grok at least 30 seconds to start responding
        Console.WriteLine("Waiting for Grok to respond (this may take 1-2 minutes)...");
        await Task.Delay(30000);

        for (int attempt = 0; attempt < _maxPollAttempts; attempt++)
        {
            try
            {
                // Search for replies to our tweet from Grok
                var searchQuery = $"to:grok conversation_id:{tweetId}";
                var replies = await _xService.SearchTweetsAsync(searchQuery);

                // Look for a reply from Grok (username contains "grok")
                var grokReply = replies.FirstOrDefault(r =>
                    r.Success &&
                    r.Metadata != null &&
                    r.Metadata.ContainsKey("Text"));

                if (grokReply != null && grokReply.Metadata!.TryGetValue("Text", out var textObj))
                {
                    var text = textObj?.ToString();
                    if (!string.IsNullOrEmpty(text) && text.Length > 50) // Grok replies are usually substantial
                    {
                        return text;
                    }
                }

                // Alternative: Check mentions for Grok's reply
                var mentionsQuery = $"from:grok @{await GetCurrentUsernameAsync()}";
                var mentions = await _xService.SearchTweetsAsync(mentionsQuery);

                var recentMention = mentions
                    .Where(m => m.Success && m.PostedAt > DateTime.UtcNow.AddMinutes(-5))
                    .FirstOrDefault();

                if (recentMention?.Metadata?.TryGetValue("Text", out var mentionText) == true)
                {
                    var text = mentionText?.ToString();
                    if (!string.IsNullOrEmpty(text) && text.Length > 50)
                    {
                        return text;
                    }
                }
            }
            catch
            {
                // Continue polling on error
            }

            await Task.Delay(_pollIntervalMs);
        }

        return null;
    }

    private async Task<string> GetCurrentUsernameAsync()
    {
        var (_, username) = await _xService.GetCurrentUserAsync();
        return username ?? "user";
    }

    private List<NewsItem> ParseGrokResponse(string response, string topic)
    {
        var items = new List<NewsItem>();

        // Try to parse numbered list format (e.g., "1. Title - Summary")
        var lines = response.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        var currentItem = new NewsItem { Source = SourceName };
        var numberPattern = new Regex(@"^\d+[\.\)]\s*(.+)$");

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();

            if (string.IsNullOrEmpty(trimmedLine))
                continue;

            var match = numberPattern.Match(trimmedLine);

            if (match.Success)
            {
                // Save previous item if it has content
                if (!string.IsNullOrEmpty(currentItem.Title))
                {
                    items.Add(currentItem);
                }

                // Start new item
                var content = match.Groups[1].Value;

                // Check if it contains a separator like " - " or ": "
                var separatorIndex = content.IndexOf(" - ");
                if (separatorIndex == -1)
                    separatorIndex = content.IndexOf(": ");

                if (separatorIndex > 0)
                {
                    currentItem = new NewsItem
                    {
                        Title = content.Substring(0, separatorIndex).Trim(),
                        Summary = content.Substring(separatorIndex + 2).Trim(),
                        Source = SourceName,
                        PublishedAt = DateTime.UtcNow
                    };
                }
                else
                {
                    currentItem = new NewsItem
                    {
                        Title = content,
                        Summary = "",
                        Source = SourceName,
                        PublishedAt = DateTime.UtcNow
                    };
                }
            }
            else if (!string.IsNullOrEmpty(currentItem.Title))
            {
                // Append to current item's summary
                if (string.IsNullOrEmpty(currentItem.Summary))
                    currentItem.Summary = trimmedLine;
                else
                    currentItem.Summary += " " + trimmedLine;
            }
        }

        // Don't forget the last item
        if (!string.IsNullOrEmpty(currentItem.Title))
        {
            items.Add(currentItem);
        }

        // If parsing failed, create a single item with the raw response
        if (items.Count == 0)
        {
            items.Add(new NewsItem
            {
                Title = $"News about {topic}",
                Summary = response.Length > 500 ? response.Substring(0, 500) + "..." : response,
                Source = SourceName,
                PublishedAt = DateTime.UtcNow
            });
        }

        return items;
    }
}

