using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Ledger.Core.Exceptions;

internal class GroupArchivedException() : BaseException("Group is archived.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
