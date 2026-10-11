using Microsoft.EntityFrameworkCore.Storage;
using PizzaTracking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Domain.Interfaces
{
    public interface IunitOfWork
    {
        IRepository<TEntity> GetRepository<TEntity>() where TEntity : BaseEntity;

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        Task BeginTransaction(CancellationToken cancellationToken = default);

        Task CommeitTransation(CancellationToken cancellationToken = default);
        Task RollbackTransaction(CancellationToken cancellationToken = default);

    }
}
