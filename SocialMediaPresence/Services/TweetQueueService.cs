using SocialMediaPresence.Models;

namespace SocialMediaPresence.Services;

public class TweetQueueService
{
    private readonly string _filePath;

    public TweetQueueService(string filePath)
    {
        _filePath = Path.Combine(AppContext.BaseDirectory, filePath);
    }

    public List<TweetInteraction> LoadTweets()
    {
        var tweets = new List<TweetInteraction>();

        if (!File.Exists(_filePath))
        {
            return tweets;
        }

        var lines = File.ReadAllLines(_filePath);

        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            // Skip empty lines and comments
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                continue;

            // Format: Just tweet URL or ID per line
            var tweetId = ExtractTweetId(trimmed);

            tweets.Add(new TweetInteraction
            {
                TweetId = tweetId,
                TweetUrl = trimmed.Contains("http") ? trimmed : null
            });
        }

        return tweets;
    }

    public void RemoveTweet(string tweetId)
    {
        if (!File.Exists(_filePath))
            return;

        var lines = File.ReadAllLines(_filePath);
        var updatedLines = new List<string>();

        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            // Keep comments and empty lines
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
            {
                updatedLines.Add(line);
                continue;
            }

            // Check if this line contains the tweet ID
            var parts = trimmed.Split('|', 2);
            var lineTweetId = ExtractTweetId(parts[0].Trim());

            if (lineTweetId != tweetId)
            {
                updatedLines.Add(line);
            }
        }

        File.WriteAllLines(_filePath, updatedLines);
    }

    public int GetQueueCount()
    {
        if (!File.Exists(_filePath))
            return 0;

        return File.ReadAllLines(_filePath)
            .Count(line => !string.IsNullOrWhiteSpace(line) && !line.TrimStart().StartsWith("#"));
    }

    private string ExtractTweetId(string input)
    {
        if (!input.Contains("/"))
            return input.Trim();

        var parts = input.Split('/');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] == "status" && i + 1 < parts.Length)
            {
                var id = parts[i + 1].Split('?')[0];
                return id.Trim();
            }
        }

        return input.Trim();
    }
}

