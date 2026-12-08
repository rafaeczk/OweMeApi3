using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Ledger.Core.Exceptions;

internal class NotGroupMemberException() : BaseException("You are not a member of this group.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.Forbidden;
}
