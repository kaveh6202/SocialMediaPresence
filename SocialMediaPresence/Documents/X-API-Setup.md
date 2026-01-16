# X (Twitter) API Setup Guide

This guide explains how to obtain the API credentials needed for the X/Twitter integration.

## Prerequisites

- An X (Twitter) account
- A phone number verified on your account

## Step 1: Create a Developer Account

1. Go to [developer.x.com](https://developer.x.com/)
2. Sign in with your X account
3. Click "Sign up for Free Account" or navigate to the Developer Portal
4. Complete the developer application:
   - Describe your use case
   - Accept the Developer Agreement

## Step 2: Create a Project and App

1. In the Developer Portal, go to **Projects & Apps**
2. Click **+ Create Project**
3. Give your project a name (e.g., "Social Media Presence")
4. Select your use case
5. Give your app a name

## Step 3: Set Up Authentication

1. In your app settings, go to **User authentication settings**
2. Click **Set up**
3. Configure the following:
   - **App permissions**: Select **Read and write**
   - **Type of App**: Select **Web App, Automated App or Bot**
   - **Callback URI**: Enter `http://localhost:3000/callback` (or any valid URL)
   - **Website URL**: Enter your website or `https://example.com`
4. Click **Save**

## Step 4: Generate Access Tokens

1. Go to your app's **Keys and tokens** tab
2. You will find these credentials:

### Consumer Keys (API Key & Secret)
- **API Key** → This is your `ConsumerKey`
- **API Key Secret** → This is your `ConsumerSecret`

Click **Regenerate** if you need new keys.

### Access Token and Secret
1. Under **Authentication Tokens**, find **Access Token and Secret**
2. Click **Generate**
3. Save these values:
   - **Access Token** → This is your `AccessToken`
   - **Access Token Secret** → This is your `AccessTokenSecret`

> **Important**: These tokens are shown only once. Save them immediately!

## Step 5: Configure appsettings.json

Add your credentials to `appsettings.json`:

```json
{
  "Platforms": {
    "X": {
      "ConsumerKey": "your_api_key_here",
      "ConsumerSecret": "your_api_key_secret_here",
      "AccessToken": "your_access_token_here",
      "AccessTokenSecret": "your_access_token_secret_here",
      "BearerToken": "your_bearer_token_here"
    }
  }
}
```

### Credential Usage

| Credential | Used For |
|------------|----------|
| ConsumerKey | OAuth 1.0a - App identification |
| ConsumerSecret | OAuth 1.0a - App authentication |
| AccessToken | OAuth 1.0a - User-level posting, liking, retweeting |
| AccessTokenSecret | OAuth 1.0a - User-level authentication |
| BearerToken | OAuth 2.0 - Read operations (search, timelines, news gathering) |

## API Access Levels

X offers different access levels:

| Level | Price | Tweet Cap | Features |
|-------|-------|-----------|----------|
| Free | $0 | 1,500 posts/month | Post tweets, basic read |
| Basic | $100/month | 3,000 posts/month | More endpoints, higher limits |
| Pro | $5,000/month | 300,000 posts/month | Full API access |

For personal automation, the **Free** tier is usually sufficient.

## Troubleshooting

### "401 Unauthorized" Error
- Verify all 4 credentials are correct
- Regenerate tokens and try again
- Ensure your app has "Read and write" permissions

### "403 Forbidden" Error
- Your app may not have the required permissions
- Check User authentication settings
- Make sure you've completed the OAuth setup

### Rate Limits
- Free tier: 1,500 tweets per month
- If you hit limits, wait or upgrade your plan

## Security Best Practices

1. **Never commit credentials to git** - Add `appsettings.json` to `.gitignore`
2. **Use environment variables in production**
3. **Regenerate tokens** if you suspect they've been compromised
4. **Use separate apps** for development and production

