using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace PizzaTracking.Application.Common.Model.Categories.Commands.UpdateCategory
{
    public class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
    {
        public UpdateCategoryCommandValidator()
        {
            RuleFor(c => c.Name)
                .NotEmpty()
                .MaximumLength(200).WithMessage("Name max Length is :200").When(c => c.Name is not null);

            RuleFor(c => c.Description)
                .MaximumLength(500).WithMessage("Name max Length is :200");

            RuleFor(c => c.Id)
                .NotEmpty();

            RuleFor(x => x)
                .Must(x => x.Name is not null || x.Description is not null || x.IsActive is not null)
                .WithMessage("At least one field must be provided.")
                .WithName("body");


                
        }
    }
}
