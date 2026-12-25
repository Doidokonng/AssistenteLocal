using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Orchestrator.Models;

namespace Orchestrator.Services;

public sealed class LLMService : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly bool _ownsClient;
    private readonly string _endpointUrl;
    private readonly string _model;
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public LLMService(
    HttpClient? httpClient = null,
    string endpointUrl = "http://localhost:1234/v1/chat/completions",
    string model = "local-model")
    {
        _ownsClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("text/event-stream"));
        _endpointUrl = endpointUrl;
        _model = model;
    }

    public async IAsyncEnumerable<string> GetChatCompletionsStreamingAsync(
        IReadOnlyList<ChatMessage> messages,
        double temperature = 0.75,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var sanitizedMessages = messages
    .Where(m => !string.IsNullOrWhiteSpace(m.Role) && m.Content is not null)
    .Select(m => new ChatMessage(m.Role.Trim().ToLowerInvariant(), m.Content))
    .ToArray();

        var payload = new
        {
            model = _model,
            messages = sanitizedMessages,
            stream = true,
            temperature
        };

        string json = JsonSerializer.Serialize(payload, SerializerOptions);

        using var request = new HttpRequestMessage(HttpMethod.Post, _endpointUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        using HttpResponseMessage response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            string errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"LM Studio retornou {(int)response.StatusCode} ({response.ReasonPhrase}): {errorBody}");
        }

        response.EnsureSuccessStatusCode();

        await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            string? line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ", StringComparison.Ordinal))
                continue;

            string data = line["data: ".Length..].Trim();
            if (data == "[DONE]")
                break;

            using var doc = JsonDocument.Parse(data);
            JsonElement root = doc.RootElement;
            if (!root.TryGetProperty("choices", out JsonElement choices) || choices.GetArrayLength() == 0)
                continue;

            JsonElement delta = choices[0].GetProperty("delta");
            if (delta.TryGetProperty("content", out JsonElement contentProp) &&
                contentProp.ValueKind == JsonValueKind.String)
            {
                yield return contentProp.GetString()!;
            }
        }
    }

    public void Dispose()
    {
        if (_ownsClient)
            _httpClient.Dispose();
    }
}