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
            // Update weapon state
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

            currentMslIndex = parentAircraft.storesManagement.mslHardpoints.Count - 1;
            if(currentMslIndex < 0)
            {
                Debug.LogWarning("No available hardpoint");
            }

            // subscribe sms select event
            StoresManagementSysUI.Instance.onSelect += OnSetMissle;

            SwitchSide();
        }

        public void SwitchSide()
        {
            Hardpoint p = null;
            
            // todo: switch to another side
            if (currentSideFlag)
            {
                // search all available hardpoints
                for (int i = 0; i < parentAircraft.storesManagement.mslHardpoints.Count; i++)
                {
                    p = parentAircraft.storesManagement.mslHardpoints[currentMslIndex];

                    if (p.store == null)
                    {
                        if (currentMslIndex > 0)
                            currentMslIndex--;
                    }
                    else
                        break;
                }

                if (p != null)
                    // sync UI and component
                    StoresManagementSysUI.Instance.SetSelected(p);
            }
            //else
            //{
            //    for (int i = 0; i < parentAircraft.storesManagement.mslHardpointsLeft.Count; i++)
            //    {
            //        p = parentAircraft.storesManagement.mslHardpointsLeft[currentMslIndex];

            //        if (p.store == null)
            //        {
            //            if (currentMslIndex > 0)
            //                currentMslIndex--;
            //        }
            //        else
            //            break;
            //    }

            //    SetCurrentMsl(p);
            //}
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
                // shall we put shoot failure here?
                return;
            }

            if (currentMissle != null)
            {
                // update hardpoint
                currentHardpoint.Eject();
                currentMissle.Ignite();

                // update track
                launchedMissle = currentMissle;
                currentSideFlag = !currentSideFlag;
                SwitchSide();

                // update UI
                StoresManagementSysUI.Instance.UpdateItemStates();
            }
        }
    }
}