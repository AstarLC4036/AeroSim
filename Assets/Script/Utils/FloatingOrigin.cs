using AeroSim.InputSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AeroSim.Utils
{
    public class FloatingOrigin : MonoBehaviour
    {
        private static FloatingOrigin instance;
        public static FloatingOrigin Instance => instance;

        public float limit;
        public Transform centerObject;
        public Transform[] externalObjects;
        public Transform particleRoot;

        public static Vector3 origin;

        public static Action<Vector3> onOriginChange = (delta) => { };
        
        // Renderering
        public readonly int worldOffsetPropSkybox = Shader.PropertyToID("_WorldOriginOffset");

        public Material terrainMaterial;

        private void Awake()
        {
            instance = this;
        }

        void Start()
        {
            onOriginChange += ShiftOrigin;

            // reset shaders
            if (terrainMaterial != null)
            {
                terrainMaterial.SetVector("_WorldOffset", -origin);
            }
        }

        // Update is called once per frame
        void LateUpdate()
        {
            if(centerObject.position.x > limit)
            {
                int multiply = (int)(centerObject.position.x / limit);
                onOriginChange(new Vector3(-limit * multiply, 0, 0));
            }
            else if(centerObject.position.x < -limit)
            {
                int multiply = (int)(centerObject.position.x / -limit);
                onOriginChange(new Vector3(multiply * limit, 0, 0));
            }
            if(centerObject.position.y > limit)
            {
                int multiply = (int)(centerObject.position.y / limit);
                onOriginChange(new Vector3(0, multiply * -limit, 0));
            }
            else if(centerObject.position.y < -limit)
            {
                int multiply = (int)(centerObject.position.y / -limit);
                onOriginChange(new Vector3(0, multiply * limit, 0));
            }
            if(centerObject.position.z > limit)
            {
                int multiply = (int)(centerObject.position.z / limit);
                onOriginChange(new Vector3(0, 0, multiply * -limit));
            }
            else if(centerObject.position.z < -limit)
            {
                int multiply = (int)(centerObject.position.z / -limit);
                onOriginChange(new Vector3(0, 0, multiply * limit));
            }
        }

        void ShiftOrigin(Vector3 delta)
        {
            origin += delta;

            centerObject.position += delta;
            foreach (Transform ext in externalObjects)
                ext.position += delta;

            // Set terrain shader offset
            if (terrainMaterial != null)
            {
                terrainMaterial.SetVector("_WorldOffset", -origin);
            }
        }

        private void OnApplicationQuit()
        {
            origin = Vector3.zero;
            onOriginChange -= ShiftOrigin;

            // reset shaders
            if (terrainMaterial != null)
            {
                terrainMaterial.SetVector("_WorldOffset", Vector4.zero);
            }
        }
    }
}