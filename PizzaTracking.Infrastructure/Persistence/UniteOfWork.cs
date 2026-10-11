using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Interfaces;
using PizzaTracking.Infrastructure.Repositories;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Infrastructure.Persistence
{
    internal class UniteOfWork : IunitOfWork
    {
        private readonly AppDbContext _dbContext;
        private readonly Dictionary<Type, object> _repositories = [];
        private IDbContextTransaction? _transaction;

        public UniteOfWork(AppDbContext dbContext)
        {
            _dbContext=dbContext;
        }

        public async Task BeginTransaction(CancellationToken cancellationToken = default)
        {
             _transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        public async Task CommeitTransation(CancellationToken cancellationToken = default)
        {
            if (_transaction is null)
                return;
            await _transaction.CommitAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;

        }

        public IRepository<TEntity> GetRepository<TEntity>() where TEntity : BaseEntity
        {
            var type = typeof(TEntity);
            if(_repositories.TryGetValue(type,out var repository))
            {
                return (IRepository<TEntity>)repository;
            }
            var repo = new Repository<TEntity>(_dbContext);
            _repositories[type] = repo;
            return repo;
        }

        public async Task RollbackTransaction(CancellationToken cancellationToken = default)
        {
            if (_transaction is null)
                return;
            await _transaction.RollbackAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        public  Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return  _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
