using System;

namespace PetPortal
{
    internal static class PortalRules
    {
        internal static bool CanTravel(bool tamed, float unsummonDistance, float unsummonOnLogout)
        {
            return tamed && unsummonDistance <= 0f && unsummonOnLogout <= 0f;
        }

        internal static float GetExitDistance(float portalExitDistance, float petReach)
        {
            // Both vanilla portals have a trigger half-depth of about 0.122 m.
            return Math.Max(portalExitDistance, petReach + 0.25f);
        }
    }
}
