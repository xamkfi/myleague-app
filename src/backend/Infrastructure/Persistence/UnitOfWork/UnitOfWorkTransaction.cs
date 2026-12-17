using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MyLeague.Infrastructure.Persistence.UnitOfWork;

/// <summary>
/// Runs work that mixes bulk statements and tracked changes as one transaction.
/// </summary>
internal static class UnitOfWorkTransaction
{
    public static async Task ExecuteAsync(
        DbContext dbContext,
        Func<CancellationToken, Task> work,
        CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsRelational())
        {
            await work(cancellationToken);
            return;
        }

        // Retry on failure requires a user transaction to run inside the execution strategy. A retry
        // starts from a clean change tracker so the work loads its entities again.
        IExecutionStrategy strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(
            async token =>
            {
                dbContext.ChangeTracker.Clear();
                await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(token);
                await work(token);
                await transaction.CommitAsync(token);
            },
            cancellationToken);
    }
}
