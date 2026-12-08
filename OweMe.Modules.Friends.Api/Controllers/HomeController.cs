using Microsoft.AspNetCore.Mvc;

namespace OweMe.Modules.Friends.Api.Controllers;

internal class HomeController : BaseController
{
    [HttpGet]
    public static ActionResult<string> Get() => "Friends API";
}
