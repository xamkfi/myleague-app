using System;
using System.Threading;
using System.Threading.Tasks;

namespace Domain.Repositories.Football;

/// <summary>
/// Unit of Work for football database transactions.
/// </summary>
public interface IFootballUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Runs <paramref name="work"/> in one transaction, so it is applied completely or not at all
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default);
}
