using LMS.Application.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace LMS.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = [];

    public IRepository<TEntity> Repository<TEntity>() where TEntity : class
    {
        if (_repositories.TryGetValue(typeof(TEntity), out var repository))
            return (IRepository<TEntity>)repository;

        var created = new Repository<TEntity>(context);
        _repositories.Add(typeof(TEntity), created);
        return created;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        new EfUnitOfWorkTransaction(await context.Database.BeginTransactionAsync(cancellationToken));

    private sealed class EfUnitOfWorkTransaction(IDbContextTransaction transaction) : IUnitOfWorkTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default)
            => transaction.CommitAsync(cancellationToken);
        public Task RollbackAsync(CancellationToken cancellationToken = default) 
            => transaction.RollbackAsync(cancellationToken);
        public ValueTask DisposeAsync()
            => transaction.DisposeAsync();
    }
}
