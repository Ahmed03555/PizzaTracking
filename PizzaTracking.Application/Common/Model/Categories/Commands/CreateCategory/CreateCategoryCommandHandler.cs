using MediatR;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Common.Model.Categories.Commands.CreateCategory
{
    internal sealed class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, Result<Guid>>
    {
        private readonly IunitOfWork _unitOfWork;

        public CreateCategoryCommandHandler(IunitOfWork unitOfWork)
        {
            _unitOfWork=unitOfWork;
        }

        public async Task<Result<Guid>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
        {
            var repo = _unitOfWork.GetRepository<Category>();
            var name = request.Name.Trim();

            if (await repo.AnyAsync(c => c.Name == request.Name,cancellationToken))
                return Result<Guid>.Failure(CategoryErrors.NameAlreadyExists);

            var category = new Category
            {
                Name = name,
                Description = request.Description?.Trim()
            };

            await repo.AddAsync(category, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<Guid>.Success(category.Id);
        }
    }
}
