using Microsoft.EntityFrameworkCore;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Interfaces;
using PizzaTracking.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Infrastructure.Repositories
{
    internal class Repository<T> : IRepository<T> where T : BaseEntity
    {
        private readonly AppDbContext _dbContext;
        private readonly DbSet<T> dbset;

        public Repository(AppDbContext dbContext)
        {
            _dbContext=dbContext;
            dbset= dbContext.Set<T>();
        }

        public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            await dbset.AddAsync(entity, cancellationToken);

        }

        public async Task<bool> AnyAsync(Expression<Func<T, bool>> exception, CancellationToken cancellationToken = default)
        {
            return await dbset.AnyAsync(exception, cancellationToken);
        }

        public async Task<bool> ExistAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await dbset.AnyAsync(e => e.Id == id, cancellationToken);
        }

        public async Task<TResult?> FirstOrDefaultAsync<TResult>(Expression<Func<T, bool>> predicate, Expression<Func<T, TResult>> selector, CancellationToken cancellationToken = default)
        {
            return await dbset.AsNoTracking().Where(predicate).Select(selector).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await dbset.ToListAsync(cancellationToken);
        }

        public async Task<T?> GetById(Guid id, CancellationToken cancellationToken = default)
        {
            return await dbset.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        }

        public IQueryable<T> Query()
        {
           return  dbset.AsQueryable();
        }

        public void Remove(T entity)
        {
            dbset.Remove(entity);
        }

        public void Update(T entity)
        {
            dbset.Update(entity);
        }


    }
}
