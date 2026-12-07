using Carburo.Data.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Carburo.Data.Api.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Traduce un resultado de error del servicio a ProblemDetails con el código HTTP adecuado.</summary>
    protected ActionResult ProblemaDe<T>(Resultado<T> r) => r.Estado switch
    {
        EstadoResultado.NoEncontrado => Problem(r.Mensaje, statusCode: StatusCodes.Status404NotFound, title: "Recurso no encontrado"),
        EstadoResultado.Conflicto => Problem(r.Mensaje, statusCode: StatusCodes.Status409Conflict, title: "Conflicto"),
        EstadoResultado.PrecondicionFallida => Problem(r.Mensaje, statusCode: StatusCodes.Status412PreconditionFailed, title: "Precondición fallida"),
        EstadoResultado.Invalido => ValidationProblem(new ValidationProblemDetails { Detail = r.Mensaje, Title = "Datos no válidos" }),
        _ => Problem(r.Mensaje, statusCode: StatusCodes.Status500InternalServerError)
    };

    protected ActionResult ErrorDeValidacion(string campo, string mensaje)
    {
        ModelState.AddModelError(campo, mensaje);
        return ValidationProblem(ModelState);
    }
}
