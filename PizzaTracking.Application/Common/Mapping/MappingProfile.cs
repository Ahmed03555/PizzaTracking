using AutoMapper;
using PizzaTracking.Application.Common.Model.Categories.Common;
using PizzaTracking.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace PizzaTracking.Application.Common.Mapping
{
     public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Category, CategoryDto>()
                .ConstructUsing(src => new CategoryDto(
                    src.Id,
                    src.Name,
                    src.Description,
                    src.IsActive
                    ));
        }
    }
}
