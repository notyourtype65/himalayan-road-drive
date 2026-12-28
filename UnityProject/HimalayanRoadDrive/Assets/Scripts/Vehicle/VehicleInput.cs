using UnityEngine;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Shared input container combining keyboard (WASD/Arrows) and mobile on-screen touch controls.
    /// </summary>
    public class VehicleInput : MonoBehaviour
    {
        public float touchSteer;
        public float touchThrottle;
        public float touchBrake;
        public float touchReverse;
        public bool touchHandbrake;

        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Reverse { get; private set; }
        public bool Handbrake { get; private set; }

        public System.Action OnHorn;
        public System.Action OnCameraCycle;
        public System.Action OnReset;
        public System.Action OnToggleDoor;
        public System.Action OnIndicatorLeft;
        public System.Action OnIndicatorRight;
        public System.Action OnCycleTimeOfDay;
        public System.Action OnCycleWeather;
        public System.Action OnFireCannon;

        private void Update()
        {
            float keySteer = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keySteer -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keySteer += 1f;

            float keyGas = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ? 1f : 0f;
            float keyRev = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) ? 1f : 0f;
            bool keyHandbrake = Input.GetKey(KeyCode.Space);

            Steer = Mathf.Abs(touchSteer) > 0.04f ? touchSteer : keySteer;
            Throttle = Mathf.Max(touchThrottle, keyGas);
            Reverse = Mathf.Max(touchReverse, keyRev);
            Brake = Mathf.Max(touchBrake, keyHandbrake ? 1f : 0f);
            Handbrake = touchHandbrake || keyHandbrake;

            if (Input.GetKeyDown(KeyCode.H)) OnHorn?.Invoke();
            if (Input.GetKeyDown(KeyCode.C)) OnCameraCycle?.Invoke();
            if (Input.GetKeyDown(KeyCode.R)) OnReset?.Invoke();
            if (Input.GetKeyDown(KeyCode.E)) OnToggleDoor?.Invoke();
            if (Input.GetKeyDown(KeyCode.Z)) OnIndicatorLeft?.Invoke();
            if (Input.GetKeyDown(KeyCode.X)) OnIndicatorRight?.Invoke();
            if (Input.GetKeyDown(KeyCode.T)) OnCycleTimeOfDay?.Invoke();
            if (Input.GetKeyDown(KeyCode.Y)) OnCycleWeather?.Invoke();
            if (Input.GetKeyDown(KeyCode.F)) OnFireCannon?.Invoke();
        }
    }
}
