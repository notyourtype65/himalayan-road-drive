using System.Collections.Generic;
using UnityEngine;

namespace HimalayanRoadDrive
{
    public class VehicleVisuals
    {
        public Transform bodyTiltRoot;
        public Transform steeringWheel;
        public Transform doorPivot;
        public Transform driverEyeAnchor;
        public readonly List<Transform> wheelSpinTransforms = new List<Transform>();
        public readonly List<Transform> frontSteerPivots = new List<Transform>();
        public readonly List<Material> brakeLightMaterials = new List<Material>();
        public readonly List<Material> indicatorLeftMaterials = new List<Material>();
        public readonly List<Material> indicatorRightMaterials = new List<Material>();
        public readonly List<Material> headlightMaterials = new List<Material>();
        public Light headlightSpot;
        public Material glassMaterial;
    }

    /// <summary>
    /// Builds an HRTC-style hill bus hero vehicle from built-in primitives with
    /// separate wheel/steer pivots, hinged left door, interior steering wheel, and lighting.
    /// </summary>
    public static class VehicleVisualBuilder
    {
        public static VehicleVisuals BuildHRTCBus(Transform root)
        {
            var v = new VehicleVisuals();

            var bodyTilt = new GameObject("BodyTiltRoot").transform;
            bodyTilt.SetParent(root, false);
            v.bodyTiltRoot = bodyTilt;

            var creamMat = MaterialFactory.CreateLit("HRTC_Cream", new Color(0.92f, 0.94f, 0.90f), 0.55f, 0.15f);
            var hrtcGreen = MaterialFactory.CreateLit("HRTC_Green", new Color(0.06f, 0.45f, 0.34f), 0.58f, 0.22f);
            var navyTrim = MaterialFactory.CreateLit("HRTC_Navy", new Color(0.08f, 0.16f, 0.28f), 0.48f, 0.25f);
            var darkMat = MaterialFactory.CreateLit("Trim_Dark", new Color(0.12f, 0.14f, 0.17f), 0.28f, 0.2f);
            var chromeMat = MaterialFactory.CreateLit("Chrome", new Color(0.86f, 0.88f, 0.90f), 0.85f, 0.92f);
            var tarpMat = MaterialFactory.CreateLit("Roof_Tarp", new Color(0.12f, 0.25f, 0.68f), 0.22f, 0.0f);
            var tireMat = MaterialFactory.CreateLit("Tire_Rubber", new Color(0.10f, 0.11f, 0.12f), 0.18f, 0.05f);
            var rimMat = MaterialFactory.CreateLit("Alloy_Rim", new Color(0.75f, 0.78f, 0.82f), 0.72f, 0.85f);
            var glassMat = MaterialFactory.CreateGlass("Bus_Glass", new Color(0.08f, 0.12f, 0.18f, 0.42f), 0.94f);
            v.glassMaterial = glassMat;

            // Main lower green skirt + upper cream coach shell (+Z forward)
            var lowerShell = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lowerShell.name = "LowerCoachBody";
            lowerShell.transform.SetParent(bodyTilt, false);
            lowerShell.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            lowerShell.transform.localScale = new Vector3(2.50f, 1.12f, 9.2f);
            lowerShell.GetComponent<Renderer>().sharedMaterial = hrtcGreen;
            Object.Destroy(lowerShell.GetComponent<Collider>());

            var navyBand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            navyBand.transform.SetParent(bodyTilt, false);
            navyBand.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            navyBand.transform.localScale = new Vector3(2.54f, 0.24f, 9.24f);
            navyBand.GetComponent<Renderer>().sharedMaterial = navyTrim;
            Object.Destroy(navyBand.GetComponent<Collider>());

            var upperBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            upperBack.name = "UpperCoachRoof";
            upperBack.transform.SetParent(bodyTilt, false);
            upperBack.transform.localPosition = new Vector3(0f, 2.98f, 0f);
            upperBack.transform.localScale = new Vector3(2.48f, 0.28f, 9.0f);
            upperBack.GetComponent<Renderer>().sharedMaterial = creamMat;
            Object.Destroy(upperBack.GetComponent<Collider>());

            // Corner pillars framing panoramic glass windows so Driver POV sees cleanly outside
            float[] pzList = { -4.45f, -1.6f, 1.4f, 4.45f };
            foreach (float pz in pzList)
            foreach (float sx in new[] { -1.20f, 1.20f })
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.transform.SetParent(bodyTilt, false);
                p.transform.localPosition = new Vector3(sx, 2.25f, pz);
                p.transform.localScale = new Vector3(0.14f, 1.38f, 0.18f);
                p.GetComponent<Renderer>().sharedMaterial = creamMat;
                Object.Destroy(p.GetComponent<Collider>());
            }

            // Rear panel & windshield glass
            var rearWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rearWall.transform.SetParent(bodyTilt, false);
            rearWall.transform.localPosition = new Vector3(0f, 2.22f, -4.52f);
            rearWall.transform.localScale = new Vector3(2.46f, 1.32f, 0.14f);
            rearWall.GetComponent<Renderer>().sharedMaterial = creamMat;
            Object.Destroy(rearWall.GetComponent<Collider>());

            var windshield = GameObject.CreatePrimitive(PrimitiveType.Cube);
            windshield.name = "FrontWindshield";
            windshield.transform.SetParent(bodyTilt, false);
            windshield.transform.localPosition = new Vector3(0f, 2.26f, 4.50f);
            windshield.transform.localScale = new Vector3(2.26f, 1.18f, 0.06f);
            windshield.GetComponent<Renderer>().sharedMaterial = glassMat;
            Object.Destroy(windshield.GetComponent<Collider>());

            // Rooftop luggage carrier + tarpaulin bundle
            var tarp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tarp.transform.SetParent(bodyTilt, false);
            tarp.transform.localPosition = new Vector3(0f, 3.36f, -0.4f);
            tarp.transform.localScale = new Vector3(1.7f, 0.45f, 2.5f);
            tarp.GetComponent<Renderer>().sharedMaterial = tarpMat;
            Object.Destroy(tarp.GetComponent<Collider>());

            // Rear roof ladder
            foreach (float lx in new[] { -0.96f, -0.72f })
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rail.transform.SetParent(bodyTilt, false);
                rail.transform.localPosition = new Vector3(lx, 1.95f, -4.68f);
                rail.transform.localScale = new Vector3(0.05f, 1.05f, 0.05f);
                rail.GetComponent<Renderer>().sharedMaterial = chromeMat;
                Object.Destroy(rail.GetComponent<Collider>());
            }

            // Bumpers
            foreach (float bz in new[] { 4.66f, -4.66f })
            {
                var bmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bmp.transform.SetParent(bodyTilt, false);
                bmp.transform.localPosition = new Vector3(0f, 0.46f, bz);
                bmp.transform.localScale = new Vector3(2.58f, 0.28f, 0.28f);
                bmp.GetComponent<Renderer>().sharedMaterial = darkMat;
                Object.Destroy(bmp.GetComponent<Collider>());
            }

            // Hinged Left Driver/Boarding Door Pivot
            var doorPivot = new GameObject("DriverDoorPivot").transform;
            doorPivot.SetParent(bodyTilt, false);
            doorPivot.localPosition = new Vector3(-1.26f, 1.52f, 3.65f);
            var doorPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorPanel.transform.SetParent(doorPivot, false);
            doorPanel.transform.localPosition = new Vector3(0f, 0f, -0.52f);
            doorPanel.transform.localScale = new Vector3(0.08f, 1.90f, 1.02f);
            doorPanel.GetComponent<Renderer>().sharedMaterial = hrtcGreen;
            Object.Destroy(doorPanel.GetComponent<Collider>());
            v.doorPivot = doorPivot;

            // Interior Dashboard, Steering Wheel, and Driver Eye Anchor (India RHD: right side +X)
            var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dash.transform.SetParent(bodyTilt, false);
            dash.transform.localPosition = new Vector3(0f, 1.58f, 4.02f);
            dash.transform.localScale = new Vector3(2.26f, 0.42f, 0.65f);
            dash.GetComponent<Renderer>().sharedMaterial = darkMat;
            Object.Destroy(dash.GetComponent<Collider>());

            var wheelPivot = new GameObject("SteeringWheelPivot").transform;
            wheelPivot.SetParent(bodyTilt, false);
            wheelPivot.localPosition = new Vector3(0.58f, 1.88f, 3.62f);
            wheelPivot.localRotation = Quaternion.Euler(35f, 0f, 0f);
            var swRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            swRim.transform.SetParent(wheelPivot, false);
            swRim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            swRim.transform.localScale = new Vector3(0.46f, 0.03f, 0.46f);
            swRim.GetComponent<Renderer>().sharedMaterial = darkMat;
            Object.Destroy(swRim.GetComponent<Collider>());
            var swMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            swMarker.transform.SetParent(wheelPivot, false);
            swMarker.transform.localPosition = new Vector3(0f, 0.21f, 0f);
            swMarker.transform.localScale = new Vector3(0.06f, 0.07f, 0.06f);
            swMarker.GetComponent<Renderer>().sharedMaterial = MaterialFactory.CreateLit("WheelMarker", new Color(0.96f, 0.62f, 0.05f));
            Object.Destroy(swMarker.GetComponent<Collider>());
            v.steeringWheel = wheelPivot;

            var eye = new GameObject("DriverEyeAnchor").transform;
            eye.SetParent(bodyTilt, false);
            eye.localPosition = new Vector3(0.58f, 2.26f, 2.95f);
            v.driverEyeAnchor = eye;

            // Headlights, Brake Lights, and Turn Indicators
            var hlMat = MaterialFactory.CreateEmissive("Headlamp", Color.white, new Color(1f, 0.92f, 0.68f), 2.4f);
            var brMat = MaterialFactory.CreateEmissive("Brakelight", new Color(0.55f, 0.05f, 0.05f), Color.red, 0.5f);
            var indLMat = MaterialFactory.CreateEmissive("IndicatorL", new Color(0.45f, 0.25f, 0f), new Color(1f, 0.62f, 0f), 0f);
            var indRMat = MaterialFactory.CreateEmissive("IndicatorR", new Color(0.45f, 0.25f, 0f), new Color(1f, 0.62f, 0f), 0f);
            v.headlightMaterials.Add(hlMat);
            v.brakeLightMaterials.Add(brMat);
            v.indicatorLeftMaterials.Add(indLMat);
            v.indicatorRightMaterials.Add(indRMat);

            foreach (float sx in new[] { -0.92f, 0.92f })
            {
                var hl = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hl.transform.SetParent(bodyTilt, false);
                hl.transform.localPosition = new Vector3(sx, 0.95f, 4.62f);
                hl.transform.localScale = new Vector3(0.36f, 0.22f, 0.08f);
                hl.GetComponent<Renderer>().sharedMaterial = hlMat;
                Object.Destroy(hl.GetComponent<Collider>());

                var bl = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bl.transform.SetParent(bodyTilt, false);
                bl.transform.localPosition = new Vector3(sx, 0.95f, -4.62f);
                bl.transform.localScale = new Vector3(0.38f, 0.22f, 0.08f);
                bl.GetComponent<Renderer>().sharedMaterial = brMat;
                Object.Destroy(bl.GetComponent<Collider>());

                var indMat = sx < 0 ? indLMat : indRMat;
                foreach (float iz in new[] { 4.63f, -4.63f })
                {
                    var ind = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    ind.transform.SetParent(bodyTilt, false);
                    ind.transform.localPosition = new Vector3(sx * 1.18f, 0.72f, iz);
                    ind.transform.localScale = new Vector3(0.18f, 0.12f, 0.08f);
                    ind.GetComponent<Renderer>().sharedMaterial = indMat;
                    Object.Destroy(ind.GetComponent<Collider>());
                }
            }

            // Headlight SpotLight beam
            var beamObj = new GameObject("HeadlightSpotLight");
            beamObj.transform.SetParent(root, false);
            beamObj.transform.localPosition = new Vector3(0f, 1.05f, 4.7f);
            beamObj.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            var spot = beamObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.94f, 0.78f);
            spot.range = 62f;
            spot.spotAngle = 48f;
            spot.intensity = 3.2f;
            v.headlightSpot = spot;

            // 4 Heavy Bus Wheels with Front Steer Pivots
            Vector3[] wPos =
            {
                new Vector3(-1.22f, 0.54f,  2.55f), // FL
                new Vector3( 1.22f, 0.54f,  2.55f), // FR
                new Vector3(-1.14f, 0.54f, -2.45f), // RL
                new Vector3( 1.14f, 0.54f, -2.45f), // RR
            };
            for (int i = 0; i < wPos.Length; i++)
            {
                var pivot = new GameObject("WheelPivot_" + i).transform;
                pivot.SetParent(root, false);
                pivot.localPosition = wPos[i];

                var spin = new GameObject("WheelSpin_" + i).transform;
                spin.SetParent(pivot, false);

                var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tire.transform.SetParent(spin, false);
                tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tire.transform.localScale = new Vector3(1.08f, i >= 2 ? 0.28f : 0.18f, 1.08f);
                tire.GetComponent<Renderer>().sharedMaterial = tireMat;
                Object.Destroy(tire.GetComponent<Collider>());

                var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.transform.SetParent(spin, false);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                rim.transform.localScale = new Vector3(0.58f, i >= 2 ? 0.30f : 0.20f, 0.58f);
                rim.GetComponent<Renderer>().sharedMaterial = rimMat;
                Object.Destroy(rim.GetComponent<Collider>());

                v.wheelSpinTransforms.Add(spin);
                if (i < 2) v.frontSteerPivots.Add(pivot);
            }

            return v;
        }
    }
}
