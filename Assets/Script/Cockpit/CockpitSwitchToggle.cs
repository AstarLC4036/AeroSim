using AeroSim.AeroPhysics;
using AeroSim.Audio;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;

namespace AeroSim.Cockpit
{
    public class CockpitSwitchToggle : CockpitInteractable
    {
        [Header("Init")]
        public Aircraft.StartState toggleState = Aircraft.StartState.ReadyForFlight;
        private bool isInited = false;
        [Header("Interaction")]
        public CockpitDataManager.InteractionEvent eventType;
        [Header("Visual")]
        public Transform visualSwitch;
        public Collider pressTrigger;
        public Axis rotateAxis;
        public float rotateAngle = 180;
        [Header("Audio")]
        public bool playSoundEffect = false;

        private bool toggled = false;

        private bool interacting = false;
        private Vector3 switchOffset;

        void Start()
        {
            switchOffset = visualSwitch.localEulerAngles;
        }

        public override void FixedUpdate()
        {
            if (!isInited)
                InitStartState();

            if (interacting && isInited)
            {
                CockpitActionContext ctx = new CockpitActionContext(eventType, toggled ? 1 : 0);
                CockpitDataManager.onInteracion(ctx);
                interacting = false;
            }
        }

        void InitStartState()
        {
            if (CockpitDataManager.Instance.playerAircraft == null)
                return;

            // there's a bug
            toggled = CockpitDataManager.Instance.playerAircraft.startState == toggleState;
            UpdateVisual();
            interacting = true; // also broadcast button state
            isInited = true;
        }

        public override void OnEnterInteraction()
        {
            interacting = true;

            toggled = !toggled;

            UpdateVisual();

            if (playSoundEffect)
                AudioManager.CockpitSwitchClick(transform.position);
        }

        void UpdateVisual()
        {
            if (!toggled)
                visualSwitch.localEulerAngles = switchOffset;
            else
            {
                Vector3 dir = new Vector3(
                    rotateAxis == Axis.X ? 1 : 0,
                    rotateAxis == Axis.Y ? 1 : 0,
                    rotateAxis == Axis.Z ? 1 : 0
                ) * rotateAngle;
                visualSwitch.localEulerAngles -= dir;
            }
        }

        public override void OnQuitInteraction()
        {
            interacting = false;
        }
    }
}
