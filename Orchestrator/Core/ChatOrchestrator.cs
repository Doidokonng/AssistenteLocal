using Orchestrator.Models;
using Orchestrator.Services;

namespace Orchestrator.Core;

public sealed class ChatOrchestrator
{
    private readonly LLMService _llmService;
    private readonly IVozService _vozService;
    private readonly List<ChatMessage> _history = [];
    private string _baseContext;
    private bool _responderEmAudio;
    private const int MaxHistoryMessages = 10;

    public ChatOrchestrator(LLMService llmService, IVozService vozService)
    {
        _llmService = llmService;
        _vozService = vozService;
        _baseContext = ContextLoader.LoadContext();
    }

    public void ReloadContext()
    {
        _baseContext = ContextLoader.LoadContext();
        Console.WriteLine("Contexto recarregado.");
    }

    public void ClearHistory()
    {
        _history.Clear();
        Console.WriteLine("Histórico limpo.");
    }

    public void ToggleAudio()
    {
        _responderEmAudio = !_responderEmAudio;
        Console.WriteLine($"Modo Áudio: {(_responderEmAudio ? "LIGADO" : "DESLIGADO")}");
    }

    private string BuildSystemPrompt() => _responderEmAudio
        ? $"{_baseContext}\n\nRegra de saída: resposta curta e natural para TTS, sem Markdown pesado nem emojis."
        : _baseContext;

    public async Task RunConversationAsync(string userInput, CancellationToken cancellationToken = default)
    {
        _history.Add(new ChatMessage("user", userInput));
        while (_history.Count > MaxHistoryMessages)
            _history.RemoveAt(0);

        var messages = new List<ChatMessage>(_history.Count + 1)
        {
            new("system", BuildSystemPrompt())
        };
        messages.AddRange(_history);

        Console.Write("Assistente: ");
        var responseBuilder = new System.Text.StringBuilder();

        await foreach (string chunk in _llmService.GetChatCompletionsStreamingAsync(
            messages,
            temperature: _responderEmAudio ? 0.75 : 0.4,
            cancellationToken))
        {
            Console.Write(chunk);
            responseBuilder.Append(chunk);
        }

        Console.WriteLine();
        string fullResponse = responseBuilder.ToString();

        if (!string.IsNullOrWhiteSpace(fullResponse))
            _history.Add(new ChatMessage("assistant", fullResponse));

        if (_responderEmAudio)
            await _vozService.FalarAsync(fullResponse, cancellationToken);
    }
}