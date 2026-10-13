using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Model.Categories.Commands.CreateCategory
{
    public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
    {
        public CreateCategoryCommandValidator()
        {
            RuleFor(n => n.Name)
                .NotEmpty().WithMessage("Name is require")
                .MaximumLength(100);
            RuleFor(d => d.Description)
                .MaximumLength(500);
        }
    }
}
