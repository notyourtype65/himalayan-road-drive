using System.Collections.Generic;
using UnityEngine;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Roadside physics cannon mini-game mounted at the HP Petrol Station forecourt.
    /// Spawns a primitive cannon + stacked crate/barrel pyramid tagged CannonTarget.
    /// Press F (or tap FIRE) to launch heavy steel cannonballs and knock down targets.
    /// </summary>
    public class PhysicsCannonMiniGame : MonoBehaviour
    {
        public float launchSpeed = 28f;
        public float upwardLift = 2.8f;
        public float projectileLifetime = 8f;
        public float projectileMass = 45f;

        public SimpleAudioFeedback audioFeedback;
        public CameraRigController cameraRig;

        public int KnockedDownCount { get; private set; }
        public int TotalTargets => _targets.Count;

        private Transform _cannonRoot;
        private Transform _muzzlePoint;
        private Vector3 _originPos;
        private Quaternion _originRot = Quaternion.identity;
        private Material _ironMat;
        private Material _brassMat;
        private Material _woodMat;
        private Material _crateMat;
        private Material _barrelMat;
        private Material _ballMat;

        private readonly List<TargetEntry> _targets = new List<TargetEntry>();
        private float _lastFireTime = -10f;

        private struct TargetEntry
        {
            public Transform transform;
            public Vector3 startPos;
            public bool knocked;
        }

        public void Initialize(
            WorldBuildResult world,
            VehicleInput input,
            SimpleAudioFeedback audio,
            CameraRigController cam)
        {
            audioFeedback = audio;
            cameraRig = cam;

            if (world != null)
            {
                _originPos = world.cannonPosition;
                _originRot = world.cannonRotation;
            }
            else
            {
                _originPos = new Vector3(0f, 1.4f, 40f);
                _originRot = Quaternion.identity;
            }

            _ironMat = MaterialFactory.CreateLit("Cannon_Iron", new Color(0.16f, 0.17f, 0.20f), 0.55f, 0.85f);
            _brassMat = MaterialFactory.CreateLit("Cannon_Brass", new Color(0.78f, 0.58f, 0.22f), 0.72f, 0.88f);
            _woodMat = MaterialFactory.CreateLit("Cannon_CarriageWood", new Color(0.42f, 0.27f, 0.14f), 0.20f, 0.0f);
            _crateMat = MaterialFactory.CreateLit("Target_Crate", new Color(0.66f, 0.46f, 0.24f), 0.18f, 0.0f);
            _barrelMat = MaterialFactory.CreateLit("Target_Barrel", new Color(0.84f, 0.24f, 0.16f), 0.36f, 0.45f);
            _ballMat = MaterialFactory.CreateLit("Cannonball_Steel", new Color(0.12f, 0.13f, 0.15f), 0.65f, 0.92f);

            BuildCannonProp();
            BuildTargetPyramid();

            if (input != null)
                input.OnFireCannon += FireCannon;
        }

        private float GetGroundY(Vector3 worldPos, float fallbackY)
        {
            Vector3 start = worldPos + Vector3.up * 3f;
            if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, 10f))
                return hit.point.y;
            return fallbackY;
        }

        private void BuildCannonProp()
        {
            if (_cannonRoot != null) Destroy(_cannonRoot.gameObject);

            var root = new GameObject("PhysicsCannon");
            root.transform.SetParent(transform, false);
            float groundY = GetGroundY(_originPos, _originPos.y - 1.38f);
            root.transform.position = new Vector3(_originPos.x, groundY, _originPos.z);
            root.transform.rotation = _originRot;
            _cannonRoot = root.transform;

            // Wooden carriage base + side cheeks
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "CarriageBase";
            basePlate.transform.SetParent(root.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            basePlate.transform.localScale = new Vector3(1.1f, 0.24f, 1.55f);
            basePlate.GetComponent<Renderer>().sharedMaterial = _woodMat;

            foreach (float side in new[] { -0.45f, 0.45f })
            {
                var cheek = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cheek.transform.SetParent(root.transform, false);
                cheek.transform.localPosition = new Vector3(side, 0.62f, -0.05f);
                cheek.transform.localScale = new Vector3(0.18f, 0.52f, 1.2f);
                cheek.GetComponent<Renderer>().sharedMaterial = _woodMat;

                // Carriage wheels
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.transform.SetParent(root.transform, false);
                wheel.transform.localPosition = new Vector3(side * 1.3f, 0.32f, 0.22f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.62f, 0.09f, 0.62f);
                wheel.GetComponent<Renderer>().sharedMaterial = _ironMat;
                Destroy(wheel.GetComponent<Collider>());
            }

            // Elevated iron barrel with brass muzzle ring
            var barrelPivot = new GameObject("BarrelPivot").transform;
            barrelPivot.SetParent(root.transform, false);
            barrelPivot.localPosition = new Vector3(0f, 0.85f, -0.1f);
            barrelPivot.localRotation = Quaternion.Euler(-8f, 0f, 0f);

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "CannonBarrel";
            barrel.transform.SetParent(barrelPivot, false);
            barrel.transform.localPosition = new Vector3(0f, 0f, 0.65f);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel.transform.localScale = new Vector3(0.46f, 0.95f, 0.46f);
            barrel.GetComponent<Renderer>().sharedMaterial = _ironMat;
            Destroy(barrel.GetComponent<Collider>());

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.transform.SetParent(barrelPivot, false);
            ring.transform.localPosition = new Vector3(0f, 0f, 1.52f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(0.54f, 0.08f, 0.54f);
            ring.GetComponent<Renderer>().sharedMaterial = _brassMat;
            Destroy(ring.GetComponent<Collider>());

            _muzzlePoint = new GameObject("MuzzlePoint").transform;
            _muzzlePoint.SetParent(barrelPivot, false);
            _muzzlePoint.localPosition = new Vector3(0f, 0f, 1.82f);
        }

        private void BuildTargetPyramid()
        {
            for (int i = 0; i < _targets.Count; i++)
            {
                if (_targets[i].transform != null)
                    Destroy(_targets[i].transform.gameObject);
            }
            _targets.Clear();
            KnockedDownCount = 0;

            if (_cannonRoot == null) return;

            var pyramidRoot = new GameObject("CannonTargets");
            pyramidRoot.transform.SetParent(transform, false);
            Vector3 forward = _cannonRoot.forward;
            Vector3 right = _cannonRoot.right;
            Vector3 center = _cannonRoot.position + forward * 8.0f;
            float baseGroundY = GetGroundY(center, _cannonRoot.position.y);

            // 3-tier pyramid of crates (bottom 3, middle 2) topped with a red fuel barrel
            float crateSize = 0.92f;
            float spacing = 1.02f;
            int[] rows = { 3, 2, 1 };

            for (int row = 0; row < rows.Length; row++)
            {
                int count = rows[row];
                bool isTopBarrel = (row == rows.Length - 1);
                float halfSpan = (count - 1) * spacing * 0.5f;
                float yCenter = baseGroundY + row * (crateSize + 0.02f) + (isTopBarrel ? 0.52f : crateSize * 0.5f);

                for (int col = 0; col < count; col++)
                {
                    Vector3 pos = center + right * (col * spacing - halfSpan);
                    pos.y = yCenter;

                    var go = GameObject.CreatePrimitive(isTopBarrel ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                    go.name = isTopBarrel ? "TargetBarrel" : $"TargetCrate_R{row}_C{col}";
                    go.transform.SetParent(pyramidRoot.transform, false);
                    go.transform.position = pos;
                    go.transform.rotation = _cannonRoot.rotation;
                    go.transform.localScale = isTopBarrel
                        ? new Vector3(0.68f, 0.52f, 0.68f)
                        : new Vector3(crateSize, crateSize, crateSize);
                    go.GetComponent<Renderer>().sharedMaterial = isTopBarrel ? _barrelMat : _crateMat;
                    TryAssignTag(go, "CannonTarget");

                    var rb = go.AddComponent<Rigidbody>();
                    rb.mass = isTopBarrel ? 10f : 7f;
                    rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                    _targets.Add(new TargetEntry
                    {
                        transform = go.transform,
                        startPos = pos,
                        knocked = false
                    });
                }
            }
        }

        private static void TryAssignTag(GameObject go, string tagName)
        {
            // Safe tag helper in case TagManager hasn't registered custom tags yet.
            try { go.tag = tagName; }
            catch { /* Ignore if tag missing in ProjectSettings */ }
        }

        public void FireCannon()
        {
            if (_muzzlePoint == null || Time.time - _lastFireTime < 0.28f) return;
            _lastFireTime = Time.time;

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Cannonball";
            ball.transform.position = _muzzlePoint.position;
            ball.transform.localScale = Vector3.one * 0.42f;
            ball.GetComponent<Renderer>().sharedMaterial = _ballMat;

            var rb = ball.AddComponent<Rigidbody>();
            rb.mass = projectileMass;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            Vector3 launchDir = (_muzzlePoint.forward * launchSpeed) + Vector3.up * upwardLift;
            rb.AddForce(launchDir * projectileMass, ForceMode.Impulse);

            audioFeedback?.PlayCannonBoom();
            if (cameraRig != null && cameraRig.target != null)
            {
                float dist = Vector3.Distance(cameraRig.target.position, _muzzlePoint.position);
                if (dist < 45f)
                    cameraRig.AddShake(Mathf.Lerp(0.42f, 0.08f, dist / 45f));
            }

            Destroy(ball, projectileLifetime);
        }

        public void ResetTargets()
        {
            BuildTargetPyramid();
        }

        private void Update()
        {
            int count = 0;
            for (int i = 0; i < _targets.Count; i++)
            {
                var entry = _targets[i];
                if (entry.transform == null) continue;
                if (!entry.knocked && Vector3.Distance(entry.transform.position, entry.startPos) > 0.75f)
                {
                    entry.knocked = true;
                    _targets[i] = entry;
                }
                if (entry.knocked) count++;
            }
            KnockedDownCount = count;
        }
    }
}
