namespace Orchestrator.Services;

public static class ContextLoader
{
    public static string LoadContext(string fileName = "PROJECT_CONTEXT.md")
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, fileName),
            Path.Combine(Directory.GetCurrentDirectory(), fileName),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", fileName))
        ];

        foreach (string path in candidates)
        {
            if (File.Exists(path))
                return File.ReadAllText(path).Trim();
        }

        return "Você é um assistente pessoal local em português do Brasil, direto e técnico.";
    }
}