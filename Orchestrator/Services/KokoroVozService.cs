using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Orchestrator.Services;

public class KokoroVozService : IVozService
{
    // Ajuste esses caminhos conforme sua estrutura de pastas
    private readonly string _pythonPath = "python"; // Ou o caminho completo do seu python.exe
    private readonly string _scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TTS_Engine", "voz_kokoro.py");

    public async Task FalarAsync(string texto)
    {
        // 1. Limpeza de texto (Remover Markdown, asteriscos, emojis e quebras de linha excessivas)
        string cleanText = CleanTextForTts(texto);

        if (string.IsNullOrWhiteSpace(cleanText)) return;

        // 2. Execução do processo em uma Task separada para não travar a UI/Console
        await Task.Run(() =>
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = _pythonPath,
                    // Passamos o texto como argumento. 
                    // Se o texto tiver aspas, o Windows pode se confundir, por isso o Replace.
                    Arguments = $"\"{_scriptPath}\" \"{cleanText.Replace("\"", "\\\"")}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true, // Não abre uma janela preta do CMD toda vez
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var process = Process.Start(startInfo);
                if (process != null)
                {
                    process.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Erro no TTS]: {ex.Message}");
            }
        });
    }

    private string CleanTextForTts(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        // Remove Markdown: **, ##, _, `
        string cleaned = Regex.Replace(input, @"[*#_`]", "");

        // Remove emojis (simplificado)
        cleaned = Regex.Replace(cleaned, @"[\u2600-\u279F\uE000-\uF8FF\uD83C-\uD83F\u2000-\u3300]", "");

        // Remove quebras de linha duplas e substitui por espaço
        cleaned = Regex.Replace(cleaned, @"\n+", " ");

        return cleaned.Trim();
    }
}
