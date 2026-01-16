# Social Media Presence

An automated social media engagement platform with AI-powered content generation. This tool helps you maintain an active presence on social media by automatically interacting with posts using AI-generated responses.

## Features

- **AI-Powered Responses**: Generate contextual replies to tweets using OpenRouter LLMs
- **Automated Interactions**: Like, comment, and retweet posts automatically
- **Telegram Bot Integration**: Send Twitter URLs via Telegram and the bot will interact with them
- **Multi-Account Support**: Configure multiple X/Twitter accounts
- **Configurable Tone & Position**: Customize the AI's stance and writing style
- **Hashtag Support**: Automatically append hashtags to your responses

## Quick Start

1. Clone the repository
2. Run the application - it will create `appsettings.json` from the template
3. Configure your API keys in `appsettings.json`
4. Run again and select your desired option

```bash
cd SocialMediaPresence
dotnet run
```

## Configuration

On first run, `appsettings.json` is automatically created from `appsettings.template.json`. You'll need to configure:

- **X/Twitter API credentials** - For posting and interacting with tweets
- **OpenRouter API key** - For AI-powered response generation
- **Telegram Bot Token** - For the Telegram bot interface (optional)

---

## Setting Up X (Twitter) API

### Step 1: Create a Developer Account

1. Go to [Twitter Developer Portal](https://developer.twitter.com/en/portal/dashboard)
2. Sign in with your Twitter account
3. Apply for developer access if you haven't already

### Step 2: Create a Project and App

1. Click **"Create Project"**
2. Give your project a name and description
3. Select your use case
4. Create an App within the project

### Step 3: Configure App Permissions

1. Go to your App's **Settings**
2. Under **User authentication settings**, click **Set up**
3. Select **"Read and write"** permissions
4. Set App Type to **"Web App, Automated App or Bot"**
5. Add a Callback URL (can be `https://localhost` for personal use)
6. Save changes

### Step 4: Generate Keys and Tokens

1. Go to **Keys and Tokens** tab
2. Generate/regenerate the following:
   - **Consumer Key** (API Key)
   - **Consumer Secret** (API Secret)
   - **Access Token**
   - **Access Token Secret**
   - **Bearer Token**

> **Important**: After changing app permissions, you MUST regenerate Access Token and Access Token Secret. Old tokens retain their original permissions.

### Step 5: Add to Configuration

```json
"XAccounts": [
  {
    "Name": "default",
    "ConsumerKey": "your-consumer-key",
    "ConsumerSecret": "your-consumer-secret",
    "AccessToken": "your-access-token",
    "AccessTokenSecret": "your-access-token-secret",
    "BearerToken": "your-bearer-token"
  }
]
```

### Twitter API Pricing

- **Free Tier**: 1,500 tweets/month, basic read access
- **Basic Tier** ($100/month): Full read/write access, more endpoints
- **Pro Tier** ($5,000/month): Higher limits, full archive search

---

## Setting Up OpenRouter

OpenRouter provides access to various LLMs (GPT-4, Claude, Llama, etc.) through a single API.

### Step 1: Create an Account

1. Go to [OpenRouter](https://openrouter.ai/)
2. Click **"Sign In"** and create an account (Google/GitHub OAuth available)

### Step 2: Add Credits

1. Go to **"Credits"** in your dashboard
2. Add funds to your account (pay-as-you-go pricing)
3. Most models cost $0.001 - $0.01 per 1K tokens

### Step 3: Generate API Key

1. Go to **"Keys"** in your dashboard
2. Click **"Create Key"**
3. Give it a name and copy the key

### Step 4: Add to Configuration

```json
"OpenRouter": {
  "ApiKey": "sk-or-v1-your-api-key-here",
  "Model": "openai/gpt-4o-mini"
}
```

### Recommended Models

| Model | Cost | Best For |
|-------|------|----------|
| `openai/gpt-4o-mini` | $0.15/1M tokens | Fast, cost-effective |
| `openai/gpt-4o` | $2.50/1M tokens | Higher quality |
| `anthropic/claude-3-haiku` | $0.25/1M tokens | Fast, good quality |
| `anthropic/claude-3-sonnet` | $3/1M tokens | Best quality |

---

## Setting Up Telegram Bot

### Step 1: Create a Bot with BotFather

1. Open Telegram and search for [@BotFather](https://t.me/BotFather)
2. Send `/newbot` command
3. Choose a name for your bot (e.g., "My Tweet Bot")
4. Choose a username (must end with `bot`, e.g., `my_tweet_bot`)
5. BotFather will give you a **Bot Token**

### Step 2: Add to Configuration

```json
"Telegram": {
  "BotToken": "1234567890:ABCdefGHIjklMNOpqrsTUVwxyz"
}
```

### Step 3: Start the Bot

1. Run the application
2. Select option **8. Start Telegram Bot**
3. Send a Twitter URL to your bot
4. The bot will interact with the tweet and reply with results

### Bot Commands

Simply send a Twitter/X URL to the bot:
```
https://x.com/username/status/1234567890
```

The bot will:
1. Fetch the original tweet
2. Generate an AI response
3. Like the tweet
4. Post a reply
5. Send you a summary

---

## Interaction Settings

Configure how the AI responds in `appsettings.json`:

```json
"InteractionSettings": {
  "Position": "Your stance or viewpoint on topics",
  "Tone": "professional, casual, urgent, etc.",
  "AdditionalInstructions": "Extra instructions for the AI",
  "Hashtags": ["#YourHashtag1", "#YourHashtag2"],
  "ShouldLike": true,
  "ShouldComment": true,
  "ShouldRetweet": false,
  "DelayBetweenActionsMs": 3000
}
```

---

## Menu Options

1. **Post a test tweet** - Post a simple tweet
2. **Fetch news from Grok** - Query Grok for news (experimental)
3. **Run Content Distribution Pipeline** - Distribute content to multiple profiles
4. **Run Tweet Interaction Pipeline** - Process tweets from file queue
5. **Generate AI response** - Generate a response without posting
6. **Fetch a tweet by URL/ID** - View tweet details
7. **Reply to a tweet** - Manually reply to a tweet
8. **Start Telegram Bot** - Run the Telegram bot
9. **Exit**

---

## File Structure

```
SocialMediaPresence/
├── Configuration/       # Config classes
├── Interfaces/          # Service interfaces
├── Models/              # Data models
├── Pipelines/           # Workflow pipelines
├── Services/            # Service implementations
│   ├── XService.cs      # Twitter API integration
│   ├── LlmService.cs    # OpenRouter integration
│   └── TelegramBotService.cs
├── appsettings.json     # Your config (gitignored)
├── appsettings.template.json  # Config template
└── tweets.txt           # Tweet queue for batch processing
```

---

## License

MIT License - Use at your own risk. Be mindful of platform Terms of Service.

## Disclaimer

This tool is for educational purposes. Automated interactions may violate platform Terms of Service. Use responsibly and in compliance with all applicable rules and regulations.

