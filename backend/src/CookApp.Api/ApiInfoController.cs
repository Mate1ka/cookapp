using Microsoft.AspNetCore.Mvc;

namespace CookApp.Api;

[ApiController]
[Route("")]
public sealed class ApiInfoController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiInfo>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public ApiInfo Get() => new("CookApp.Api");
}

public sealed record ApiInfo(string Name);
