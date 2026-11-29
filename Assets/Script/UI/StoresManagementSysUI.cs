using AeroSim.AeroPhysics;
using AeroSim.AircraftModules;
using AeroSim.AircraftModules.WeaponStation;
using AeroSim.General;
using AeroSim.InputSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AeroSim.UI
{
    public class StoresManagementSysUI : MonoBehaviour
    {
        private static StoresManagementSysUI instance;
        public static StoresManagementSysUI Instance => instance;

        public GameObject storeItem;
        public Transform smsUIParent;
        public List<StoresManagementSysItem> items = new List<StoresManagementSysItem>();
        public Action<Hardpoint> onSelect = (p) => { };

        private Aircraft aircraft;
        private StoresManagementSystem sms;
        private bool isInited = false;

        private void Awake()
        {
            instance = this;
        }

        private void Start()
        {
            aircraft = Aircraft.main;
        }

        public void Update()
        {
            if (Input.GetKeyDown(Keybindings.toggleSMS))
            {
                smsUIParent.gameObject.SetActive(!smsUIParent.gameObject.activeSelf);
            }
        }

        private void FixedUpdate()
        {
            Init();
        }

        public void SetSelected(Hardpoint p)
        {
            ClearAllSelected();
            StoresManagementSysItem item = items.Find(x => x.hardpoint == p);
            if(item != null)
            {
                item.SetSelected(true);
                onSelect(p);
            }
        }

        void ClearAllSelected()
        {
            for (int i = 0; i < items.Count; i++)
            {
                items[i].SetSelected(false);
            }
        }

        void Init()
        {
            onSelect += (p) => { ClearAllSelected(); VehicleLog.LogMsg($"当前选择武器: {p.store.gameObject.name}"); };

            if (aircraft.IsModulesInited && !isInited)
            {
                sms = aircraft.storesManagement;

                if (sms != null)
                {
                    for (int i = 0; i < sms.mslHardpoints.Count; i++)
                        CreateItem(sms.mslHardpoints[i]);
                }

                isInited = true;
            }
        }

        void CreateItem(Hardpoint hardpoint)
        {
            GameObject newItem = GameObject.Instantiate(storeItem, smsUIParent);
            newItem.SetActive(true);
            StoresManagementSysItem itemComp = newItem.GetComponent<StoresManagementSysItem>();
            itemComp.Init(this, hardpoint);
            items.Add(itemComp);
        }

        public void UpdateItemStates()
        {
            for(int i = 0; i < items.Count; i++)
            {
                items[i].UpdateStates();
            }
        }

        private void OnApplicationQuit()
        {
            onSelect = (p) => { };
        }
    }
}