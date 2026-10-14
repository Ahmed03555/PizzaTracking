using MediatR;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Commands.UpdateCategory
{
    public class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, Result<Guid>>
    {
        private readonly IunitOfWork _uniteOfWork;

        public UpdateCategoryCommandHandler(IunitOfWork uniteOfWork)
        {
            _uniteOfWork=uniteOfWork;
        }

        public async Task<Result<Guid>> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
        {
           
            #region GetCategory

            var repo =  _uniteOfWork.GetRepository<Category>();

            var Category = await repo.GetById(request.Id, cancellationToken);

            if (Category is null)
                return Result<Guid>.Failure(CategoryErrors.NotFound);

            #endregion

            #region checkName

            if(request.Name is not null)
            {
                var name = request.Name.Trim();

                if (await repo.AnyAsync(c => c.Id != request.Id && name == request.Name, cancellationToken))
                    return Result<Guid>.Failure(CategoryErrors.NameAlreadyExists);

                Category.Name = request.Name;
            }
            #endregion

            if(request.Description is not null)
               Category.Description = request.Description.Trim();
            

            if (request.IsActive is not null)
                Category.IsActive = request.IsActive.Value;

            await _uniteOfWork.SaveChangesAsync(cancellationToken);

            return Result<Guid>.Success(Category.Id);

        }
    }
}
