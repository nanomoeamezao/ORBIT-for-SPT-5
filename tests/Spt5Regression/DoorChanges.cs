namespace Orbit.Api;

internal static class OrbitDoorEvents
{
    internal static ulong NavigationRevision { get; private set; }
    internal static void NavigationChanged() => NavigationRevision++;
}
