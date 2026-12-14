using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PinnedWindowTranslator.Desktop;

public sealed class TranslationClient
{
    private readonly HttpClient _httpClient = new();
    private readonly CredentialStore _credentialStore;
    private readonly AppSettings _settings;

    public TranslationClient(AppSettings settings, CredentialStore credentialStore)
    {
        _settings = settings;
        _credentialStore = credentialStore;
        _httpClient.Timeout = TimeSpan.FromSeconds(Math.Clamp(settings.TimeoutSeconds, 10, 300));
    }

    public async Task<string> TranslateAsync(string input, TranslationMode mode, CancellationToken cancellationToken)
    {
        var apiKey = _credentialStore.Read();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("请先打开设置并保存 API Key。");
        }

        if (string.IsNullOrWhiteSpace(_settings.BaseUrl) || !Uri.TryCreate(_settings.BaseUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException("设置中的 API 地址无效。");
        }

        var endpoint = BuildEndpoint(baseUri);
        var payload = new
        {
            model = _settings.Model,
            temperature = 0.2,
            messages = new[]
            {
                new { role = "system", content = BuildSystemPrompt(mode) },
                new { role = "user", content = input }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"翻译服务返回 {(int)response.StatusCode}。{ExtractError(responseText)}");
        }

        return ExtractAssistantText(responseText);
    }

    private static Uri BuildEndpoint(Uri baseUri)
    {
        var path = baseUri.AbsolutePath.TrimEnd('/');
        if (path.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            return baseUri;
        }

        var builder = new UriBuilder(baseUri)
        {
            Path = path + "/chat/completions"
        };
        return builder.Uri;
    }

    private string BuildSystemPrompt(TranslationMode mode)
    {
        var target = _settings.TargetLanguage == "自动"
            ? "英文输入翻译成中文，中文输入翻译成英文"
            : $"目标语言为{_settings.TargetLanguage}";

        return mode switch
        {
            TranslationMode.EnglishDictionary => $"你是专业英汉词典。对输入的英文单词给出发音、词性、常用义项、例句、搭配和易混淆用法。使用简洁清晰的纯文本回答，不要添加开场白。{target}。",
            TranslationMode.ChineseDictionary => $"你是专业中英词典。对输入的中文词语给出英文对应、词性、常用义项、例句、搭配和语境差异。使用简洁清晰的纯文本回答，不要添加开场白。{target}。",
            _ => $"你是准确的中英翻译助手。只输出译文，可以保留必要的换行和标点，不要解释翻译过程。{target}。"
        };
    }

    private static string ExtractAssistantText(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
        {
            var message = choices[0].GetProperty("message");
            if (message.TryGetProperty("content", out var content))
            {
                if (content.ValueKind == JsonValueKind.String)
                {
                    return content.GetString()?.Trim() ?? string.Empty;
                }

                if (content.ValueKind == JsonValueKind.Array)
                {
                    var parts = content.EnumerateArray()
                        .Where(part => part.TryGetProperty("text", out _))
                        .Select(part => part.GetProperty("text").GetString())
                        .Where(part => !string.IsNullOrWhiteSpace(part));
                    return string.Join("", parts).Trim();
                }
            }
        }

        throw new InvalidOperationException("翻译服务返回中没有可显示的结果。");
    }

    private static string ExtractError(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.Object && error.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? string.Empty;
                }

                return error.ToString();
            }
        }
        catch (JsonException)
        {
        }

        return string.IsNullOrWhiteSpace(json) ? string.Empty : $"{Environment.NewLine}{json[..Math.Min(json.Length, 400)]}";
    }
}
