using System.Net;

namespace OweMe.Shared.Abstractions.Errors;

public record ErrorResponse(object Response, HttpStatusCode StatusCode);
