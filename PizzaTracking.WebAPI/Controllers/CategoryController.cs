using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PizzaTracking.Application.Common.Model.Categories.Commands.CreateCategory;
using PizzaTracking.Application.Common.Model.Categories.Commands.DeleteCategory;
using PizzaTracking.Application.Common.Model.Categories.Commands.UpdateCategory;
using PizzaTracking.Application.Common.Model.Categories.Queries.GetCategoryById;
using PizzaTracking.Application.Common.Model.Categories.Queries.GetCategorytList;

namespace PizzaTracking.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly ISender _sender;

        public CategoryController(ISender sender)
        {
            _sender=sender;
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory(CreateCategoryCommand command)
        {
            var result = await _sender.Send(command);
            return result.IsSuccess ? Ok(result) : BadRequest(result.Error); 
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCategoryId(Guid id,CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new GetCategoryByIdCommend(id) ,cancellationToken);

            return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
           
        }

        [HttpGet]
        public async Task<IActionResult> GetList()
        {
            var result = await _sender.Send(new GetCategoryListCommend());
            return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
        }
        public sealed record PatchCategoryRequest(string? Name,string? Description,bool? IsActive);
        [HttpPatch("{id}/guid")]
        public async Task<IActionResult> Update(Guid id, PatchCategoryRequest body,CancellationToken cancellationToken = default)
        {
            var result = await _sender.Send(new UpdateCategoryCommand(id,body.Name,body.Description,body.IsActive), cancellationToken);

            return result.IsSuccess ? NoContent() : BadRequest(result.Error);
        }

        [HttpDelete("{id}/Delete")]
        public async Task<IActionResult> Delete(Guid id,CancellationToken cancellationToken= default)
        {
        
           
            var result = await _sender.Send(new DeleteCategoryCommand(id), cancellationToken);
            return result.IsSuccess ? Ok(true) : BadRequest(result.Error);
        }
        
    }
}
