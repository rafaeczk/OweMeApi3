using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class InvalidGhostNameException() : BaseException("Ghost name cannot be empty.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
