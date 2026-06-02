using Chatbot.Backend.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using static System.Net.WebRequestMethods;

namespace Chatbot.Backend.Services
{
    public class OpenAiService
    {
        private readonly AzureOpenAiOptions? _options;
        private readonly HttpClient _httpClient;
        private readonly ILogger<OpenAiService> _logger;
        public OpenAiService(IOptions<AzureOpenAiOptions> options, ILogger<OpenAiService> logger)
        {
            _options = options.Value;
            _httpClient = new HttpClient();
            _logger = logger;
            if (!string.IsNullOrEmpty(_options.ApiKey))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            }
        }
        public async Task<string> GenerateCompletionAsync(string prompt)
        {
            if (string.IsNullOrEmpty(_options?.Endpoint) || string.IsNullOrEmpty(_options?.ApiKey))
            {
                 return "OpenAI not configured.Set AzureOpenAI:Apikey and Endpoint in appsettings or env vars";
            }
            var deployment = _options.DeploymentName ?? "gpt-deployment";
            var url = $"{_options.Endpoint.TrimEnd('/')}/openai/deployments/{deployment}/chat/completions?api-version=2023-05-15";
            var payload = new
            {
                messages = new[]
                {
                    new { role = "system", content = "Eres un asistente que responda de forma concisa en español" },
                    new { role = "user", content = prompt }
                },
                max_tokens = 512,
                temperature = 0.2
            };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var resp = await _httpClient.PostAsync(url, content);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync();
                _logger.LogWarning("OpenIA completion request failed:{status}-{Body}", resp.StatusCode, body);
                return $"OpenAI request failed: {resp.StatusCode}: {body}";
            }
            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
            {
                var firstChoice = choices[0];
                if (firstChoice.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var contentProp))
                {
                    return contentProp.GetString() ?? string.Empty;
                }
                if (firstChoice.TryGetProperty("text", out var textProp))
                {
                    return textProp.GetString() ?? string.Empty;
                }
            }
            return string.Empty;
        }
        public async Task<float[]> GetEmbeddingsAsync(string text)
        {
            if (string.IsNullOrEmpty(_options?.Endpoint) || string.IsNullOrEmpty(_options?.ApiKey))
                return Array.Empty<float>();

            var deployment = _options.EmbeddingDeploymentName ?? "text-embedding-3-small";
            var url = $"{_options.Endpoint.TrimEnd('/')}/openai/deployments/{deployment}/embeddings?api-version=2023-05-15";

            var payload = new { input = text };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var resp = await _httpClient.PostAsync(url, content);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync();
                _logger.LogWarning("OpenAI embeddings request failed: {Status} - {Body}", resp.StatusCode, body);
                return Array.Empty<float>();
            }

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            if (doc.RootElement.TryGetProperty("data", out var dataArr) && dataArr.GetArrayLength() > 0)
            {
                var embeddingEl = dataArr[0].GetProperty("embedding");
                var list = new List<float>();
                foreach (var item in embeddingEl.EnumerateArray()) list.Add(item.GetSingle());
                return list.ToArray();
            }

            return Array.Empty<float>();
        }
    }
}
