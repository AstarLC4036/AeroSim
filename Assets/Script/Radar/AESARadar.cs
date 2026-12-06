using AeroSim.AeroPhysics;
using AeroSim.AircraftModules;
using AeroSim.UI;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Script.Radar
{
    public class AESARadar : RadarModule
    {
        [Header("AESA Config")]
        [Tooltip("Dwell time in ms")]
        public float dwellTime = 1f;

        public int VerticalCellCount => Mathf.FloorToInt(currentScanAngleY * 2 / beamAngle);
        public int HorizontalCellCount => Mathf.FloorToInt(currentScanAngleX * 2 / beamAngle);
        public Vector2Int CellIndex => scanIndex;
        public Vector2 CellNormalizedPosition => new Vector2(scanIndex.x / (float)HorizontalCellCount, scanIndex.y / (float)VerticalCellCount);
        private Vector2Int scanIndex = new Vector2Int(0,0);
        private float dwellTimer = 0;
        private float transmissonDelay = 1;
        private float transmitTimer = 0;

        protected override void Awake()
        {
            base.Awake();
            defaultModes = new RadarMode[] { RadarMode.TWS, RadarMode.ACM, RadarMode.HMD };
        }

        public override bool TargetDetect(Vector3 position, bool isLocal = false)
        {
            if (!isLocal)
            {
                Vector3 localPos = transform.InverseTransformPoint(position);
                float maxDistX = localPos.z * Mathf.Tan(currentScanAngleX * Mathf.Deg2Rad);
                float maxDistY = localPos.z * Mathf.Tan(currentScanAngleY * Mathf.Deg2Rad);
                return localPos.x >= -maxDistX
                   && localPos.x <= maxDistX
                   && localPos.y >= -maxDistY
                   && localPos.y <= maxDistY
                   && localPos.z >= 0
                   && localPos.magnitude < maxScanRange * 1000;
            }
            else
            {
                float maxDistX = position.z * Mathf.Tan(currentScanAngleX * Mathf.Deg2Rad);
                float maxDistY = position.z * Mathf.Tan(currentScanAngleY * Mathf.Deg2Rad);
                return position.x >= -maxDistX
                   && position.x <= maxDistX
                   && position.y >= -maxDistY
                   && position.y <= maxDistY
                   && position.z >= 0
                   && position.magnitude < maxScanRange * 1000;
            }
        }

        public override void UpdateScan(float dt)
        {
            base.UpdateScan(dt);
            /*
            if (!IsTracking)
            {
                foreach (Aircraft aircraft in AircraftManager.Aircrafts)
                {
                    if (aircraft == parentAircraft)
                        continue;

                    Vector3 localPos;

                    if (radarMode == RadarMode.HMD && isControlling && radarCarrier == RadarCarrier.Aircraft)
                    {
                        localPos = hmdPointer.InverseTransformPoint(aircraft.transform.position);
                    }
                    else
                    {
                        localPos = transform.InverseTransformPoint(aircraft.transform.position);
                    }

                    if (TargetDetect(localPos, true))
                    {
                        if (!scannedAircrafts.Exists(x => x == aircraft))
                            scannedAircrafts.Add(aircraft);
                    }
                    else if (scannedAircrafts.Exists(x => x == aircraft))
                    {
                        scannedAircrafts.Remove(aircraft);
                    }
                }

                bool isLockedM = false;
                foreach (Missile missle in AircraftManager.Missles)
                {
                    if (Vector3.Distance(transform.position, missle.transform.position) <= maxScanRange * 1000)
                    {
                        if (!scannedMissles.Exists(x => x == missle))
                        {
                            scannedMissles.Add(missle);
                        }

                        if (radarCarrier == RadarCarrier.Aircraft)
                        {
                            if (missle.target == parentAircraft.transform)
                            {
                                isLockedM = true;
                            }
                        }
                    }
                    else if (scannedMissles.Exists(x => x == missle))
                    {
                        scannedMissles.Remove(missle);
                    }
                }
                isLocked = isLockedM;
            }
            */

            if(!IsTracking)
            {
                // z-pattern scan
                if (dwellTimer * 1000 >= dwellTime) // after dwell completed, do the scan and move to next cell
                {
                    int scanTimes = Mathf.FloorToInt(dwellTimer * 1000 / dwellTime);

                    dwellTimer = 0;
                    int nextScanX = scanIndex.x + scanTimes;
                    if (nextScanX > HorizontalCellCount)
                    {
                        scanIndex.y++;
                        nextScanX -= HorizontalCellCount;
                        scanIndex.x = nextScanX;
                    }
                    else
                    {
                        scanIndex.x = nextScanX;
                    }

                    if(scanIndex.y > VerticalCellCount)
                    {
                        scanIndex.y -= VerticalCellCount;
                    }

                    CellScan();

                    dwellTimer -= dwellTime * scanTimes / 1000;
                }

                dwellTimer += dt;
            }
            else
            {
                if (TargetDetect(lockedAircraft.transform.position))
                {
                    if (!scannedAircrafts.Exists(x => x == lockedAircraft))
                        scannedAircrafts.Add(lockedAircraft);
                }
                else if (scannedAircrafts.Exists(x => x == lockedAircraft))
                {
                    scannedAircrafts.Remove(lockedAircraft);
                }
            }
        }

        private void CellScan()
        {

        }

        protected override void OnModeChanged(RadarMode mode)
        {
            base.OnModeChanged(mode);
            switch (mode)
            {
                case RadarMode.STT:
                    HUDDrawer.Instance.HideAllHud();
                    currentScanAngleX = maxScanAngleX;
                    currentScanAngleY = maxScanAngleY;
                    scannedAircrafts.Clear();
                    break;
            }
        }

        protected override void OnLostLock()
        {
            base.OnLostLock();
            SetMode(RadarMode.TWS);
        }

        protected override void QuitHmdMode()
        {
            SetMode(RadarMode.TWS);
        }

        public override void LockAircraft(Aircraft aircraft, bool switchMode = false)
        {
            base.LockAircraft(aircraft);
            if(switchMode && aircraft != null)
                SetMode(RadarMode.STT);
        }

        public override void UpdateTransmisson()
        {
            transmitTimer -= Time.deltaTime;
            if (transmitTimer < 0)
            {
                transmitTimer = transmissonDelay;
                foreach (Aircraft aircraft in scannedAircrafts)
                {
                    if(aircraft == lockedAircraft)
                        continue;

                    if (aircraft.rwr != null && UnityEngine.Random.value <= 0.1f)
                    {
                        float dst = Vector3.Distance(transform.position, aircraft.transform.position);

                        if (dst > 20000)
                        {
                            aircraft.rwr.TransmittObjectData(RWRModule.TargetType.Unknown, gameObject, displayName, false, transform.position);
                        }
                        else if(dst > 5000)
                        {
                            aircraft.rwr.TransmittObjectData(RWRModule.TargetType.Aircraft, gameObject, displayName, false, transform.position);
                        }
                    }
                }
            }

            foreach (Aircraft aircraft in scannedAircrafts)
            {
                if (aircraft == lockedAircraft)
                    continue;

                if (aircraft.rwr != null)
                {
                    float dst = Vector3.Distance(transform.position, aircraft.transform.position);

                    if (dst <= 5000)
                    {
                        //bool needAlarm = aircraft.rwr.IsExistedInReceivedObjects(gameObject);
                        aircraft.rwr.TransmittObjectData(RWRModule.TargetType.Aircraft, gameObject, displayName, false, transform.position, true);
                    }
                }
            }

            if(lockedAircraft != null && lockedAircraft.rwr != null)
                lockedAircraft.rwr.TransmittObjectData(RWRModule.TargetType.Aircraft, gameObject, displayName, true, transform.position, false);
        }
    }
}
