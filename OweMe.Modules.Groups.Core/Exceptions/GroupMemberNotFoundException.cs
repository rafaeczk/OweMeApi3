using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class GroupMemberNotFoundException() : BaseException("Group member was not found.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.NotFound;
}
