namespace CyberWall.UI.Services;

public enum ProtectionState { Disabled, Enabling, ServiceManaged, Limited, Active }

internal static class ProtectionStateResolver
{
    public static ProtectionState Resolve(bool enabling, bool serviceOwned, bool masterOn, bool realBlocking)
    {
        if (enabling) return ProtectionState.Enabling;
        if (serviceOwned) return ProtectionState.ServiceManaged;
        if (!masterOn) return ProtectionState.Disabled;
        return realBlocking ? ProtectionState.Active : ProtectionState.Limited;
    }
}
