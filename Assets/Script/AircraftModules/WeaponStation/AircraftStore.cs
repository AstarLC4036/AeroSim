using System.Collections;
using UnityEngine;

namespace AeroSim.AircraftModules.WeaponStation
{
    public class AircraftStore : MonoBehaviour
    {
        public enum StoreType
        {
            Pylon,
            Bomb,
            Rocket,
            Gun,
            Missile
        }

        public StoreType storeType = StoreType.Pylon;

        public Vector3 attachPoint;

        public Joint connector;

        public void Eject()
        {
            GameObject.Destroy(connector);
        }

#if UNITY_EDITOR
        public void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(transform.position + attachPoint, 0.1f);
        }
        #endif
    }
}