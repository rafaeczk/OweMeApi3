using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Currency.Contracts.Exceptions;

public sealed class UnsupportedCurrencyException(string currency)
    : BaseException($"Unsupported currency '{currency}'.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
