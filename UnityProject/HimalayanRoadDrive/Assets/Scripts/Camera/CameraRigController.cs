using UnityEngine;

namespace HimalayanRoadDrive
{
    public enum DriveCameraMode
    {
        Chase = 0,
        Driver = 1,
        Top = 2
    }

    /// <summary>
    /// Smooth camera rig switching between Chase, First-Person Driver POV, and Top-Down view,
    /// with subtle collision shake.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        public Transform target;
        public Transform driverEyeAnchor;
        public DriveCameraMode Mode { get; private set; } = DriveCameraMode.Chase;

        public float chaseDistance = 13.5f;
        public float chaseHeight = 5.0f;
        public float topHeight = 42.0f;

        private float _shake;
        private Camera _cam;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        public void Initialize(Transform vehicleRoot, Transform driverEye, VehicleInput input)
        {
            target = vehicleRoot;
            driverEyeAnchor = driverEye;
            if (input != null) input.OnCameraCycle += CycleMode;
        }

        public void CycleMode()
        {
            Mode = (DriveCameraMode)(((int)Mode + 1) % 3);
        }

        public string GetModeLabel()
        {
            return Mode switch
            {
                DriveCameraMode.Driver => "DRIVER",
                DriveCameraMode.Top => "TOP",
                _ => "CHASE"
            };
        }

        public void AddShake(float amount)
        {
            _shake = Mathf.Clamp01(Mathf.Max(_shake, amount));
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desiredPos;
            Quaternion desiredRot;
            float targetFov = 60f;

            if (Mode == DriveCameraMode.Driver && driverEyeAnchor != null)
            {
                desiredPos = driverEyeAnchor.position;
                desiredRot = Quaternion.LookRotation(target.forward + Vector3.down * 0.05f, Vector3.up);
                targetFov = 74f;
                transform.position = desiredPos;
                transform.rotation = desiredRot;
            }
            else if (Mode == DriveCameraMode.Top)
            {
                desiredPos = target.position + Vector3.up * topHeight - target.forward * 10f;
                desiredRot = Quaternion.LookRotation((target.position + target.forward * 8f) - desiredPos, Vector3.up);
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 6f);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 8f);
                targetFov = 58f;
            }
            else
            {
                desiredPos = target.position - target.forward * chaseDistance + Vector3.up * chaseHeight;
                desiredRot = Quaternion.LookRotation((target.position + target.forward * 10f + Vector3.up * 1.6f) - desiredPos, Vector3.up);
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 8f);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 10f);
                targetFov = 62f;
            }

            if (_shake > 0.01f)
            {
                transform.position += Random.insideUnitSphere * (_shake * 0.35f);
                _shake = Mathf.Max(0f, _shake - Time.deltaTime * 2.5f);
            }

            if (_cam != null)
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 6f);
        }
    }
}
