using UnityEngine;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Grippy arcade hill-driving controller using Unity Rigidbody (Unity 6 linearVelocity compatible).
    /// Supports acceleration, braking, reverse, speed-sensitive steering, handbrake drift grip,
    /// suspension pitch/roll, wheel & steering-wheel rotation, hinged door, indicators, and road reset.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class ArcadeVehicleController : MonoBehaviour
    {
        [Header("Arcade Physics Tuning")]
        public float maxForwardSpeed = 30f; // ~108 km/h
        public float maxReverseSpeed = 10f;
        public float acceleration = 14f;
        public float brakeForce = 24f;
        public float steerSpeed = 68f;
        public float normalGrip = 11.5f;
        public float handbrakeGrip = 3.2f;
        public float downforce = 18f;

        public VehicleInput input;
        public VehicleVisuals visuals;
        public RouteSpline route;
        public SimpleAudioFeedback audioFeedback;
        public CameraRigController cameraRig;

        public float SpeedKmh { get; private set; }
        public float NormalizedSpeed => Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / Mathf.Max(1f, maxForwardSpeed));
        public float ForwardSpeed { get; private set; }
        public string GearLabel { get; private set; } = "N";
        public float DamagePercent { get; private set; }
        public bool DoorOpen { get; private set; }
        public int IndicatorState { get; private set; } // -1 left, 0 off, 1 right
        public float CurrentDistance { get; private set; }

        private Rigidbody _rb;
        private float _wheelSpinDeg;
        private float _steerSmooth;
        private float _doorLerp;
        private float _bodyRoll;
        private float _bodyPitch;
        private float _lastHitTime;
        private bool _isBraking;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 3800f;
#if UNITY_6000_0_OR_NEWER
            _rb.linearDamping = 0.25f;
            _rb.angularDamping = 3.5f;
#else
            _rb.drag = 0.25f;
            _rb.angularDrag = 3.5f;
#endif
            _rb.centerOfMass = new Vector3(0f, 0.55f, 0f);
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = GetComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.65f, 0f);
            col.size = new Vector3(2.45f, 2.75f, 9.1f);
        }

        public void Initialize(RouteSpline spline, VehicleInput vehInput, VehicleVisuals vehVisuals, SimpleAudioFeedback audio, CameraRigController cam)
        {
            route = spline;
            input = vehInput;
            visuals = vehVisuals;
            audioFeedback = audio;
            cameraRig = cam;

            if (input != null)
            {
                input.OnReset += ResetToRoad;
                input.OnToggleDoor += ToggleDoor;
                input.OnIndicatorLeft += () => ToggleIndicator(-1);
                input.OnIndicatorRight += () => ToggleIndicator(1);
                input.OnHorn += () => audioFeedback?.PlayHorn();
            }

            PlaceOnRoad(24f, -RouteSpline.LaneOffset);
        }

        public void PlaceOnRoad(float distance, float lateralOffset)
        {
            if (route == null) return;
            RouteSample sm = route.SampleAtDistance(distance);
            CurrentDistance = distance;
            transform.position = sm.position + sm.right * lateralOffset + Vector3.up * 0.25f;
            transform.rotation = Quaternion.LookRotation(sm.tangent, Vector3.up);
            SetVelocity(Vector3.zero);
            _rb.angularVelocity = Vector3.zero;
        }

        public void ResetToRoad()
        {
            PlaceOnRoad(Mathf.Max(20f, CurrentDistance), -RouteSpline.LaneOffset);
            DamagePercent = Mathf.Max(0f, DamagePercent - 5f);
        }

        public void ToggleDoor()
        {
            if (Mathf.Abs(ForwardSpeed) < 3.5f)
                DoorOpen = !DoorOpen;
        }

        public void ToggleIndicator(int dir)
        {
            IndicatorState = IndicatorState == dir ? 0 : dir;
        }

        private Vector3 GetVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return _rb.linearVelocity;
#else
            return _rb.velocity;
#endif
        }

        private void SetVelocity(Vector3 vel)
        {
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = vel;
#else
            _rb.velocity = vel;
#endif
        }

        private void FixedUpdate()
        {
            if (input == null) return;

            bool grounded = Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.down, 2.2f);
            Vector3 vel = GetVelocity();
            ForwardSpeed = Vector3.Dot(vel, transform.forward);
            SpeedKmh = Mathf.Abs(ForwardSpeed) * 3.6f;

            _steerSmooth = Mathf.Lerp(_steerSmooth, input.Steer, Time.fixedDeltaTime * 9.5f);
            _isBraking = input.Brake > 0.1f;

            if (grounded)
            {
                float throttle = input.Throttle;
                float reverse = input.Reverse;
                float accel = 0f;

                if (throttle > 0.05f && reverse < 0.05f)
                {
                    accel = acceleration * throttle * (1f - 0.55f * NormalizedSpeed);
                }
                else if (reverse > 0.05f)
                {
                    if (ForwardSpeed > 0.8f) { accel = -brakeForce * 0.9f; _isBraking = true; }
                    else accel = -acceleration * 0.58f * reverse;
                }
                else if (input.Brake > 0.05f)
                {
                    if (Mathf.Abs(ForwardSpeed) > 0.3f) accel = -Mathf.Sign(ForwardSpeed) * brakeForce;
                    else accel = 0f;
                }
                else
                {
                    accel = -ForwardSpeed * 0.95f;
                }

                // Apply drive force along forward axis
                _rb.AddForce(transform.forward * accel * _rb.mass, ForceMode.Force);
                _rb.AddForce(Vector3.down * downforce * _rb.mass, ForceMode.Force);

                // Lateral tire grip (tight on mountain hairpins, loose when Space handbrake is held!)
                float grip = input.Handbrake ? handbrakeGrip : normalGrip;
                Vector3 rightVel = transform.right * Vector3.Dot(vel, transform.right);
                _rb.AddForce(-rightVel * grip * _rb.mass, ForceMode.Force);

                // Clamp max forward / reverse speeds softly
                vel = GetVelocity();
                float fwd = Vector3.Dot(vel, transform.forward);
                if (fwd > maxForwardSpeed) SetVelocity(vel - transform.forward * (fwd - maxForwardSpeed));
                if (fwd < -maxReverseSpeed) SetVelocity(vel - transform.forward * (fwd + maxReverseSpeed));

                // Speed-sensitive arcade steering yaw
                float speedFactor = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / 4.2f);
                float dirSign = ForwardSpeed >= -0.05f ? 1f : -1f;
                float yawDelta = _steerSmooth * steerSpeed * speedFactor * dirSign * Time.fixedDeltaTime;
                if (input.Handbrake) yawDelta *= 1.35f;
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
            }

            if (route != null)
            {
                RouteSample closest = route.FindClosestSample(transform.position, CurrentDistance);
                CurrentDistance = closest.distance;
            }

            UpdateGearLabel();
        }

        private void Update()
        {
            UpdateVisuals();
            bool inTunnel = route != null && route.IsInTunnel(CurrentDistance);
            audioFeedback?.UpdateEngine(NormalizedSpeed, input != null ? input.Throttle : 0f, inTunnel);
        }

        private void UpdateGearLabel()
        {
            if (ForwardSpeed < -0.5f) GearLabel = "R";
            else if (Mathf.Abs(ForwardSpeed) < 0.4f) GearLabel = "N";
            else if (ForwardSpeed < 6f) GearLabel = "1";
            else if (ForwardSpeed < 12f) GearLabel = "2";
            else if (ForwardSpeed < 18f) GearLabel = "3";
            else if (ForwardSpeed < 24f) GearLabel = "4";
            else GearLabel = "5";
        }

        private void UpdateVisuals()
        {
            if (visuals == null) return;

            _wheelSpinDeg += (ForwardSpeed / 0.54f) * Mathf.Rad2Deg * Time.deltaTime;
            for (int i = 0; i < visuals.wheelSpinTransforms.Count; i++)
                visuals.wheelSpinTransforms[i].localRotation = Quaternion.Euler(_wheelSpinDeg, 0f, 0f);

            for (int i = 0; i < visuals.frontSteerPivots.Count; i++)
                visuals.frontSteerPivots[i].localRotation = Quaternion.Euler(0f, _steerSmooth * 28f, 0f);

            if (visuals.steeringWheel != null)
                visuals.steeringWheel.localRotation = Quaternion.Euler(35f, 0f, -_steerSmooth * 95f);

            _doorLerp = Mathf.Lerp(_doorLerp, DoorOpen ? 1f : 0f, Time.deltaTime * 6f);
            if (visuals.doorPivot != null)
                visuals.doorPivot.localRotation = Quaternion.Euler(0f, _doorLerp * 72f, 0f);

            if (visuals.bodyTiltRoot != null)
            {
                float targetRoll = -_steerSmooth * NormalizedSpeed * 4.5f;
                float gas = input != null ? input.Throttle : 0f;
                float targetPitch = _isBraking ? 2.2f : (gas > 0.1f ? -1.4f : 0f);
                _bodyRoll = Mathf.Lerp(_bodyRoll, targetRoll, Time.deltaTime * 6f);
                _bodyPitch = Mathf.Lerp(_bodyPitch, targetPitch, Time.deltaTime * 6f);
                visuals.bodyTiltRoot.localRotation = Quaternion.Euler(_bodyPitch, 0f, _bodyRoll);
            }

            foreach (var m in visuals.brakeLightMaterials)
                MaterialFactory.SetEmission(m, Color.red, _isBraking ? 3.2f : 0.45f);

            bool blink = Mathf.FloorToInt(Time.time * 3.2f) % 2 == 0;
            float lInt = (IndicatorState == -1 && blink) ? 3.2f : 0f;
            float rInt = (IndicatorState == 1 && blink) ? 3.2f : 0f;
            foreach (var m in visuals.indicatorLeftMaterials)
                MaterialFactory.SetEmission(m, new Color(1f, 0.62f, 0f), lInt);
            foreach (var m in visuals.indicatorRightMaterials)
                MaterialFactory.SetEmission(m, new Color(1f, 0.62f, 0f), rInt);
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact < 3.2f || Time.time - _lastHitTime < 0.65f) return;
            _lastHitTime = Time.time;

            DamagePercent = Mathf.Clamp(DamagePercent + Mathf.Min(15f, impact * 0.9f), 0f, 100f);
            cameraRig?.AddShake(Mathf.Clamp01(impact * 0.06f));
            audioFeedback?.PlayCrashBonk();
        }
    }
}
