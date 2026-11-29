using AeroSim.AircraftModules;
using AeroSim.AircraftModules.WeaponStation;
using AeroSim.InputSystem;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AeroSim.UI
{
    public class StoresManagementSysItem : MonoBehaviour
    {
        public StoresManagementSysUI parent;
        public Hardpoint hardpoint;
        public TMP_Text contentLabel;
        public Button triggerButton;
        public GameObject selectIndicator;
        public GameObject unavailableIndicator;

        public bool IsAvailable
        {
            get 
            { 
                return triggerButton.interactable;
            }
            set 
            { 
                triggerButton.interactable = value;
                unavailableIndicator.SetActive(!value);
            }
        }

        public void Init(StoresManagementSysUI parent, Hardpoint hardpoint)
        {
            this.parent = parent;
            this.hardpoint = hardpoint;
            if(hardpoint.store != null && hardpoint.store.storeType == AircraftStore.StoreType.Missile)
            {
                contentLabel.text = hardpoint.store.GetComponent<Missile>().nameId;
            }
        }

        public void SetSelected(bool isSelected)
        {
            selectIndicator.SetActive(isSelected);
        }

        public void OnSelect()
        {
            parent.onSelect(hardpoint);
            SetSelected(true);
        }

        public void UpdateStates()
        {
            if (hardpoint.store == null)
                IsAvailable = false;
            else
                IsAvailable = true;
        }
    }
}