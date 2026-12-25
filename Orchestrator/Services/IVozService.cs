namespace Orchestrator.Services;

public interface IVozService
{
    Task FalarAsync(string texto, CancellationToken cancellationToken = default);
}