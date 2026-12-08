using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Ledger.Core.Exceptions;

internal class GroupNotFoundException() : BaseException("Group was not found.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.NotFound;
}
