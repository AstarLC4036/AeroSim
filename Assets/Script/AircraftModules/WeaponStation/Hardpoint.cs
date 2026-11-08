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

        public List<AircraftStore> stores = new List<AircraftStore>();
        public HardpointPosition pos = HardpointPosition.Center;
        public int order = 0;

        public Joint connector;

        public void Eject()
        {
            GameObject.Destroy(connector);
        }
    }
}