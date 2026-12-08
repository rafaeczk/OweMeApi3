using Microsoft.AspNetCore.Mvc;

namespace OweMe.Modules.Groups.Api.Controllers;

[ApiController]
[Route($"api/{BasePath}/[controller]")]
internal class BaseController : ControllerBase
{
    public const string BasePath = "groups-module";
}
