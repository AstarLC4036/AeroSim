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
        public float twsUpdateCycleTime = 0.1f;

        public int VerticalCellCount => Mathf.FloorToInt(currentScanAngleY * 2 / beamAngle);
        public int HorizontalCellCount => Mathf.FloorToInt(currentScanAngleX * 2 / beamAngle);
        public Vector2Int CellIndex => currentCellIndex;
        public Vector2 CellNormalizedPosition => new Vector2(currentCellIndex.x / (float)HorizontalCellCount, currentCellIndex.y / (float)VerticalCellCount);
        private Vector2Int scanIndex = new Vector2Int(0,0);
        private Vector2Int currentCellIndex = new Vector2Int(0, 0);
        private float dwellTimer = 0;
        private float transmissonDelay = 1;
        private float transmitTimer = 0;

        public Queue<RadarTrackInfo> twsUpdateQueue = new Queue<RadarTrackInfo>();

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

                if (dwellTimer * 1000 >= dwellTime) // after dwell completed, do the scan and move to next cell
                {
                    int scanTimes = Mathf.CeilToInt(dwellTimer * 1000 / dwellTime);
                    dwellTimer -= scanTimes * dwellTime / 1000; ;

                    for(int i = 0; i < scanTimes; i++)
                    {
                        Vector3 beamDir;
                        if (radarMode == RadarMode.TWS && twsUpdateQueue.TryDequeue(out RadarTrackInfo trackInfo)) // tracked target update, use the measured position to calculate the beam direction
                        {
                            trackInfo.updateDeadline = twsUpdateCycleTime;
                            //beamDir = transform.InverseTransformDirection(trackInfo.measuredPosition - transform.position).normalized; // transform to local space
                            //currentCellIndex = scanIndex;

                            ClampTWSScanIndex(trackInfo, out beamDir, out currentCellIndex);
                        }
                        else // z-pattern scan
                        {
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

                            if (scanIndex.y > VerticalCellCount)
                            {
                                scanIndex.y -= VerticalCellCount;
                            }

                            beamDir = new Vector3(
                                Mathf.Tan((-currentScanAngleX + 2 * currentScanAngleX * CellNormalizedPosition.x) * Mathf.Deg2Rad), 
                                Mathf.Tan((currentScanAngleY - 2 * currentScanAngleY * CellNormalizedPosition.y) * Mathf.Deg2Rad),
                                1);

                            currentCellIndex = scanIndex;
                        }
                        // scan
                        CellScan(beamDir);
                    }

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

        void ClampTWSScanIndex(RadarTrackInfo trackInfo, out Vector3 beamDir, out Vector2Int cellIndex)
        {
            Vector3 localDir = transform.InverseTransformDirection(
trackInfo.measuredPosition - transform.position).normalized;

            // TODO: clamp beamDir to scan angle
            float az = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;
            float el = Mathf.Atan2(localDir.y, localDir.z) * Mathf.Rad2Deg;

            float normX = (az + currentScanAngleX) / (2f * currentScanAngleX);
            float normY = (currentScanAngleY - el) / (2f * currentScanAngleY);

            normX = Mathf.Clamp01(normX);
            normY = Mathf.Clamp01(normY);

            int cellX = Mathf.Clamp(
                Mathf.RoundToInt(normX * HorizontalCellCount),
                0, HorizontalCellCount - 1);
            int cellY = Mathf.Clamp(
                Mathf.RoundToInt(normY * VerticalCellCount),
                0, VerticalCellCount - 1);

            cellIndex = new Vector2Int(cellX, cellY);

            Vector2 cellNorm = CellNormalizedPosition;
            float beamAz = -currentScanAngleX + 2f * currentScanAngleX * cellNorm.x;
            float beamEl = currentScanAngleY - 2f * currentScanAngleY * cellNorm.y;

            beamDir = new Vector3(
                Mathf.Tan(beamAz * Mathf.Deg2Rad),
                Mathf.Tan(beamEl * Mathf.Deg2Rad),
                1f).normalized;
        }

        protected override void UpdateTrackInfo(float dt)
        {
            for (int i = trackedTargets.Count - 1; i >= 0; i--) // because we may remove items from the list, iterate backwards to avoid index issues
            {
                RadarTrackInfo trackInfo = trackedTargets[i];
                if (trackInfo == null) continue;

                // update position
                trackInfo.measuredPosition += trackInfo.measuredVelocity * dt;

                // register TWS targets
                trackInfo.updateDeadline -= dt;
                if(trackInfo.updateDeadline <= 0)
                {
                    twsUpdateQueue.Enqueue(trackInfo);
                    //trackInfo.updateDeadline = twsUpdateCycleTime; // reset this after tws scan
                }

                // remove lost tracks
                trackInfo.lostTrackDeadline -= dt;
                if(trackInfo.lostTrackDeadline <= 0)
                {
                    trackedTargets.Remove(trackInfo);
                }
            }
        }

        private void CellScan(Vector3 beamDir)
        {
            for(int i = 0; i < AircraftManager.Aircrafts.Count; i++)
            {
                Aircraft aircraft = AircraftManager.Aircrafts[i];

                if(aircraft == parentAircraft)
                    continue;

                Vector3 localPos = transform.InverseTransformPoint(aircraft.transform.position);

                if(BeamDetect(beamDir, localPos))
                {
                    float offBoresightAngle = Vector3.Angle(beamDir, Vector3.forward);
                    float dst = localPos.magnitude;
                    float power = RxPower(dst, aircraft.radarRCS, Mathf.Cos(offBoresightAngle * Mathf.Deg2Rad));
                    float snr = power / 1e-14f; // TODO: dynamic noise power

                    //Debug.Log($"find target 1 {offBoresightAngle} {dst} {power} {snr}");

                    if (snr > thresholdSNR)
                    {
                        // TODO: Raycast detect
                        RadarTrackInfo trackInfo = trackedTargets.Find(x => x.relatedComponent == aircraft);
                        if (trackInfo == null)
                        {
                            RadarTrackInfo trkInfo = new RadarTrackInfo(aircraft, RadarTrackInfo.TrackType.Aircraft)
                            {
                                measuredPosition = aircraft.transform.position,
                                measuredVelocity = aircraft.Velocity,
                                updateDeadline = twsUpdateCycleTime,
                                lostTrackDeadline = lostTrackTime
                            };
                            trackedTargets.Add(trkInfo);
                        }
                        else // scaned again, update the track info
                        {
                            trackInfo.measuredPosition = aircraft.transform.position;
                            trackInfo.measuredVelocity = aircraft.Velocity;
                            trackInfo.updateDeadline = twsUpdateCycleTime;
                            trackInfo.lostTrackDeadline = lostTrackTime;
                        }
                    }
                }
            }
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
