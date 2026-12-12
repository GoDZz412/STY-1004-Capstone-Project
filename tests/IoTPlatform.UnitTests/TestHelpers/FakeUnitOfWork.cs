using IoTPlatform.Application.Abstractions.Repositories;

namespace IoTPlatform.UnitTests.TestHelpers;

/// <summary>Hand-written fake: counts how many times the service saved.</summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}