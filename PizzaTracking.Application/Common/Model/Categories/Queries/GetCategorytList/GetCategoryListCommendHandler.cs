using AutoMapper;
using MediatR;
using PizzaTracking.Application.Common.Model.Categories.Common;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Queries.GetCategorytList
{
    public class GetCategoryListCommendHandler : IRequestHandler<GetCategoryListCommend, Result<List<CategoryDto>>>
    {
        private readonly IunitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public GetCategoryListCommendHandler(IunitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork=unitOfWork;
            _mapper=mapper;
        }

        public async Task<Result<List<CategoryDto>>> Handle(GetCategoryListCommend request, CancellationToken cancellationToken)
        {
            var repo = await _unitOfWork.GetRepository<Category>().GetAllAsync(cancellationToken);

            if (repo is null || !repo.Any())
                return Result<List<CategoryDto>>.Success(new List<CategoryDto>());

            var categoryDto = _mapper.Map<List<CategoryDto>>(repo);

            return Result<List<CategoryDto>>.Success(categoryDto);
        }
    }
}
