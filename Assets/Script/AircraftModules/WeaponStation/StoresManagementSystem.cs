using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using AeroSim.AeroPhysics;

namespace AeroSim.AircraftModules.WeaponStation
{
    public class StoresManagementSystem : AircraftModule
    {
        public List<Hardpoint> hardpoints = new List<Hardpoint>();
        public List<Hardpoint> mslHardpointsLeft = new List<Hardpoint>();
        public List<Hardpoint> mslHardpointsRight = new List<Hardpoint>();
        public List<Hardpoint> mslHardpointsCenter = new List<Hardpoint>();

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
            for (int i = 0; i < hardpoints.Count; i++)
            {
                if (hardpoints[i].store.storeType == AircraftStore.StoreType.Missile)
                {
                    switch (hardpoints[i].pos)
                    {
                        case Hardpoint.HardpointPosition.Left:
                            mslHardpointsLeft.Add(hardpoints[i]);
                            break;
                        case Hardpoint.HardpointPosition.Right:
                            mslHardpointsRight.Add(hardpoints[i]);
                            break;
                        case Hardpoint.HardpointPosition.Center:
                            mslHardpointsCenter.Add(hardpoints[i]);
                            break;
                    }
                }
            }

            mslHardpointsLeft.Sort((x, y) => x.order.CompareTo(y.order));
            mslHardpointsRight.Sort((x, y) => x.order.CompareTo(y.order));
            mslHardpointsCenter.Sort((x, y) => x.order.CompareTo(y.order));
        }
    }
}
