using Base.Contracts.DTO;
using Base.DTO;
using Domain;
using Microsoft.AspNetCore.Mvc;

namespace WebApp.API;

/// <summary>Turns an expected failure returned by a service into a ProblemDetails response with the matching status.</summary>
public static class ProblemResults
{
    public static ObjectResult FromError(this ControllerBase controller, IError error)
    {
        var status = error.Code switch
        {
            ErrorDefaults.Codes.NotFound => StatusCodes.Status404NotFound,
            ErrorDefaults.Codes.Forbidden => StatusCodes.Status403Forbidden,
            ErrorDefaults.Codes.ConcurrencyConflict => StatusCodes.Status409Conflict,
            ErrorDefaults.Codes.ConcurrencyTokenRequired => StatusCodes.Status428PreconditionRequired,
            // The only expected save failure is a foreign key: the row is still in use.
            ErrorDefaults.Codes.SaveFailed => StatusCodes.Status409Conflict,
            ErrorDefaults.Codes.MapFailed => StatusCodes.Status400BadRequest,
            GameErrorCodes.NotYourTurn => StatusCodes.Status409Conflict,
            GameErrorCodes.InvalidOperation => StatusCodes.Status409Conflict,
            GameErrorCodes.IllegalMove => StatusCodes.Status422UnprocessableEntity,
            GameErrorCodes.ValidationFailed => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError
        };

        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(controller.HttpContext, status,
            detail: error.Message);
        problem.Extensions["code"] = error.Code;
        return new ObjectResult(problem) { StatusCode = status };
    }

    // If-Match values may arrive quoted, like ETags.
    public static string? Version(string? ifMatch) => ifMatch?.Trim().Trim('"');
}
