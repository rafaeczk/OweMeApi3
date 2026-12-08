using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Friends.Core.Exceptions;

internal class CannotAddSelfAsFriendException() : BaseException("You cannot add yourself as a friend.");
