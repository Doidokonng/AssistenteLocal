using Orchestrator.Core;
using Orchestrator.Services;

using var llmService = new LLMService();
IVozService vozService = new KokoroVozService();
var orchestrator = new ChatOrchestrator(llmService, vozService);

Console.WriteLine("--- AssistenteLocal Iniciado ---");
Console.WriteLine("Comandos: /voz, /recarregar, /limpar, /sair");

while (true)
{
    Console.Write("\nVocê: ");
    string? input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input))
        continue;

    if (input.Equals("/sair", StringComparison.OrdinalIgnoreCase)) break;
    if (input.Equals("/limpar", StringComparison.OrdinalIgnoreCase)) { orchestrator.ClearHistory(); continue; }
    if (input.Equals("/recarregar", StringComparison.OrdinalIgnoreCase)) { orchestrator.ReloadContext(); continue; }
    if (input.Equals("/voz", StringComparison.OrdinalIgnoreCase)) { orchestrator.ToggleAudio(); continue; }

    await orchestrator.RunConversationAsync(input);
}