using Orchestrator.Models;
using Orchestrator.Services;

namespace Orchestrator.Core;

public class ChatOrchestrator
{
    private readonly LLMService _llmService;
    private readonly IVozService _vozService;
    private List<ChatMessage> _history = new();
    private string _systemPrompt;
    private bool _responderEmAudio = false;
    private const int MaxHistory = 10; // Limite simples para evitar estourar contexto

    public ChatOrchestrator(LLMService llmService, IVozService vozService)
    {
        _llmService = llmService;
        _vozService = vozService;
        _systemPrompt = ContextLoader.LoadContext("PROJECT_CONTEXT.md");
    }

    public void ReloadContext()
    {
        _systemPrompt = ContextLoader.LoadContext("PROJECT_CONTEXT.md");
        Console.WriteLine("Contexto recarregado com sucesso.");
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

    public async Task RunConversationAsync(string userInput)
    {
        // Adiciona mensagem do usuário ao histórico
        _history.Add(new ChatMessage("user", userInput));

        // Mantém o histórico dentro do limite (Removendo os mais antigos)
        if (_history.Count > MaxHistory) _history.RemoveAt(0);

        // Prepara a lista de mensagens para a API (System Prompt + Histórico)
        var requestMessages = new List<ChatMessage> { new ChatMessage("system", _systemPrompt) };
        requestMessages.AddRange(_history);

        Console.Write("Assistente: ");
        string fullResponse = "";

        await foreach (var chunk in _llmService.GetChatCompletionsStreamingAsync(requestMessages))
        {
            Console.Write(chunk);
            fullResponse += chunk;
        }

        Console.WriteLine();
        _history.Add(new ChatMessage("assistant", fullResponse));

        if (_responderEmAudio)
        {
            // Remove Markdown básico antes de falar (Regra do Kokoro)
            var cleanText = System.Text.RegularExpressions.Regex.Replace(fullResponse, @"[*#_`]", "");
            await _vozService.FalarAsync(cleanText);
        }
    }
}
