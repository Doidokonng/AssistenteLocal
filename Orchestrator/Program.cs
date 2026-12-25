using Orchestrator.Core;
using Orchestrator.Services;

var llmService = new LLMService();
var vozService = new KokoroVozService();
var orchestrator = new ChatOrchestrator(llmService, vozService);

Console.WriteLine("--- AssistenteLocal Iniciado ---");
Console.WriteLine("Comandos: /voz, /recarregar, /limpar, /sair");
Console.WriteLine("--------------------------------");

while (true)
{
    Console.Write("\nVocê: ");
    var input = Console.ReadLine();

    if (string.IsNullOrEmpty(input)) continue;

    if (input.ToLower() == "/sair") break;
    if (input.ToLower() == "/limpar") { orchestrator.ClearHistory(); continue; }
    if (input.ToLower() == "/recarregar") { orchestrator.ReloadContext(); continue; }
    if (input.ToLower() == "/voz") { orchestrator.ToggleAudio(); continue; }

    await orchestrator.RunConversationAsync(input);
}
