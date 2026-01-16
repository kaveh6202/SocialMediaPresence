using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SocialMediaPresence;
using SocialMediaPresence.Configuration;
using SocialMediaPresence.Interfaces;
using SocialMediaPresence.Models;
using SocialMediaPresence.Pipelines;
using SocialMediaPresence.Services;
using SocialMediaPresence.Services.News;

// Auto-create appsettings.json from template if it doesn't exist
var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
var templatePath = Path.Combine(AppContext.BaseDirectory, "appsettings.template.json");

if (!File.Exists(settingsPath))
{
    if (File.Exists(templatePath))
    {
        File.Copy(templatePath, settingsPath);
        Console.WriteLine("Created appsettings.json from template.");
        Console.WriteLine("Please configure your API keys in appsettings.json and restart the application.\n");
    }
    else
    {
        Console.WriteLine("Error: appsettings.template.json not found.");
        Console.WriteLine("Please ensure the template file exists in the application directory.");
        return;
    }
}

// Build configuration
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

// Load configurations
var xAccounts = configuration.GetSection("XAccounts").Get<List<XApiConfig>>() ?? new List<XApiConfig>();
var truthConfig = configuration.GetSection("Platforms:Truth").Get<TruthApiConfig>() ?? new TruthApiConfig();
var instagramConfig = configuration.GetSection("Platforms:Instagram").Get<InstagramApiConfig>() ?? new InstagramApiConfig();
var openRouterConfig = configuration.GetSection("OpenRouter").Get<OpenRouterConfig>() ?? new OpenRouterConfig();
var telegramConfig = configuration.GetSection("Telegram").Get<TelegramConfig>() ?? new TelegramConfig();
var profiles = configuration.GetSection("Profiles").Get<List<SocialProfile>>() ?? new List<SocialProfile>();
var interactionSettings = configuration.GetSection("InteractionSettings").Get<InteractionSettings>() ?? new InteractionSettings();

// Setup DI container
var services = new ServiceCollection();

// Register configs
services.AddSingleton(truthConfig);
services.AddSingleton(instagramConfig);
services.AddSingleton(openRouterConfig);

// Register X service factory
var xServiceFactory = new XServiceFactory(xAccounts);
services.AddSingleton(xServiceFactory);

// Register social media services (use default account for publisher)
if (xAccounts.Any())
{
    services.AddSingleton(sp => xServiceFactory.GetService());
    services.AddSingleton<ISocialMediaService>(sp => xServiceFactory.GetService());
}
services.AddSingleton<ISocialMediaService, TruthService>();
services.AddSingleton<ISocialMediaService, InstagramService>();
services.AddSingleton<SocialMediaPublisher>();

// Register news sources
services.AddSingleton<INewsSource, GrokNewsSource>();
services.AddSingleton<NewsAggregator>();

// Register LLM service
services.AddSingleton<LlmService>();

var serviceProvider = services.BuildServiceProvider();

// Get services
var publisher = serviceProvider.GetRequiredService<SocialMediaPublisher>();
var newsAggregator = serviceProvider.GetRequiredService<NewsAggregator>();
var llmService = serviceProvider.GetRequiredService<LlmService>();

Console.WriteLine("=== Social Media Presence App ===\n");

// Check if we have real credentials
var hasRealCredentials = xAccounts.Any() && !string.IsNullOrEmpty(xAccounts.First().ConsumerKey);

if (hasRealCredentials)
{
    Console.WriteLine("X/Twitter credentials detected.\n");
    Console.WriteLine("Available commands:");
    Console.WriteLine("  1. Post a test tweet");
    Console.WriteLine("  2. Fetch news from Grok");
    Console.WriteLine("  3. Run Content Distribution Pipeline");
    Console.WriteLine("  4. Run Tweet Interaction Pipeline");
    Console.WriteLine("  5. Generate AI response to a tweet");
    Console.WriteLine("  6. Fetch a tweet by URL/ID");
    Console.WriteLine("  7. Reply to a tweet");
    Console.WriteLine("  8. Start Telegram Bot");
    Console.WriteLine("  9. Exit\n");

    Console.Write("Select option (1-9): ");
    var input = Console.ReadLine();

    switch (input)
    {
        case "1":
            await TestPost(publisher);
            break;
        case "2":
            await TestNewsFetch(newsAggregator);
            break;
        case "3":
            await RunContentDistributionPipeline(profiles, publisher);
            break;
        case "4":
            await RunTweetInteractionPipeline(xServiceFactory, llmService, interactionSettings);
            break;
        case "5":
            await GenerateAiResponse(llmService);
            break;
        case "6":
            await FetchTweet(xServiceFactory);
            break;
        case "7":
            await ReplyToTweet(xServiceFactory);
            break;
        case "8":
            await StartTelegramBot(xServiceFactory, llmService, interactionSettings, telegramConfig);
            break;
        case "9":
            Console.WriteLine("Goodbye!");
            break;
        default:
            Console.WriteLine("Invalid option.");
            break;
    }
}
else
{
    Console.WriteLine("No X/Twitter credentials found in appsettings.json");
    Console.WriteLine("Add your credentials to appsettings.json under Platforms:X\n");
}

async Task TestPost(SocialMediaPublisher pub)
{
    Console.Write("\nEnter tweet text: ");
    var text = Console.ReadLine() ?? "Hello from Social Media Presence!";

    var content = new PostContent { Text = text };
    var result = await pub.PublishToAsync("X", content);

    Console.WriteLine($"\n--- Result ---");
    Console.WriteLine($"  Success: {result.Success}");
    if (result.Success)
    {
        Console.WriteLine($"  Post ID: {result.PostId}");
        Console.WriteLine($"  URL: {result.PostUrl}");
    }
    else
    {
        Console.WriteLine($"  Error: {result.ErrorMessage}");
    }
}

async Task TestNewsFetch(NewsAggregator aggregator)
{
    Console.Write("\nEnter topic to search: ");
    var topic = Console.ReadLine() ?? "AI";

    Console.WriteLine($"\nFetching news about '{topic}' from Grok...");
    Console.WriteLine("(This will post a tweet to @grok and wait for a reply)\n");

    var newsContext = await aggregator.FetchFromAsync("Grok", topic, 5);

    Console.WriteLine($"--- News from {newsContext.SourceName} ---");
    Console.WriteLine($"Topic: {newsContext.Topic}");
    Console.WriteLine($"Fetched: {newsContext.FetchedAt:yyyy-MM-dd HH:mm:ss} UTC");
    Console.WriteLine($"Items: {newsContext.ItemCount}\n");

    foreach (var item in newsContext.Items)
    {
        Console.WriteLine($"• {item.Title}");
        if (!string.IsNullOrEmpty(item.Summary))
            Console.WriteLine($"  {item.Summary}");
        Console.WriteLine();
    }

    Console.WriteLine("\n--- Prompt Context ---");
    Console.WriteLine(newsContext.ToPromptContext());
}

async Task RunContentDistributionPipeline(List<SocialProfile> socialProfiles, SocialMediaPublisher pub)
{
    Console.WriteLine("\n=== Content Distribution Pipeline ===\n");

    Console.WriteLine("Configured profiles:");
    foreach (var profile in socialProfiles)
    {
        var status = profile.IsActive ? "✓" : "✗";
        Console.WriteLine($"  {status} {profile.Name} ({profile.Platform}, {profile.Language})");
    }

    Console.WriteLine("\nEnter posts for each language:");
    var posts = new List<LocalizedPost>();

    // Get unique languages from profiles
    var languages = socialProfiles.Select(p => p.Language).Distinct().ToList();

    foreach (var lang in languages)
    {
        Console.Write($"  Post for '{lang}': ");
        var text = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(text))
        {
            posts.Add(new LocalizedPost
            {
                Language = lang,
                Text = text
            });
        }
    }

    if (posts.Count == 0)
    {
        Console.WriteLine("\nNo posts provided. Aborting pipeline.");
        return;
    }

    Console.WriteLine($"\nExecuting pipeline with {posts.Count} posts to {socialProfiles.Count} profiles...\n");

    var pipeline = new ContentDistributionPipeline(socialProfiles, pub, posts);
    var result = await pipeline.ExecuteAsync();

    Console.WriteLine("\n--- Pipeline Result ---");
    Console.WriteLine($"Success: {result.Success}");
    Console.WriteLine($"Executed: {result.ExecutedAt:yyyy-MM-dd HH:mm:ss} UTC");
    Console.WriteLine($"Published: {result.SuccessCount} | Failed: {result.FailureCount}");

    Console.WriteLine("\n--- Logs ---");
    foreach (var log in result.Logs)
    {
        Console.WriteLine(log);
    }
}

async Task RunTweetInteractionPipeline(XServiceFactory factory, LlmService llm, InteractionSettings settings)
{
    Console.WriteLine("\n=== Tweet Interaction Pipeline ===\n");

    Console.WriteLine("Configuration loaded from appsettings.json:");
    Console.WriteLine($"  Account: {settings.AccountName}");
    Console.WriteLine($"  Position: {settings.Position}");
    Console.WriteLine($"  Tone: {settings.Tone}");
    Console.WriteLine($"  Actions: Like={settings.ShouldLike}, Comment={settings.ShouldComment}, Retweet={settings.ShouldRetweet}");
    Console.WriteLine($"  Tweets file: {settings.TweetsFilePath}");

    // Validate account exists
    if (!factory.HasAccount(settings.AccountName))
    {
        Console.WriteLine($"\nError: Account '{settings.AccountName}' not found in configuration.");
        Console.WriteLine($"Available accounts: {string.Join(", ", factory.GetAvailableAccounts())}");
        return;
    }

    var queueService = new TweetQueueService(settings.TweetsFilePath);
    var queueCount = queueService.GetQueueCount();

    Console.WriteLine($"\nTweets in queue: {queueCount}");

    if (queueCount == 0)
    {
        Console.WriteLine("\nNo tweets in queue. Add tweets to the file:");
        Console.WriteLine($"  File: {Path.Combine(AppContext.BaseDirectory, settings.TweetsFilePath)}");
        Console.WriteLine("  Format: One tweet URL or ID per line");
        Console.WriteLine("  Example: https://x.com/user/status/1234567890");
        return;
    }

    Console.WriteLine("\nExecuting pipeline...\n");

    var service = factory.GetService();

    var pipeline = new TweetInteractionPipeline(service, llm, settings);
    var result = await pipeline.ExecuteAsync();

    Console.WriteLine("\n--- Pipeline Result ---");
    Console.WriteLine($"Success: {result.Success}");
    Console.WriteLine($"Executed: {result.ExecutedAt:yyyy-MM-dd HH:mm:ss} UTC");
    Console.WriteLine($"Succeeded: {result.SuccessCount} | Failed: {result.FailureCount}");

    if (result.Results?.ContainsKey("RemainingInQueue") == true)
    {
        Console.WriteLine($"Remaining in queue: {result.Results["RemainingInQueue"]}");
    }

    Console.WriteLine("\n--- Full Logs ---");
    foreach (var log in result.Logs)
    {
        Console.WriteLine(log);
    }
}


async Task GenerateAiResponse(LlmService llm)
{
    Console.WriteLine("\n=== AI Tweet Response Generator ===\n");

    Console.Write("Enter the tweet text to respond to:\n> ");
    var tweet = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(tweet))
    {
        Console.WriteLine("No tweet provided. Aborting.");
        return;
    }

    Console.Write("\nYour position/stance (what you believe, your perspective):\n> ");
    var position = Console.ReadLine() ?? "neutral and informative";

    Console.Write("\nDesired tone (e.g., professional, casual, witty, supportive, critical):\n> ");
    var tone = Console.ReadLine() ?? "professional";

    Console.Write("\nAny additional instructions? (press Enter to skip):\n> ");
    var additionalInstructions = Console.ReadLine();

    Console.WriteLine("\nGenerating response...\n");

    var response = await llm.GenerateTweetResponseAsync(
        tweet,
        position,
        tone,
        string.IsNullOrWhiteSpace(additionalInstructions) ? null : additionalInstructions
    );

    Console.WriteLine("--- Result ---");
    if (response.Success)
    {
        Console.WriteLine($"Generated response:\n");
        Console.WriteLine($"  \"{response.Content}\"");
        Console.WriteLine($"\n  Characters: {response.Content?.Length ?? 0}");
        Console.WriteLine($"  Model: {response.Model}");
        Console.WriteLine($"  Tokens used: {response.TokensUsed}");
    }
    else
    {
        Console.WriteLine($"Error: {response.ErrorMessage}");
    }
}

async Task FetchTweet(XServiceFactory factory)
{
    Console.WriteLine("\n=== Fetch Tweet ===\n");

    Console.Write("Enter tweet URL or ID: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
    {
        Console.WriteLine("No input provided. Aborting.");
        return;
    }

    var tweetId = ExtractTweetId(input);
    Console.WriteLine($"\nFetching tweet {tweetId} ...\n");

    var xService = factory.GetService();
    var result = await xService.GetTweetByIdAsync(tweetId);

    Console.WriteLine("--- Result ---");
    if (result.Success)
    {
        Console.WriteLine($"  Tweet ID: {result.PostId}");
        Console.WriteLine($"  Author: @{result.AuthorUsername}");
        Console.WriteLine($"  Posted: {result.PostedAt:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine($"  URL: {result.PostUrl}");
        Console.WriteLine($"  Likes: {result.LikeCount} | Replies: {result.ReplyCount} | Retweets: {result.ShareCount}");
        
        if (result.Metadata?.ContainsKey("Text") == true)
        {
            Console.WriteLine($"\n  Tweet text:\n  \"{result.Metadata["Text"]}\"");
        }
    }
    else
    {
        Console.WriteLine($"  Error: {result.ErrorMessage}");
    }
}

async Task ReplyToTweet(XServiceFactory factory)
{
    Console.WriteLine("\n=== Reply to Tweet ===\n");

    Console.Write("Enter tweet URL or ID to reply to: ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
    {
        Console.WriteLine("No input provided. Aborting.");
        return;
    }

    var tweetId = ExtractTweetId(input);

    Console.Write("\nEnter your reply text:\n> ");
    var replyText = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(replyText))
    {
        Console.WriteLine("No reply text provided. Aborting.");
        return;
    }

    Console.WriteLine($"\nReplying to tweet {tweetId} ...\n");

    var xService = factory.GetService();
    var content = new PostContent { Text = replyText , Hashtags = ["FreeIran", "JavidShah"] };
    var result = await xService.ReplyAsync(tweetId, content);

    Console.WriteLine("--- Result ---");
    if (result.Success)
    {
        Console.WriteLine($"  Success! Reply posted.");
        Console.WriteLine($"  Reply ID: {result.PostId}");
        Console.WriteLine($"  URL: {result.PostUrl}");
    }
    else
    {
        Console.WriteLine($"  Error: {result.ErrorMessage}");
    }
}

async Task StartTelegramBot(XServiceFactory factory, LlmService llm, InteractionSettings settings, TelegramConfig telegramConfig)
{
    Console.WriteLine("\n=== Telegram Bot ===\n");

    var service = factory.GetService();
    var pipeline = new TweetInteractionPipeline(service, llm, settings);
    var botService = new TelegramBotService(telegramConfig, pipeline);

    using var cts = new CancellationTokenSource();
    
    Console.CancelKeyPress += (sender, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    await botService.StartAsync(cts.Token);
}

string ExtractTweetId(string input)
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
