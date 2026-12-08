using Microsoft.AspNetCore.Mvc;

namespace OweMe.Modules.Ledger.Api.Controllers;

[ApiController]
[Route($"api/{BasePath}")]
internal class BaseController : ControllerBase
{
    public const string BasePath = "ledger-module";
}
