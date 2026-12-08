using LogicSimulator.Core.Models;
using LogicSimulator.Data.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LogicSimulator.Data.Repositories;

/// <summary>
/// Реализация хранилища на EF Core + SQLite.
/// Один экземпляр репозитория рассчитан на всё время работы приложения.
/// </summary>
public sealed class CircuitRepository : ICircuitRepository
{
    private readonly Func<CircuitDbContext> _contextFactory;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private volatile bool _initialized;

    public CircuitRepository(string databasePath)
        : this(CreateFactory(databasePath))
    {
    }

    /// <summary>Конструктор для тестов: позволяет передать собственную фабрику контекста.</summary>
    public CircuitRepository(Func<CircuitDbContext> contextFactory)
    {
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
    }

    private static Func<CircuitDbContext> CreateFactory(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("Не задан путь к файлу базы данных.", nameof(databasePath));
        }

        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Pooling = false
        }.ToString();

        return () =>
        {
            var options = new DbContextOptionsBuilder<CircuitDbContext>()
                .UseSqlite(connectionString)
                .Options;
            return new CircuitDbContext(options);
        };
    }

    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        await _initLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized)
            {
                return;
            }

            await using var context = _contextFactory();
            await context.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);
            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<IReadOnlyList<CircuitSummary>> GetSummariesAsync(CancellationToken cancellationToken = default)
    {
        await EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        await using var context = _contextFactory();
        return await context.Circuits
            .AsNoTracking()
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Select(c => new CircuitSummary(c.Id, c.Name, c.UpdatedAtUtc, c.Elements.Count))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Circuit?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        await using var context = _contextFactory();
        var record = await context.Circuits
            .AsNoTracking()
            .Include(c => c.Elements)
            .Include(c => c.Connections)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            .ConfigureAwait(false);

        return record is null ? null : CircuitMapper.ToDomain(record);
    }

    public async Task<Circuit?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        await EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        await using var context = _contextFactory();
        var record = await context.Circuits
            .AsNoTracking()
            .Include(c => c.Elements)
            .Include(c => c.Connections)
            .OrderByDescending(c => c.UpdatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return record is null ? null : CircuitMapper.ToDomain(record);
    }

    public async Task SaveAsync(Circuit circuit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(circuit);

        var name = circuit.Name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException("Имя схемы не может быть пустым.", nameof(circuit));
        }

        if (name.Length > 200)
        {
            throw new ArgumentException("Имя схемы не может быть длиннее 200 символов.", nameof(circuit));
        }

        await EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        await using var context = _contextFactory();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var now = DateTime.UtcNow;
        var existing = await context.Circuits
            .Include(c => c.Elements)
            .Include(c => c.Connections)
            .SingleOrDefaultAsync(c => c.Name == name, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            context.Circuits.Remove(existing);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        var record = new CircuitRecord
        {
            Name = name,
            CreatedAtUtc = existing?.CreatedAtUtc ?? now,
            UpdatedAtUtc = now
        };

        CircuitMapper.Apply(circuit, record);
        context.Circuits.Add(record);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        await using var context = _contextFactory();
        var record = await context.Circuits
            .Include(c => c.Elements)
            .Include(c => c.Connections)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            .ConfigureAwait(false);

        if (record is null)
        {
            return;
        }

        context.Circuits.Remove(record);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
