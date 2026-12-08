namespace OweMe.Modules.Friends.Contracts;

public interface IFriendsModuleApi
{
    Task<bool> AreFriendsAsync(Guid accountAId, Guid accountBId, CancellationToken ct = default);
}
