using System.Text.RegularExpressions;
using SocialMediaPresence.Configuration;
using SocialMediaPresence.Pipelines;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace SocialMediaPresence.Services;

public class TelegramBotService
{
    private readonly TelegramConfig _config;
    private readonly TweetInteractionPipeline _pipeline;
    private TelegramBotClient? _botClient;
    
    // Regex to match Twitter/X URLs
    private static readonly Regex TwitterUrlRegex = new(
        @"https?://(?:www\.)?(?:twitter\.com|x\.com)/\w+/status/(\d+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    public TelegramBotService(TelegramConfig config, TweetInteractionPipeline pipeline)
    {
        _config = config;
        _pipeline = pipeline;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_config.BotToken) || _config.BotToken == "YOUR_BOT_TOKEN")
        {
            Console.WriteLine("Error: Telegram bot token not configured in appsettings.json");
            return;
        }

        _botClient = new TelegramBotClient(_config.BotToken);

        var me = await _botClient.GetMe(cancellationToken);
        Console.WriteLine($"Telegram bot started: @{me.Username}");
        Console.WriteLine("Send a Twitter/X URL to interact with it.");
        Console.WriteLine("Press Ctrl+C to stop.\n");

        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = [UpdateType.Message]
        };

        _botClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandleErrorAsync,
            receiverOptions: receiverOptions,
            cancellationToken: cancellationToken
        );

        // Keep running until cancelled
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine("\nBot stopped.");
        }
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        if (update.Message is not { Text: { } messageText } message)
            return;

        var chatId = message.Chat.Id;
        var messageId = message.MessageId;

        Console.WriteLine($"Received message from {message.From?.Username ?? "unknown"}: {messageText}");

        // Try to extract Twitter URL
        var match = TwitterUrlRegex.Match(messageText);
        
        if (!match.Success)
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: "Please send a valid Twitter/X URL.\nExample: https://x.com/user/status/1234567890",
                replyParameters: new ReplyParameters { MessageId = messageId },
                cancellationToken: cancellationToken
            );
            return;
        }

        var tweetId = match.Groups[1].Value;
        Console.WriteLine($"Processing tweet: {tweetId}");

        // Send processing message
        var processingMsg = await botClient.SendMessage(
            chatId: chatId,
            text: "⏳ Processing tweet...",
            replyParameters: new ReplyParameters { MessageId = messageId },
            cancellationToken: cancellationToken
        );

        try
        {
            // Process the tweet
            var result = await _pipeline.ProcessSingleTweetAsync(tweetId);

            // Format and send result
            var responseText = result.ToFormattedString();

            await botClient.EditMessageText(
                chatId: chatId,
                messageId: processingMsg.MessageId,
                text: responseText,
                cancellationToken: cancellationToken
            );

            Console.WriteLine($"Tweet {tweetId} processed: Success={result.Success}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing tweet {tweetId}: {ex.Message}");

            await botClient.EditMessageText(
                chatId: chatId,
                messageId: processingMsg.MessageId,
                text: $"❌ Error: {ex.Message}",
                cancellationToken: cancellationToken
            );
        }
    }

    private Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        Console.WriteLine($"Telegram bot error: {exception.Message}");
        return Task.CompletedTask;
    }
}

