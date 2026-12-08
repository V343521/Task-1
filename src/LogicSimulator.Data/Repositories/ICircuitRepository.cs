using LogicSimulator.Core.Models;

namespace LogicSimulator.Data.Repositories;

/// <summary>
/// Абстракция хранилища схем (паттерн Repository).
/// UI не знает про EF Core и SQLite.
/// </summary>
public interface ICircuitRepository
{
    Task EnsureCreatedAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CircuitSummary>> GetSummariesAsync(CancellationToken cancellationToken = default);

    Task<Circuit?> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<Circuit?> GetLatestAsync(CancellationToken cancellationToken = default);

    /// <summary>Сохраняет схему; при совпадении имени существующая схема перезаписывается.</summary>
    Task SaveAsync(Circuit circuit, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
