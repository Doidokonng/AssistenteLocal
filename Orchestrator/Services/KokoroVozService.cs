using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Orchestrator.Services;

public sealed class KokoroVozService : IVozService
{
    private readonly string _pythonExecutable;
    private readonly string _cliScriptPath;

    private static readonly Regex MarkdownRegex = new(@"[*_#`~]+", RegexOptions.Compiled);
    private static readonly Regex EmojiRegex = new(@"[\u2600-\u27BF\uE000-\uF8FF\uD83C-\uDBFF\uDC00-\uDFFF]", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    public KokoroVozService(string? pythonExecutable = null, string? cliScriptPath = null)
    {
        _pythonExecutable = pythonExecutable
            ?? @"C:\Users\deivi\AssistenteLocal\.venv\Scripts\python.exe";
        _cliScriptPath = cliScriptPath
            ?? Path.Combine(AppContext.BaseDirectory, "TTS_Engine", "falar_cli.py");
    }

    public async Task FalarAsync(string texto, CancellationToken cancellationToken = default)
    {
        string cleanText = CleanTextForTts(texto);
        if (string.IsNullOrWhiteSpace(cleanText))
            return;

        if (!File.Exists(_pythonExecutable) || !File.Exists(_cliScriptPath))
        {
            Console.WriteLine("[TTS] Executável Python ou falar_cli.py não encontrado.");
            return;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _pythonExecutable,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add(_cliScriptPath);
        startInfo.ArgumentList.Add(cleanText);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        Task<string> stdOutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stdErrTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);
        string stdErr = await stdErrTask;
        _ = await stdOutTask;

        if (process.ExitCode != 0)
            Console.WriteLine($"[TTS] Falha (exit {process.ExitCode}): {stdErr.Trim()}");
    }

    private static string CleanTextForTts(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        string cleaned = MarkdownRegex.Replace(input, " ");
        cleaned = EmojiRegex.Replace(cleaned, " ");
        cleaned = WhitespaceRegex.Replace(cleaned, " ").Trim();
        return cleaned;
    }
}