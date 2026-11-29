using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace AeroSim.UI
{
    public class RadarLockIndicator : MonoBehaviour
    {
        public GameObject displayObject;
        public Vector3 targetWorldPos;
        public RectTransform uiTransform;

        public TMP_Text relativeHeight;
        public TMP_Text relativeSpeed;
        public TMP_Text distance;
        public RectTransform velocityIndicator;

        void Start()
        {
            uiTransform = GetComponent<RectTransform>();
        }

        public void LateUpdate() // use late update to make sure it will be displayed in correct position
        {
            Vector3 posOnScreen = Camera.main.WorldToScreenPoint(targetWorldPos);
            if(posOnScreen.z > 0)
            {
                uiTransform.position = new Vector3(posOnScreen.x, posOnScreen.y, uiTransform.position.z);

                if (!displayObject.activeSelf)
                    displayObject.SetActive(true);
            }
            else if(displayObject.activeSelf)
            {
                displayObject.SetActive(false);
            }
        }

        public void UpdateState(Vector3 pos, float relativeHeight, float relativeSpeed, float distance, float vectorAngle)
        {
            targetWorldPos = pos;
            this.relativeHeight.text = $"{relativeHeight} km";
            this.relativeSpeed.text = $"{relativeSpeed} m/s";
            this.distance.text = $"{distance} km";
            velocityIndicator.localEulerAngles = new Vector3(0, 0, vectorAngle);
        }
    }
}
