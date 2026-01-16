using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SocialMediaPresence.Configuration;

namespace SocialMediaPresence.Services;

public class LlmService
{
    private readonly OpenRouterConfig _config;
    private readonly HttpClient _httpClient;

    public LlmService(OpenRouterConfig config)
    {
        _config = config;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", _config.ApiKey);
    }

    /// <summary>
    /// Generates a response to a tweet based on user preferences
    /// </summary>
    /// <param name="tweet">The tweet text to respond to</param>
    /// <param name="position">Your position/stance on the topic</param>
    /// <param name="tone">Desired tone (e.g., "professional", "casual", "witty")</param>
    /// <param name="additionalInstructions">Any additional instructions</param>
    /// <returns>Generated response text</returns>
    public async Task<LlmResponse> GenerateTweetResponseAsync(
        string tweet,
        string position,
        string tone = "professional",
        string? additionalInstructions = null)
    {
        var systemPrompt = BuildSystemPrompt(position, tone, additionalInstructions);
        var userPrompt = $"Generate a response to this tweet:\n\n\"{tweet}\"";

        return await GenerateAsync(systemPrompt, userPrompt);
    }

    /// <summary>
    /// Generates content based on a custom prompt
    /// </summary>
    public async Task<LlmResponse> GenerateAsync(string systemPrompt, string userPrompt, string? model = null)
    {
        try
        {
            var requestBody = new
            {
                model = model ?? _config.Model,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                max_tokens = 120,  // Twitter character limit consideration
                temperature = 0.7
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{_config.BaseUrl}/chat/completions", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return new LlmResponse
                {
                    Success = false,
                    ErrorMessage = $"API error: {response.StatusCode} - {responseContent}"
                };
            }

            var result = JsonSerializer.Deserialize<OpenRouterResponse>(responseContent);
            var generatedText = result?.Choices?.FirstOrDefault()?.Message?.Content;

            if (string.IsNullOrEmpty(generatedText))
            {
                return new LlmResponse
                {
                    Success = false,
                    ErrorMessage = "No content generated"
                };
            }

            return new LlmResponse
            {
                Success = true,
                Content = generatedText.Trim(),
                Model = result?.Model ?? _config.Model,
                TokensUsed = result?.Usage?.TotalTokens ?? 0
            };
        }
        catch (Exception ex)
        {
            return new LlmResponse
            {
                Success = false,
                ErrorMessage = $"Error: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Translates content to a target language
    /// </summary>
    public async Task<LlmResponse> TranslateAsync(string text, string targetLanguage)
    {
        var systemPrompt = $"You are a professional translator. Translate the following text to {targetLanguage}. " +
                          "Keep the tone and style of the original. Only output the translation, nothing else.";

        return await GenerateAsync(systemPrompt, text);
    }

    private string BuildSystemPrompt(string position, string tone, string? additionalInstructions)
    {
        var sb = new StringBuilder();

        sb.AppendLine("You are a social media expert crafting engaging responses to tweets.");
        sb.AppendLine();
        sb.AppendLine($"Your position/stance: {position}");
        sb.AppendLine();
        sb.AppendLine($"Tone: {tone}");
        sb.AppendLine();
        sb.AppendLine("Guidelines:");
        sb.AppendLine("- Keep responses under 120 characters (Twitter limit)");
        sb.AppendLine("- Be engaging and encourage further discussion");
        sb.AppendLine("- Stay true to the specified position");
        sb.AppendLine("- Match the specified tone");
        sb.AppendLine("- Do not use hashtags unless specifically asked");
        sb.AppendLine("- Output ONLY the response text, nothing else");

        if (!string.IsNullOrWhiteSpace(additionalInstructions))
        {
            sb.AppendLine();
            sb.AppendLine($"Additional instructions: {additionalInstructions}");
        }

        return sb.ToString();
    }
}

public class LlmResponse
{
    public bool Success { get; set; }
    public string? Content { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Model { get; set; }
    public int TokensUsed { get; set; }
}

// OpenRouter API response models
internal class OpenRouterResponse
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("choices")]
    public List<Choice>? Choices { get; set; }

    [JsonPropertyName("usage")]
    public Usage? Usage { get; set; }
}

internal class Choice
{
    [JsonPropertyName("message")]
    public Message? Message { get; set; }
}

internal class Message
{
    [JsonPropertyName("role")]
    public string? Role { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}

internal class Usage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }

    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; set; }

    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; set; }
}

