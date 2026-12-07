using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace PetPortal
{
    internal sealed class PetPortalTrigger : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<Character, float> MaxAirAltitude =
            AccessTools.FieldRefAccess<Character, float>("m_maxAirAltitude");

        private static readonly Action<ZNetScene, ZDO> UnloadInstance =
            AccessTools.MethodDelegate<Action<ZNetScene, ZDO>>(
                AccessTools.Method(typeof(ZNetScene), "OnZDODestroyed"));

        private static readonly Action<Sadle> UpdateRider =
            AccessTools.MethodDelegate<Action<Sadle>>(
                AccessTools.Method(typeof(Sadle), "CalculateHaveValidUser"));

        private static readonly ConditionalWeakTable<Character, Cooldown> RecentTrips =
            new ConditionalWeakTable<Character, Cooldown>();

        internal TeleportWorld Portal { get; set; }
        private float nextTargetRequest;

        private void OnTriggerEnter(Collider other) => TryTravel(other);

        private void OnTriggerStay(Collider other) => TryTravel(other);

        private void TryTravel(Collider other)
        {
            if (!Portal || !Portal.isActiveAndEnabled || !(other is CapsuleCollider capsule) || capsule.isTrigger)
                return;

            Rigidbody body = capsule.attachedRigidbody;
            if (!body || capsule.gameObject != body.gameObject ||
                !body.TryGetComponent(out Character pet) || pet.IsPlayer() ||
                !pet.TryGetComponent(out ZNetView view) || !view.IsOwner() || pet.IsDead())
                return;

            float now = Time.time;
            if (RecentTrips.TryGetValue(pet, out Cooldown trip) && trip.Until > now)
                return;

            pet.TryGetComponent(out Tameable tameable);
            if (!PortalRules.CanTravel(pet.IsTamed(), tameable ? tameable.m_unsummonDistance : 0f,
                tameable ? tameable.m_unsummonOnOwnerLogoutSeconds : 0f))
                return;

            ZoneSystem zones = ZoneSystem.instance;
            ZNetScene scene = ZNetScene.instance;
            ZDOMan manager = ZDOMan.instance;
            if (!zones || !scene || manager == null || !PortalsAllowed(zones) ||
                !Portal.TryGetComponent(out ZNetView portalView) || !portalView.IsValid())
                return;

            ZDOID targetId = portalView.GetZDO().GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);
            if (targetId == ZDOID.None)
                return;

            ZDO target = manager.GetZDO(targetId);
            if (target == null)
            {
                if (now >= nextTargetRequest)
                {
                    nextTargetRequest = now + 0.5f;
                    manager.RequestZDO(targetId);
                }
                return;
            }

            ZDO data = view.GetZDO();
            // Moving an occupied saddle would also move its attached player.
            if (tameable && tameable.m_saddle && data.GetLong(ZDOVars.s_user) != 0L)
            {
                UpdateRider(tameable.m_saddle);
                if (tameable.m_saddle.HaveValidUser())
                    return;
            }

            Vector3 scale = capsule.transform.lossyScale;
            float scaleZ = Mathf.Abs(scale.z);
            float petReach = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), scaleZ) +
                Mathf.Abs(capsule.center.z) * scaleZ;
            if (capsule.direction == 2)
                petReach = Mathf.Max(petReach, (capsule.height * 0.5f + Mathf.Abs(capsule.center.z)) * scaleZ);

            Quaternion rotation = target.GetRotation();
            float exitDistance = PortalRules.GetExitDistance(Portal.m_exitDistance, petReach);
            Vector3 position = target.GetPosition() + rotation * Vector3.forward * exitDistance + Vector3.up;
            (trip ?? RecentTrips.GetOrCreateValue(pet)).Until = now + 2f;
            MovePet(scene, manager, pet, data, body, position, rotation);
        }

        private static bool PortalsAllowed(ZoneSystem zones)
        {
            if (zones.GetGlobalKey(GlobalKeys.NoPortals))
                return false;

            if (!zones.GetGlobalKey(GlobalKeys.NoBossPortals))
                return true;

            RandEventSystem events = RandEventSystem.instance;
            return (!events || events.GetBossEvent() == null) &&
                (!zones.GetGlobalKey(GlobalKeys.activeBosses, out float bosses) || bosses <= 0f);
        }

        private static void MovePet(ZNetScene scene, ZDOMan manager, Character pet, ZDO data,
            Rigidbody body, Vector3 position, Quaternion rotation)
        {
            if (scene.IsAreaReady(position))
            {
                pet.SetMoveDir(Vector3.zero);
                MaxAirAltitude(pet) = position.y;
                pet.transform.SetPositionAndRotation(position, rotation);
                body.position = position;
                body.rotation = rotation;
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }
            else
            {
                // This callback unlinks only the Unity instance. Valheim recreates it from
                // the same ZDO when the destination streams in.
                UnloadInstance(scene, data);
            }

            data.SetRotation(rotation);
            data.SetPosition(position);
            data.Set(ZDOVars.s_velHash, Vector3.zero);
            data.Set(ZDOVars.s_bodyVelHash, Vector3.zero);
            data.Set(ZDOVars.s_bodyAVelHash, Vector3.zero);
            manager.ForceSendZDO(data.m_uid);
        }

        private sealed class Cooldown
        {
            public float Until;
        }
    }
}
