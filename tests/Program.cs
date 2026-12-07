using System;
using PetPortal;

Check("tamed animal", PortalRules.CanTravel(true, 0f, 0f));
Check("wild animal", !PortalRules.CanTravel(false, 0f, 0f));
Check("Dead Raiser and Spirit Caller summons", !PortalRules.CanTravel(true, 150f, 120f));
Check("distance-limited summon", !PortalRules.CanTravel(true, 150f, 0f));
Check("logout-limited summon", !PortalRules.CanTravel(true, 0f, 120f));
Check("a small animal clears the portal at the vanilla exit distance",
    PortalRules.GetExitDistance(1f, 0.5f) == 1f);
Check("a large animal clears the portal without touching its trigger",
    PortalRules.GetExitDistance(1f, 1.5f) == 1.75f);

Console.WriteLine("7 portal rule checks passed.");

static void Check(string name, bool passed)
{
    if (!passed)
        throw new InvalidOperationException(name);
}
