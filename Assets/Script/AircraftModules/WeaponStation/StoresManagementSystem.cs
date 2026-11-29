using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using AeroSim.AeroPhysics;
using UnityEngine.Animations;

namespace AeroSim.AircraftModules.WeaponStation
{
    public class StoresManagementSystem : AircraftModule
    {
        public List<Hardpoint> hardpoints = new List<Hardpoint>();
        public List<Hardpoint> mslHardpoints = new List<Hardpoint>();

        public Axis sortDirection = Axis.X;

        public override void Init(Aircraft aircraft)
        {
            base.Init(aircraft);
            FindAllHardpoints();
            SortHardpoints();
        }

        private void FindAllHardpoints()
        {
            hardpoints.AddRange(GetComponentsInChildren<Hardpoint>(false));
        }

        private void SortHardpoints()
        {
            hardpoints.Sort((x, y) => x.store.transform.localPosition.x.CompareTo(y.store.transform.localPosition.x));
            for(int i = 0; i < hardpoints.Count; i++)
            {
                // set order
                hardpoints[i].order = i;

                // categories
                if (hardpoints[i].store.storeType == AircraftStore.StoreType.Missile)
                    mslHardpoints.Add(hardpoints[i]);
            }
        }
    }
}
