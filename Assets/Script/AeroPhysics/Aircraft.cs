using AeroSim.Utils;
using AeroSim.InputSystem;
using System.Collections.Generic;
using UnityEngine;
using AeroSim.AircraftModules;
using AeroSim.UI;
using AeroSim.Cockpit;
using AeroSim.AircraftModules.Power;
using AeroSim.AircraftModules.WeaponStation;
using Assets.Script.Radar;

namespace AeroSim.AeroPhysics
{
    public class Aircraft : MonoBehaviour
    {
        public enum StartState
        {
            ColdAndDark,
            ReadyForFlight
        }

        public static Aircraft main;

        [Header("Aero Physics")]
        public AeroSurface[] surfaces;

        [Header("Config")]
        public string aircraftName = "Aircraft";
        public string simpifiedName = "CFT";
        public Vector3 centerOfMass;
        public float radarRCS = 1;
        public StartState startState = StartState.ColdAndDark;
        public bool isControlling = false;

        public float liftMultiply = 1;
        public float dragMultiply = 1;
        public float torqueMultiply = 1;

        [Header("Flight Control Limits")]
        //public float referenceSpeed = 165;
        public float designedQ = 15000;
        public Vector2 factorLimits;

        //[Header("Thruster")]
        //public float maxThurst = 10000;
        //public float thurst = 0;
        //public float deltaThrust = 100;

        // aero sim
        [SerializeField]
        private Vector3 velocity;
        private Vector3 localFlow;
        private float angleOfAttack;
        private float currentQ;

        private float gOverload = 1;

        [Header("Navigation")]
        public Vector3 targetDir = Vector3.forward;
        private Vector3 controllingInput;
        private Vector3 actualInput;

        [Header("Modules")]
        public List<AircraftModule> modules; // TODO
        public CockpitInteractionHandler cockpitInteracion;
        public ElectricalModule electrical;
        public EngineModule engine;
        public RadarModule radar;
        public DatalinkModule datalink;
        public TargetingPodModule targetingPod;
        public RWRModule rwr;
        public MAWModule maw;
        public MissileModule mslManager;
        public FlightController flightController;
        public HUDHolder hud;
        public MFDModule mfdDisplay;
        public ModuleMovement movement;
        public CountermeasureModule countermeasure;
        public StoresManagementSystem storesManagement;

        // public fields
        public float AOA => angleOfAttack;
        public Vector3 Velocity => velocity;
        public float G => gOverload;
        public Vector3 ControllingInput => controllingInput;

        // private fields
        private Rigidbody rb;
        private Vector3 localCenterOfMass;
        private bool isModulesInited = false;

        public Rigidbody Rb => rb;
        public bool IsModulesInited => isModulesInited;

        public void Awake()
        {
            if(isControlling)
                main = this;
        }

        public void Start()
        {
            InitPhysics();

            SetInitState();
            InitModules();

            if (this == main)
                MainAircraftInit();

            if(radar != null && mslManager != null)
            {
                radar.onLock += (aircraft) => { if (aircraft != null) mslManager.target = aircraft.transform; else mslManager.target = null; };
            }
        }

        public void Update()
        {
             
        }

        public void FixedUpdate()
        {
            CalcucateState();
            UpdateForces();
            UpdateInput(Time.fixedDeltaTime);
        }

        void InitPhysics()
        {
            //Register all aero surfaces
            //surfaces = GetComponentsInChildren<AeroSurface>(false);
            foreach (AeroSurface surface in surfaces)
            {
                surface.parent = transform;
            }

            rb = GetComponent<Rigidbody>();
        }

        void InitModules()
        {
            // TODO: Use list to init modules
            cockpitInteracion?.Init(this);
            storesManagement.Init(this);
            electrical?.Init(this);
            radar?.Init(this);
            datalink?.Init(this);
            targetingPod?.Init(this);
            rwr?.Init(this);
            maw?.Init(this);
            mslManager?.Init(this);
            engine?.Init(this);
            flightController?.Init(this);
            mfdDisplay?.Init(this);
            countermeasure?.Init(this);
            hud?.Init(this);

            isModulesInited = true;
        }

        void MainAircraftInit()
        {
            HUDDrawer.Instance.SetRadar(radar);
            RadarHUDDrawer.SetAircraft(this);
            ThreatDrawer.GlobalInit(this);
        }

        void SetInitState()
        {
            switch(startState)
            {
                case StartState.ColdAndDark:
                    engine.initialStartState = EngineStartState.Off;
                    engine.isEngineToggled = false;
                    break;
                case StartState.ReadyForFlight:
                    engine.initialStartState = EngineStartState.Running;
                    engine.isEngineToggled = true;
                    break;
            }
        }

        void CalcucateState()
        {
            velocity = rb.velocity;
            localFlow = transform.InverseTransformVector(velocity);
            angleOfAttack = Mathf.Atan2(-localFlow.y, localFlow.z) * Mathf.Rad2Deg;
            localCenterOfMass = centerOfMass.z * transform.forward + centerOfMass.y * transform.up + centerOfMass.x * transform.right;
            currentQ = 0.5f * AtmosphereEnv.Density(transform.position.y - FloatingOrigin.origin.y) * velocity.sqrMagnitude;

            //liftCoiffient = liftCurve.Evaluate(angleOfAttack);
            //dragCoiffient = dragCurve.Evaluate(angleOfAttack);
            //torqueCoiffient = torqueCurve.Evaluate(angleOfAttack);
            //Debug.DrawLine(transform.position, transform.position + localFlow, Color.blue);
        }

        public void UpdateForces()
        {
            UpdateAeroForces();
        }

        public void UpdateAeroForces()
        {
            BiVector3 forcesAndTorque = new BiVector3();
            foreach (AeroSurface surface in surfaces)
            {
                BiVector3 forces = surface.CalcucateForces(localCenterOfMass);
                forcesAndTorque += forces;
                Debug.DrawLine(surface.transform.position, surface.transform.position + surface.LocalVelocity / 10, Color.white);
                Debug.DrawLine(surface.transform.position, surface.transform.position + forces.lift / 1000, Color.green);
                Debug.DrawLine(surface.transform.position, surface.transform.position + forces.drag / 1000, Color.red);
                Debug.DrawLine(surface.transform.position, surface.transform.position + forces.torque / 1000, Color.blue);
            }

            rb.AddForce(forcesAndTorque.lift * liftMultiply);
            rb.AddForce(forcesAndTorque.drag * dragMultiply);
            rb.AddTorque(forcesAndTorque.torque * torqueMultiply);

            gOverload = forcesAndTorque.lift.magnitude * liftMultiply / (rb.mass * Physics.gravity.magnitude);
        }

        public void UpdateInput(float dt)
        {
            //controllingInput = flightController.AimRingControl(targetDir, dt);
            controllingInput = flightController.AimRingControlAlternative(targetDir, dt);
            float clampedX = Mathf.Clamp(controllingInput.x, -1, 1);
            float clampedY = Mathf.Clamp(controllingInput.y, -1, 1);
            float clampedZ = Mathf.Clamp(controllingInput.z, -1, 1);
            controllingInput = new Vector3(clampedX, clampedY, clampedZ);

            //float speedFactor = Mathf.Clamp(referenceSpeed / Mathf.Max(velocity.magnitude, 1f), factorLimits.x, factorLimits.y);
            float speedFactorQ = Mathf.Clamp(designedQ / Mathf.Max(currentQ, 1f), factorLimits.x, factorLimits.y);
            actualInput = controllingInput * speedFactorQ;

            foreach (AeroSurface surface in surfaces)
            {
                surface.UpdateInput(actualInput);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(transform.position + localCenterOfMass, 0.5f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + targetDir.normalized * 10);
        }
    }
}