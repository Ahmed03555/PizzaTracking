using MediatR;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Common.Model.Categories.Commands.DeleteCategory
{
    public class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand, Result<bool>>
    {
        private readonly IunitOfWork _uintOfWork;

        public DeleteCategoryCommandHandler(IunitOfWork uintOfWork)
        {
            _uintOfWork=uintOfWork;
        }

        public async Task<Result<bool>> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
        {
            var repo = _uintOfWork.GetRepository<Category>();
            var category = await repo.GetById(request.Id, cancellationToken);
            if (category is null)
                return Result<bool>.Failure(CategoryErrors.NotFound);

            repo.Remove(category);
            await _uintOfWork.SaveChangesAsync(cancellationToken);

            return Result<bool>.Success(true);
        }
    }
}
