using Microsoft.AspNetCore.Mvc;
using PlantMaintenance.Api.Services;

namespace PlantMaintenance.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<T> FromResult<T>(ServiceResult<T> result) => result.Status switch
    {
        ResultStatus.Ok => Ok(result.Value),
        ResultStatus.NotFound => NotFound(),
        ResultStatus.Invalid => InvalidResult(result.Errors!),
        _ => Problem(statusCode: StatusCodes.Status409Conflict, title: "The change isn't allowed.", detail: result.Error),
    };

    private ActionResult InvalidResult(IDictionary<string, string[]> errors)
    {
        foreach (var (field, messages) in errors)
        {
            foreach (var message in messages)
            {
                ModelState.AddModelError(field, message);
            }
        }

        return ValidationProblem();
    }
}
