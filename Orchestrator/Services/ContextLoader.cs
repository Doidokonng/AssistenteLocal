using System.IO;

namespace Orchestrator.Services;

public class ContextLoader
{
    public static string LoadContext(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return "Você é um assistente pessoal útil.";
        }
        return File.ReadAllText(filePath);
    }
}

