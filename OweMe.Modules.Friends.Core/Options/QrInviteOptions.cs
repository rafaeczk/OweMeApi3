namespace OweMe.Modules.Friends.Core.Options;

internal class QrInviteOptions
{
    public int TokenLifetimeSeconds { get; set; } = 30;
    public int GracePeriodSeconds { get; set; } = 5;
}
