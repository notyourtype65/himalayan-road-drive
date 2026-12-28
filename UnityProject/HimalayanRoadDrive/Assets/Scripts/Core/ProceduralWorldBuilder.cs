using System.Collections.Generic;
using UnityEngine;

namespace HimalayanRoadDrive
{
    public class WorldBuildResult
    {
        public Transform root;
        public Material roadMaterial;
        public readonly List<Light> nightLights = new List<Light>();
        public readonly List<Material> lampMaterials = new List<Material>();
        public Vector3 cannonPosition;
        public Quaternion cannonRotation;
    }

    /// <summary>
    /// Procedurally constructs the NH-5 Himalayan mountain highway using only built-in Unity primitives and meshes:
    /// asphalt road ribbon, guardrails/stone parapets, cliff & valley slopes, snow peaks, Dhalli Tunnel,
    /// tiered pine/deodar trees, town gantries, HP-style petrol pump terrace with props, and street lights.
    /// </summary>
    public static class ProceduralWorldBuilder
    {
        public static WorldBuildResult Build(RouteSpline route, Transform parent = null)
        {
            var result = new WorldBuildResult();
            var rootObj = new GameObject("NH5_HimalayanWorld");
            if (parent != null) rootObj.transform.SetParent(parent, false);
            result.root = rootObj.transform;

            // Shared PBR materials
            var roadMat = MaterialFactory.CreateLit("NH5_Asphalt", Color.white, 0.22f, 0.05f);
            roadMat.mainTexture = MaterialFactory.CreateAsphaltTexture(512, 512);
            roadMat.mainTextureScale = new Vector2(1f, 1f);
            result.roadMaterial = roadMat;

            var rockMat = MaterialFactory.CreateLit("Himalayan_Rock", new Color(0.42f, 0.40f, 0.37f), 0.12f, 0.0f);
            var valleyMat = MaterialFactory.CreateLit("Valley_Forest", new Color(0.24f, 0.34f, 0.23f), 0.10f, 0.0f);
            var snowMat = MaterialFactory.CreateLit("Himalayan_Snow", new Color(0.84f, 0.88f, 0.94f), 0.18f, 0.0f);
            var wallMat = MaterialFactory.CreateLit("Stone_Parapet", new Color(0.55f, 0.53f, 0.49f), 0.14f, 0.0f);
            var steelMat = MaterialFactory.CreateLit("Steel_Rail", new Color(0.68f, 0.72f, 0.77f), 0.55f, 0.72f);
            var hazardMat = MaterialFactory.CreateLit("Hazard_Stripe", Color.white, 0.32f, 0.1f);
            hazardMat.mainTexture = MaterialFactory.CreateHazardStripeTexture(128);
            var tunnelMat = MaterialFactory.CreateLit("Dhalli_Tunnel_Concrete", new Color(0.36f, 0.38f, 0.41f), 0.18f, 0.05f);
            var trunkMat = MaterialFactory.CreateLit("Deodar_Bark", new Color(0.34f, 0.24f, 0.16f), 0.10f, 0.0f);
            var pineMat = MaterialFactory.CreateLit("Deodar_Needles", new Color(0.14f, 0.30f, 0.17f), 0.14f, 0.0f);
            var lampMat = MaterialFactory.CreateEmissive("Lamp_Glow", new Color(1f, 0.95f, 0.82f), new Color(1f, 0.78f, 0.42f), 2.4f);
            result.lampMaterials.Add(lampMat);

            BuildRoadMesh(route, rootObj.transform, roadMat);
            BuildMountainSkirts(route, rootObj.transform, rockMat, valleyMat, snowMat);
            BuildGuardrailsAndWalls(route, rootObj.transform, wallMat, steelMat, hazardMat);
            BuildDhalliTunnel(route, rootObj.transform, tunnelMat, hazardMat, lampMat, result.nightLights);
            BuildPineForest(route, rootObj.transform, trunkMat, pineMat, snowMat);
            BuildDistantSnowPeaks(route, rootObj.transform, rockMat, snowMat);
            BuildTownLandmarksAndLights(route, rootObj.transform, wallMat, steelMat, lampMat, result.nightLights);
            BuildPetrolStationAndCannonPad(route, rootObj.transform, result, wallMat, steelMat, lampMat);

            return result;
        }

        private static void BuildRoadMesh(RouteSpline route, Transform parent, Material roadMat)
        {
            const int segs = 320;
            float hw = RouteSpline.RoadHalfWidth + 0.4f;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float d = (i / (float)segs) * route.TotalLength;
                RouteSample sm = route.SampleAtDistance(d);
                verts[i * 2] = sm.position - sm.right * hw;
                verts[i * 2 + 1] = sm.position + sm.right * hw;

                float vCoord = d / 14f;
                uvs[i * 2] = new Vector2(0f, vCoord);
                uvs[i * 2 + 1] = new Vector2(1f, vCoord);

                if (i < segs)
                {
                    int a = i * 2, b = a + 1, c = a + 2, dd = a + 3;
                    int ti = i * 6;
                    tris[ti] = a; tris[ti + 1] = c; tris[ti + 2] = b;
                    tris[ti + 3] = b; tris[ti + 4] = c; tris[ti + 5] = dd;
                }
            }

            var mesh = new Mesh { name = "NH5_RoadMesh" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("NH5_AsphaltRoad");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = roadMat;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        private static void BuildMountainSkirts(RouteSpline route, Transform parent, Material rockMat, Material valleyMat, Material snowMat)
        {
            const int segs = 160;
            float[] offsets = { 0.2f, 5.5f, 18f, 45f, 95f };

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                float side = sideIdx == 0 ? -1f : 1f;
                int rings = offsets.Length;
                var verts = new Vector3[(segs + 1) * rings];
                var uvs = new Vector2[(segs + 1) * rings];
                var tris = new List<int>(segs * (rings - 1) * 6);

                for (int i = 0; i <= segs; i++)
                {
                    float d = (i / (float)segs) * route.TotalLength;
                    RouteSample sm = route.SampleAtDistance(d);
                    bool inTunnel = route.IsInTunnel(d);
                    float cliffFactor = Mathf.Clamp01((side * sm.cliffSide + 1f) * 0.5f);

                    for (int r = 0; r < rings; r++)
                    {
                        float off = RouteSpline.RoadHalfWidth + 0.35f + offsets[r];
                        float noise = Mathf.Sin(d * 0.025f + r * 1.6f + side) * 2.8f + Mathf.Cos(d * 0.055f - r) * 1.4f;
                        float dy;
                        if (inTunnel && r >= 1)
                        {
                            dy = r == 1 ? 6f : 14f + offsets[r] * 0.58f + noise;
                        }
                        else
                        {
                            float cliffH = r == 0 ? -0.1f : r == 1 ? 4.5f + noise * 0.4f : r == 2 ? 16f + noise : r == 3 ? 38f + noise * 2f : 72f + noise * 3f;
                            float valleyH = r == 0 ? -0.15f : r == 1 ? -2.2f + noise * 0.2f : r == 2 ? -12f + noise : r == 3 ? -34f + noise * 1.5f : -72f + noise * 2.5f;
                            dy = Mathf.Lerp(valleyH, cliffH, cliffFactor);
                        }
                        verts[i * rings + r] = sm.position + sm.right * (side * off) + Vector3.up * dy;
                        uvs[i * rings + r] = new Vector2(d / 20f, offsets[r] / 12f);

                        if (i < segs && r < rings - 1)
                        {
                            int a = i * rings + r;
                            int b = a + 1;
                            int c = a + rings;
                            int dd = c + 1;
                            if (side > 0f) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(dd); }
                            else           { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(dd); tris.Add(c); }
                        }
                    }
                }

                var mesh = new Mesh { name = side < 0 ? "TerrainLeft" : "TerrainRight" };
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris.ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                var go = new GameObject(side < 0 ? "MountainSlope_Left" : "MountainSlope_Right");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = sideIdx == 0 ? rockMat : valleyMat;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            // Soft snow-cap ribbon perched along upper ridge line for unmistakable Himalayan mood
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "HighRidgeSnowMarker";
            cap.transform.SetParent(parent, false);
            cap.transform.position = new Vector3(-220f, 165f, 1200f);
            cap.transform.localScale = new Vector3(140f, 22f, 240f);
            cap.transform.rotation = Quaternion.Euler(0f, 18f, 12f);
            cap.GetComponent<Renderer>().sharedMaterial = snowMat;
            Object.Destroy(cap.GetComponent<Collider>());
        }

        private static void BuildGuardrailsAndWalls(RouteSpline route, Transform parent, Material wallMat, Material steelMat, Material hazardMat)
        {
            var group = new GameObject("GuardrailsAndWalls").transform;
            group.SetParent(parent, false);

            for (float d = 14f; d < route.TotalLength - 14f; d += 12f)
            {
                if (route.IsInTunnel(d)) continue;
                // Keep clear opening at the Shimla HP Petrol Pump pull-out (d = 95..138)
                if (d > 92f && d < 140f) continue;

                RouteSample sm = route.SampleAtDistance(d);
                float valleySign = -sm.cliffSide;
                Vector3 pos = sm.position + sm.right * (valleySign * (RouteSpline.RoadHalfWidth + 0.55f));
                Quaternion rot = Quaternion.LookRotation(sm.tangent, Vector3.up);

                bool isParapet = ((int)(d / 48f) % 2) == 0;
                if (isParapet)
                {
                    var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    block.name = "StoneParapet";
                    block.transform.SetParent(group, false);
                    block.transform.position = pos + Vector3.up * 0.45f;
                    block.transform.rotation = rot;
                    block.transform.localScale = new Vector3(0.55f, 0.9f, 5.4f);
                    block.GetComponent<Renderer>().sharedMaterial = wallMat;
                }
                else
                {
                    var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rail.name = "SteelGuardrail";
                    rail.transform.SetParent(group, false);
                    rail.transform.position = pos + Vector3.up * 0.68f;
                    rail.transform.rotation = rot;
                    rail.transform.localScale = new Vector3(0.14f, 0.30f, 11.4f);
                    rail.GetComponent<Renderer>().sharedMaterial = steelMat;

                    var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.name = "HazardPost";
                    post.transform.SetParent(group, false);
                    post.transform.position = pos + Vector3.up * 0.52f;
                    post.transform.rotation = rot;
                    post.transform.localScale = new Vector3(0.18f, 1.05f, 0.22f);
                    post.GetComponent<Renderer>().sharedMaterial = hazardMat;
                }
            }
        }

        private static void BuildDhalliTunnel(RouteSpline route, Transform parent, Material tunnelMat, Material hazardMat, Material lampMat, List<Light> nightLights)
        {
            var group = new GameObject("DhalliTunnel").transform;
            group.SetParent(parent, false);

            float startD = route.TunnelStartT * route.TotalLength;
            float endD = route.TunnelEndT * route.TotalLength;
            float hw = RouteSpline.RoadHalfWidth + 1.15f;

            for (float d = startD; d <= endD; d += 10f)
            {
                RouteSample sm = route.SampleAtDistance(d);
                Quaternion rot = Quaternion.LookRotation(sm.tangent, Vector3.up);

                // Left & right tunnel walls + overhead ceiling slab
                for (int side = -1; side <= 1; side += 2)
                {
                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.name = "TunnelWall";
                    wall.transform.SetParent(group, false);
                    wall.transform.position = sm.position + sm.right * (side * hw) + Vector3.up * 3.1f;
                    wall.transform.rotation = rot;
                    wall.transform.localScale = new Vector3(0.75f, 6.4f, 10.6f);
                    wall.GetComponent<Renderer>().sharedMaterial = tunnelMat;
                }

                var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                roof.name = "TunnelRoof";
                roof.transform.SetParent(group, false);
                roof.transform.position = sm.position + Vector3.up * 6.3f;
                roof.transform.rotation = rot;
                roof.transform.localScale = new Vector3(hw * 2f + 1.4f, 0.8f, 10.6f);
                roof.GetComponent<Renderer>().sharedMaterial = tunnelMat;

                if (((int)(d / 20f)) % 2 == 0)
                {
                    var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    strip.name = "TunnelLamp";
                    strip.transform.SetParent(group, false);
                    strip.transform.position = sm.position + Vector3.up * 5.78f;
                    strip.transform.rotation = rot;
                    strip.transform.localScale = new Vector3(0.5f, 0.16f, 2.8f);
                    strip.GetComponent<Renderer>().sharedMaterial = lampMat;
                    Object.Destroy(strip.GetComponent<Collider>());

                    var lObj = new GameObject("TunnelPointLight");
                    lObj.transform.SetParent(group, false);
                    lObj.transform.position = sm.position + Vector3.up * 5.1f;
                    var pl = lObj.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = new Color(1f, 0.78f, 0.44f);
                    pl.range = 28f;
                    pl.intensity = 2.6f;
                    nightLights.Add(pl);
                }
            }

            // Striped hazard portals at entrance and exit
            foreach (float pd in new[] { startD, endD })
            {
                RouteSample sm = route.SampleAtDistance(pd);
                var header = GameObject.CreatePrimitive(PrimitiveType.Cube);
                header.name = "TunnelPortalHeader";
                header.transform.SetParent(group, false);
                header.transform.position = sm.position + Vector3.up * 7.2f;
                header.transform.rotation = Quaternion.LookRotation(sm.tangent, Vector3.up);
                header.transform.localScale = new Vector3(hw * 2f + 2.8f, 1.8f, 1.4f);
                header.GetComponent<Renderer>().sharedMaterial = hazardMat;
            }
        }

        private static void BuildPineForest(RouteSpline route, Transform parent, Material trunkMat, Material pineMat, Material snowMat)
        {
            var forest = new GameObject("HimalayanPineForest").transform;
            forest.SetParent(parent, false);
            var rng = new System.Random(105);

            for (float d = 18f; d < route.TotalLength - 18f; d += 19f)
            {
                if (route.IsInTunnel(d)) continue;
                RouteSample sm = route.SampleAtDistance(d);

                for (int c = 0; c < 3; c++)
                {
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    if (d > 85f && d < 148f && side > 0f) continue; // keep petrol pump clear
                    float distOut = RouteSpline.RoadHalfWidth + 8.5f + (float)rng.NextDouble() * 34f;
                    float cliffFactor = Mathf.Clamp01((side * sm.cliffSide + 1f) * 0.5f);
                    float estDy = Mathf.Lerp(-distOut * 0.42f, distOut * 0.56f, cliffFactor) - 1.2f;
                    float h = 8f + (float)rng.NextDouble() * 12f;

                    var tree = new GameObject("DeodarPine");
                    tree.transform.SetParent(forest, false);
                    tree.transform.position = sm.position + sm.right * (side * distOut) + Vector3.up * estDy;
                    tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

                    var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    trunk.transform.SetParent(tree.transform, false);
                    trunk.transform.localPosition = new Vector3(0f, h * 0.35f, 0f);
                    trunk.transform.localScale = new Vector3(0.55f, h * 0.35f, 0.55f);
                    trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;
                    Object.Destroy(trunk.GetComponent<Collider>());

                    // 3-tier layered foliage blocks rotated cleanly like deodar cedar boughs
                    for (int tier = 0; tier < 3; tier++)
                    {
                        float ty = h * (0.42f + tier * 0.22f);
                        float tw = (4.6f - tier * 1.15f) * (h / 13f);
                        var bough = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        bough.transform.SetParent(tree.transform, false);
                        bough.transform.localPosition = new Vector3(0f, ty, 0f);
                        bough.transform.localRotation = Quaternion.Euler(0f, tier * 35f, 0f);
                        bough.transform.localScale = new Vector3(tw, h * 0.14f, tw);
                        bough.GetComponent<Renderer>().sharedMaterial = tier == 2 ? snowMat : pineMat;
                        Object.Destroy(bough.GetComponent<Collider>());
                    }
                }
            }
        }

        private static void BuildDistantSnowPeaks(RouteSpline route, Transform parent, Material rockMat, Material snowMat)
        {
            var peaks = new GameObject("DistantHimalayas").transform;
            peaks.SetParent(parent, false);
            var rng = new System.Random(8848);
            Vector3 center = route.SampleAtT(0.5f).position;

            for (int i = 0; i < 20; i++)
            {
                float ang = (i / 20f) * Mathf.PI * 2f;
                float rad = 950f + (float)rng.NextDouble() * 480f;
                float ph = 240f + (float)rng.NextDouble() * 260f;
                float pw = 220f + (float)rng.NextDouble() * 190f;

                var peak = GameObject.CreatePrimitive(PrimitiveType.Cube);
                peak.name = "HimalayaPeak";
                peak.transform.SetParent(peaks, false);
                peak.transform.position = center + new Vector3(Mathf.Cos(ang) * rad, ph * 0.22f - 40f, Mathf.Sin(ang) * rad);
                peak.transform.localScale = new Vector3(pw, ph, pw);
                peak.transform.rotation = Quaternion.Euler(14f, ang * Mathf.Rad2Deg + 45f, 18f);
                peak.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? snowMat : rockMat;
                Object.Destroy(peak.GetComponent<Collider>());
            }
        }

        private static void BuildTownLandmarksAndLights(RouteSpline route, Transform parent, Material wallMat, Material steelMat, Material lampMat, List<Light> nightLights)
        {
            var group = new GameObject("TownsAndGantries").transform;
            group.SetParent(parent, false);
            var gantryGreen = MaterialFactory.CreateLit("NH5_GantryGreen", new Color(0.06f, 0.42f, 0.30f), 0.35f, 0.1f);
            var shopPlaster = MaterialFactory.CreateLit("ShopPlaster", new Color(0.84f, 0.78f, 0.68f), 0.18f, 0.0f);
            var roofTint = MaterialFactory.CreateLit("ShopTinRoof", new Color(0.32f, 0.38f, 0.44f), 0.45f, 0.4f);

            foreach (var tw in route.Towns)
            {
                if (tw.name == "DHALLI TUNNEL") continue;
                RouteSample sm = route.SampleAtT(tw.t);
                Quaternion rot = Quaternion.LookRotation(sm.tangent, Vector3.up);

                // Overhead highway gantry arch
                var arch = new GameObject("Gantry_" + tw.name).transform;
                arch.SetParent(group, false);
                arch.position = sm.position;
                arch.rotation = rot;

                for (int s = -1; s <= 1; s += 2)
                {
                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pole.transform.SetParent(arch, false);
                    pole.transform.localPosition = new Vector3(s * (RouteSpline.RoadHalfWidth + 0.8f), 3.6f, 0f);
                    pole.transform.localScale = new Vector3(0.32f, 3.6f, 0.32f);
                    pole.GetComponent<Renderer>().sharedMaterial = steelMat;
                }
                var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sign.transform.SetParent(arch, false);
                sign.transform.localPosition = new Vector3(0f, 6.7f, 0f);
                sign.transform.localScale = new Vector3(RouteSpline.RoadWidth + 2.4f, 1.85f, 0.25f);
                sign.GetComponent<Renderer>().sharedMaterial = gantryGreen;

                // Small roadside dhaba/bazaar shops on the valley terrace
                if (Mathf.Abs(sm.distance - 116f) > 30f)
                {
                    float valleySign = -sm.cliffSide;
                    var shop = new GameObject("Dhaba_" + tw.name).transform;
                    shop.SetParent(group, false);
                    shop.position = sm.position + sm.right * (valleySign * (RouteSpline.RoadHalfWidth + 7.2f));
                    shop.rotation = rot;

                    var fnd = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    fnd.transform.SetParent(shop, false);
                    fnd.transform.localPosition = new Vector3(0f, -6f, 0f);
                    fnd.transform.localScale = new Vector3(7.4f, 12f, 10.6f);
                    fnd.GetComponent<Renderer>().sharedMaterial = wallMat;

                    var house = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    house.transform.SetParent(shop, false);
                    house.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                    house.transform.localScale = new Vector3(6.8f, 4.4f, 9.8f);
                    house.GetComponent<Renderer>().sharedMaterial = shopPlaster;

                    var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    roof.transform.SetParent(shop, false);
                    roof.transform.localPosition = new Vector3(0f, 4.7f, 0f);
                    roof.transform.localScale = new Vector3(7.8f, 0.5f, 10.8f);
                    roof.GetComponent<Renderer>().sharedMaterial = roofTint;
                }

                // Highway street light near each town arch
                var lampPole = new GameObject("StreetLamp_" + tw.name).transform;
                lampPole.SetParent(group, false);
                lampPole.position = sm.position - sm.right * (RouteSpline.RoadHalfWidth + 1.1f) + sm.tangent * 10f;
                lampPole.rotation = rot;
                var lp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lp.transform.SetParent(lampPole, false);
                lp.transform.localPosition = new Vector3(0f, 3.2f, 0f);
                lp.transform.localScale = new Vector3(0.16f, 3.2f, 0.16f);
                lp.GetComponent<Renderer>().sharedMaterial = steelMat;
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.transform.SetParent(lampPole, false);
                bulb.transform.localPosition = new Vector3(0.8f, 6.2f, 0f);
                bulb.transform.localScale = new Vector3(0.45f, 0.25f, 0.45f);
                bulb.GetComponent<Renderer>().sharedMaterial = lampMat;
                Object.Destroy(bulb.GetComponent<Collider>());

                var pLightObj = new GameObject("StreetPointLight");
                pLightObj.transform.SetParent(lampPole, false);
                pLightObj.transform.localPosition = new Vector3(0.8f, 5.7f, 0f);
                var pl = pLightObj.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(1f, 0.80f, 0.48f);
                pl.range = 24f;
                pl.intensity = 2.2f;
                nightLights.Add(pl);
            }
        }

        private static void BuildPetrolStationAndCannonPad(RouteSpline route, Transform parent, WorldBuildResult result, Material wallMat, Material steelMat, Material lampMat)
        {
            // Place HP-style Petrol Pump + Physics Cannon range on open valley terrace at d = 116m
            RouteSample sm = route.SampleAtDistance(116f);
            float side = -sm.cliffSide;
            var pump = new GameObject("HP_PetrolStation").transform;
            pump.SetParent(parent, false);
            pump.position = sm.position + sm.right * (side * (RouteSpline.RoadHalfWidth + 10.5f));
            pump.rotation = Quaternion.LookRotation(sm.tangent, Vector3.up);

            var redMat = MaterialFactory.CreateLit("HP_Red", new Color(0.75f, 0.12f, 0.12f), 0.45f, 0.25f);
            var blueMat = MaterialFactory.CreateLit("HP_Blue", new Color(0.11f, 0.30f, 0.82f), 0.45f, 0.25f);
            var concrete = MaterialFactory.CreateLit("Pump_Concrete", new Color(0.68f, 0.70f, 0.73f), 0.16f, 0.05f);
            var whiteMat = MaterialFactory.CreateLit("Pump_White", new Color(0.94f, 0.95f, 0.96f), 0.42f, 0.12f);
            var barrelMat = MaterialFactory.CreateLit("Oil_Barrel", new Color(0.82f, 0.28f, 0.12f), 0.38f, 0.55f);
            var crateMat = MaterialFactory.CreateLit("Apple_Crate", new Color(0.62f, 0.44f, 0.24f), 0.15f, 0.0f);

            // Solid paved apron + deep stone retaining foundation
            var apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            apron.name = "ForecourtApron";
            apron.transform.SetParent(pump, false);
            apron.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            apron.transform.localScale = new Vector3(21f, 0.4f, 40f);
            apron.GetComponent<Renderer>().sharedMaterial = concrete;

            var foundation = GameObject.CreatePrimitive(PrimitiveType.Cube);
            foundation.name = "RetainingFoundation";
            foundation.transform.SetParent(pump, false);
            foundation.transform.localPosition = new Vector3(0f, -10.3f, 0f);
            foundation.transform.localScale = new Vector3(20.6f, 20f, 39.6f);
            foundation.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Canopy roof + fascia + 4 pillars
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.SetParent(pump, false);
            roof.transform.localPosition = new Vector3(-0.5f, 5.1f, -3.5f);
            roof.transform.localScale = new Vector3(11.5f, 0.55f, 16f);
            roof.GetComponent<Renderer>().sharedMaterial = redMat;

            var fascia = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fascia.transform.SetParent(pump, false);
            fascia.transform.localPosition = new Vector3(-0.5f, 5.35f, -3.5f);
            fascia.transform.localScale = new Vector3(11.9f, 0.85f, 16.4f);
            fascia.GetComponent<Renderer>().sharedMaterial = blueMat;

            foreach (var cx in new[] { -4.2f, 3.2f })
            foreach (var cz in new[] { -9.5f, 2.5f })
            {
                var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                col.transform.SetParent(pump, false);
                col.transform.localPosition = new Vector3(cx, 2.55f, cz);
                col.transform.localScale = new Vector3(0.45f, 2.55f, 0.45f);
                col.GetComponent<Renderer>().sharedMaterial = steelMat;
            }

            // Fuel dispensers + islands
            foreach (var iz in new[] { -6.5f, -0.5f })
            {
                var dispenser = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dispenser.name = "FuelDispenser";
                dispenser.transform.SetParent(pump, false);
                dispenser.transform.localPosition = new Vector3(-0.5f, 0.9f, iz);
                dispenser.transform.localScale = new Vector3(0.9f, 1.8f, 0.65f);
                dispenser.GetComponent<Renderer>().sharedMaterial = whiteMat;

                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.transform.SetParent(pump, false);
                cap.transform.localPosition = new Vector3(-0.5f, 1.92f, iz);
                cap.transform.localScale = new Vector3(0.96f, 0.25f, 0.72f);
                cap.GetComponent<Renderer>().sharedMaterial = iz < -3f ? redMat : blueMat;
            }

            // Price Totem sign
            var totem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            totem.name = "FuelPriceTotem";
            totem.transform.SetParent(pump, false);
            totem.transform.localPosition = new Vector3(-8.5f * side, 2.7f, -15f);
            totem.transform.localScale = new Vector3(0.45f, 5.4f, 1.8f);
            totem.GetComponent<Renderer>().sharedMaterial = blueMat;

            // Canopy light strip + real dusk/night PointLight
            var bayLightObj = new GameObject("PetrolCanopyLight");
            bayLightObj.transform.SetParent(pump, false);
            bayLightObj.transform.localPosition = new Vector3(-0.5f, 4.4f, -3.5f);
            var bayLight = bayLightObj.AddComponent<Light>();
            bayLight.type = LightType.Point;
            bayLight.color = new Color(1f, 0.94f, 0.80f);
            bayLight.range = 30f;
            bayLight.intensity = 3.2f;
            result.nightLights.Add(bayLight);

            // Roadside oil barrels & decorative props with physics Rigidbodies
            for (int b = 0; b < 3; b++)
            {
                var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "FuelBarrel";
                barrel.transform.SetParent(pump, false);
                barrel.transform.localPosition = new Vector3(5.8f, 0.6f, -11f + b * 1.15f);
                barrel.transform.localScale = new Vector3(0.68f, 0.6f, 0.68f);
                barrel.GetComponent<Renderer>().sharedMaterial = barrelMat;
                var rb = barrel.AddComponent<Rigidbody>();
                rb.mass = 22f;
            }

            // Stack wooden crate prop at side bay
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "ToolCrate";
            crate.transform.SetParent(pump, false);
            crate.transform.localPosition = new Vector3(6.2f, 0.5f, 5.5f);
            crate.transform.localScale = new Vector3(1.1f, 1.0f, 1.1f);
            crate.GetComponent<Renderer>().sharedMaterial = crateMat;
            crate.AddComponent<Rigidbody>().mass = 15f;

            // Physics Cannon firing origin placed neatly at the far end of the paved forecourt
            result.cannonPosition = pump.TransformPoint(new Vector3(-1.0f, 1.4f, 8.0f));
            result.cannonRotation = pump.rotation;
        }
    }
}
