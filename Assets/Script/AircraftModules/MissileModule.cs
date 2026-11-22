using AeroSim.AeroPhysics;
using AeroSim.AircraftModules.WeaponStation;
using AeroSim.Cockpit;
using AeroSim.General;
using AeroSim.InputSystem;
using AeroSim.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AeroSim.AircraftModules
{
    public class MissileModule : AircraftModule
    {
        //public List<Missile> leftMSLs = new List<Missile>();
        //public List<Missile> rightMSLs = new List<Missile>();
        public Hardpoint currentHardpoint;
        public Missile currentMissle;
        public Missile launchedMissle;
        public Transform target = null;

        private int currentMslIndex = 0;
        private bool currentSideFlag = false; //false => left; true => right

        // Use this for initialization
        void Start()
        {
            
        }

        private void OnApplicationQuit()
        {
            StoresManagementSysUI.Instance.onSelect -= OnSetMissle;
        }

        void OnSetMissle(Hardpoint hardpoint)
        {
            SetCurrentMsl(hardpoint);

            if(parentAircraft.storesManagement.mslHardpointsLeft.Exists(x => x == hardpoint))
            {
                currentMslIndex = parentAircraft.storesManagement.mslHardpointsLeft.IndexOf(hardpoint);
            }
            else if(parentAircraft.storesManagement.mslHardpointsCenter.Exists(x => x == hardpoint))
            {
                currentMslIndex = parentAircraft.storesManagement.mslHardpointsCenter.IndexOf(hardpoint);
            }
            else if(parentAircraft.storesManagement.mslHardpointsRight.Exists(x => x == hardpoint))
            {
                currentMslIndex = parentAircraft.storesManagement.mslHardpointsRight.IndexOf(hardpoint);
            }
        }

        // Update is called once per frame
        void Update()
        {
            // toggle seeker
            if (Input.GetKeyDown(Keybindings.fireMain) && parentAircraft.isControlling)
            {
                if (currentMissle.lockState == Missile.MissileState.None)
                {
                    if(ActiveSeeker())
                        VehicleLog.LogMsg($"{currentMissle.nameId} > 导引头启动");
                    else if(currentMissle.type == Missile.MissileType.Active && target == null)
                        VehicleLog.LogMsg($"{currentMissle.nameId} > 需要 雷达锁定/数据链引导");
                }
                else if (currentMissle.lockState == Missile.MissileState.Locked)
                    Fire();
            }
            else if(Keybindings.shutdownSeekerDown && parentAircraft.isControlling)
            {
                if (currentMissle.lockState != Missile.MissileState.None)
                {
                    if(ShutdownSeeker())
                        VehicleLog.LogMsg($"{currentMissle.nameId} > 导引头关机");
                }
            }

            // missile view, this part should be contained in camera controllers.(TODO)
            if (Input.GetKeyDown(Keybindings.mslView) && parentAircraft.isControlling)
            {
                if(CameraController.Instance.target != transform)
                {
                    CameraController.Instance.target = transform;
                    CameraController.Instance.directlyRotate = false;
                }
                else if(launchedMissle != null)
                {
                    CameraController.Instance.target = launchedMissle.transform;
                    CameraController.Instance.directlyRotate = true;
                }
            }
        }

        private void FixedUpdate()
        {
            //Update weapon state
            if (parentAircraft.isControlling)
            {
                if (currentMissle != null)
                {
                    if (currentMissle.lockState == Missile.MissileState.Locking)
                    {
                        if (CockpitDataManager.Instance.weaponState != CockpitDataManager.WeaponState.Lock)
                            CockpitDataManager.Instance.weaponState = CockpitDataManager.WeaponState.Lock;
                    }
                    else if (currentMissle.lockState == Missile.MissileState.Locked)
                    {
                        if(CockpitDataManager.Instance.weaponState != CockpitDataManager.WeaponState.InRange && CockpitDataManager.Instance.weaponState != CockpitDataManager.WeaponState.Shoot)
                            CockpitDataManager.Instance.weaponState = CockpitDataManager.WeaponState.InRange;
                    }
                    else if (CockpitDataManager.Instance.weaponState != CockpitDataManager.WeaponState.WeaponReay)
                    {
                        CockpitDataManager.Instance.weaponState = CockpitDataManager.WeaponState.WeaponReay;
                    }
                }
                else if (CockpitDataManager.Instance.weaponState != CockpitDataManager.WeaponState.NoWeapon)
                {
                    CockpitDataManager.Instance.weaponState = CockpitDataManager.WeaponState.NoWeapon;
                }
            }
        }

        public override void Init(Aircraft parentAircraft)
        {
            base.Init(parentAircraft);

            currentMslIndex = parentAircraft.storesManagement.mslHardpointsLeft.Count - 1;
            if(currentMslIndex < 0)
            {
                Debug.LogWarning("No available hardpoint");
            }

            // subscribe sms selec event
            StoresManagementSysUI.Instance.onSelect += OnSetMissle;

            //foreach(Missile msl in leftMSLs)
            //{
            //    msl.parentAircraft = parentAircraft;
            //}
            //foreach(Missile msl in rightMSLs)
            //{
            //    msl.parentAircraft = parentAircraft;
            //}

            SwitchSide();
        }

        public void SwitchSide()
        {
            Hardpoint p = null;
            if (currentSideFlag)
            {
                // search all available hardpoints
                for (int i = 0; i < parentAircraft.storesManagement.mslHardpointsRight.Count; i++)
                {
                    p = parentAircraft.storesManagement.mslHardpointsRight[currentMslIndex];

                    if (p.store == null)
                    {
                        if (currentMslIndex > 0)
                            currentMslIndex--;
                    }
                    else
                        break;
                }

                SetCurrentMsl(p);
            }
            else
            {
                for (int i = 0; i < parentAircraft.storesManagement.mslHardpointsLeft.Count; i++)
                {
                    p = parentAircraft.storesManagement.mslHardpointsLeft[currentMslIndex];

                    if (p.store == null)
                    {
                        if (currentMslIndex > 0)
                            currentMslIndex--;
                    }
                    else
                        break;
                }

                SetCurrentMsl(p);
            }
        }

        private void SetCurrentMsl(Hardpoint point)
        {
            currentHardpoint = point;
            if (point != null)
            {
                currentMissle = currentHardpoint.store.GetComponent<Missile>();
                currentMissle.parentAircraft = parentAircraft;
            }
            else
            {
                currentMissle = null;
            }
        }

        public bool ActiveSeeker()
        {
            if (currentMissle.type == Missile.MissileType.IR)
            {
                currentMissle.ActiveSeeker();
                return true;
            }
            else if (currentMissle.type == Missile.MissileType.Active && target != null)
            {
                currentMissle.ActiveSeeker();
                currentMissle.SetTarget(target);

                // setup datalink
                if (currentMissle.hasDatalink && parentAircraft != null && parentAircraft.datalink != null)
                {
                    parentAircraft.datalink.RegisterDatalink(currentMissle, target);
                }
                return true;
            }
            else
                return false;
        }

        public bool ShutdownSeeker()
        {
            if (currentMissle.type == Missile.MissileType.IR)
            {
                currentMissle.ShutdownSeeker();
                return true;
            }
            else if (currentMissle.type == Missile.MissileType.Active && target != null)
            {
                currentMissle.ShutdownSeeker();

                if (currentMissle.hasDatalink && parentAircraft != null && parentAircraft.datalink != null)
                {
                    parentAircraft.datalink.UnregisterDatalink(currentMissle);
                }
                return true;
            }
            else
                return false;
        }

        public void Fire()
        {
            if (currentMissle.lockState != Missile.MissileState.Locked)
            {
                return;
            }

            if (currentMissle != null)
            {
                currentHardpoint.Eject();
                currentMissle.Ignite();

                launchedMissle = currentMissle;
                currentSideFlag = !currentSideFlag;
                SwitchSide();
            }
        }
    }
}