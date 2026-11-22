using System.Collections.Generic;
using UnityEngine;

namespace AeroSim.AircraftModules.WeaponStation
{
    public class Hardpoint : MonoBehaviour
    {
        public enum HardpointPosition
        {
            Center,
            Left,
            Right
        }

        public AircraftStore store;
        public HardpointPosition pos = HardpointPosition.Center;
        public int order = 0;

        public void Eject()
        {
            store.Eject();
            store = null;
        }

        #if UNITY_EDITOR
        public void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(transform.position, 0.1f);
        }
        #endif
    }
}