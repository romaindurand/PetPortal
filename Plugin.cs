using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace PetPortal
{
    [BepInPlugin(Guid, "PetPortal", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Guid = "fr.romaindurand.petportal";
        private const string Version = "1.0.0";

        private Harmony harmony;

        private void Awake()
        {
            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo($"PetPortal {Version} loaded ({Guid}).");
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
            foreach (var trigger in FindObjectsByType<PetPortalTrigger>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                Destroy(trigger);
        }

        [HarmonyPatch(typeof(TeleportWorldTrigger), "Awake")]
        private static class PortalAwake
        {
            private static void Postfix(TeleportWorldTrigger __instance, TeleportWorld ___m_teleportWorld)
            {
                if (___m_teleportWorld)
                    __instance.gameObject.AddComponent<PetPortalTrigger>().Portal = ___m_teleportWorld;
            }
        }
    }
}
