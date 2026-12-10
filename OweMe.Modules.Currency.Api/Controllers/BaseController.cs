using Microsoft.AspNetCore.Mvc;

namespace OweMe.Modules.Currency.Api.Controllers;

[ApiController]
[Route($"api/{BasePath}/[controller]")]
internal class BaseController : ControllerBase
{
    public const string BasePath = "currency-module";
}
