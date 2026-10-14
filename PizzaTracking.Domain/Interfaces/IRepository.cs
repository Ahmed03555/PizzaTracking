using Microsoft.EntityFrameworkCore.Query;
using PizzaTracking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Interfaces
{
    public interface IRepository<T> where T : BaseEntity
    {
        Task<bool> AnyAsync(Expression<Func<T,bool>> exception,CancellationToken cancellationToken = default);
        Task<T?> GetById(Guid id , CancellationToken cancellationToken = default);
        Task<TResult?> FirstOrDefaultAsync<TResult>(Expression<Func<T,bool>> predicate,Expression<Func<T,TResult>> selector,CancellationToken cancellationToken =default );
        Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

        IQueryable<T>Query();

        Task AddAsync(T entity,CancellationToken cancellationToken = default);

        void Update(T entity);

        void Remove(T entity);
        Task<bool> ExistAsync(Guid id,CancellationToken cancellationToken = default);
    }
}
