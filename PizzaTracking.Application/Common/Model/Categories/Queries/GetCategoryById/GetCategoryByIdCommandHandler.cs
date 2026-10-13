using AutoMapper;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Model.Categories.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Queries.GetCategoryById
{
    public class GetCategoryByIdCommandHandler : IRequestHandler<GetCategoryByIdCommend, Result<CategoryDto>>
    {
        private readonly IunitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public GetCategoryByIdCommandHandler(IunitOfWork unitOfWork,IMapper mapper)
        {
            _unitOfWork=unitOfWork;
            _mapper=mapper;
        }

        public async Task<Result<CategoryDto>> Handle(GetCategoryByIdCommend request, CancellationToken cancellationToken)
        {
            var repo = await _unitOfWork.GetRepository<Category>().Query()
                .Where(f => f.Id == request.Id)
                .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.IsActive))
                .FirstOrDefaultAsync(cancellationToken);


            if (repo is null)
                return Result<CategoryDto>.Failure(CategoryErrors.NotFound);

            var categoryDto = _mapper.Map<CategoryDto>(repo);

            return Result<CategoryDto>.Success(categoryDto);
        }
    }
}
