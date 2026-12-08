using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class GroupArchivedException() : BaseException("Group is already archived.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
