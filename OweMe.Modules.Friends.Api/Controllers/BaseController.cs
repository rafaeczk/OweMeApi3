using Microsoft.AspNetCore.Mvc;

namespace OweMe.Modules.Friends.Api.Controllers;

[ApiController]
[Route($"api/{BasePath}/[controller]")]
internal class BaseController : ControllerBase
{
    public const string BasePath = "friends-module";
}
