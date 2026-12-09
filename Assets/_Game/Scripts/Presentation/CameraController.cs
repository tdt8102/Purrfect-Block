using UnityEngine;

namespace PB.Presentation
{
    /// <summary>
    /// Fixed orthographic camera, tilted PitchDegrees above the board plane (90 = straight down). Fits the board
    /// width to the screen for any aspect ratio and maps screen points to the board plane (ray/plane, so tilt never
    /// distorts drag and drop).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraController : MonoBehaviour
    {
        public float PitchDegrees = 65f;
        public float BoardWorldWidth = 8.8f;       // frame included
        public float BoardWidthFraction = 0.89f;   // of the screen width
        public float BoardCenterScreenY = 0.458f;  // from the top, 0..1
        public float Distance = 11f;   // ortho: distance never changes the projection, but URP measures shadow distance along view depth from the camera

        /// <summary>Raised after the camera was re-fitted (screen size or pitch changed). Anything laid out from camera projections must re-layout.</summary>
        public event System.Action Applied;

        Camera cam;
        int lastW, lastH; float lastPitch = -1f;
        Vector3 groundCentre;   // ground point under the screen centre
        float orthoSize;

        public Camera Cam { get { if (cam == null) cam = GetComponent<Camera>(); return cam; } }

        void OnEnable() { Apply(); }
        void LateUpdate()
        {
            if (Screen.width != lastW || Screen.height != lastH || !Mathf.Approximately(PitchDegrees, lastPitch)) Apply();
        }

        public void SetPitch(float degrees) { PitchDegrees = degrees; Apply(); }

        public void Apply()
        {
            var c = Cam;
            lastW = Screen.width; lastH = Screen.height; lastPitch = PitchDegrees;
            float aspect = Mathf.Max(0.2f, c.aspect);
            orthoSize = BoardWorldWidth / BoardWidthFraction / aspect * 0.5f;
            c.orthographic = true; c.orthographicSize = orthoSize; c.nearClipPlane = 0.1f; c.farClipPlane = Distance * 3f;
            Quaternion rot = Quaternion.Euler(PitchDegrees, 0f, 0f);
            Vector3 fwd = rot * Vector3.forward;
            float sinP = Mathf.Sin(PitchDegrees * Mathf.Deg2Rad);
            // Board centre appears h camera-up units above the screen centre; move the look-at point down the ground to compensate.
            float h = (0.5f - BoardCenterScreenY) * 2f * orthoSize;
            groundCentre = new Vector3(0f, 0f, -h / sinP);
            transform.SetPositionAndRotation(groundCentre - fwd * Distance, rot);
            Applied?.Invoke();
        }

        /// <summary>Ground (y = 0) point under a viewport coordinate (0..1, origin bottom-left).</summary>
        public Vector3 GroundAtViewport(Vector2 vp)
        {
            Ray ray = Cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
            return RayToGround(ray);
        }

        public Vector3 GroundAtScreen(Vector2 screen)
        {
            Ray ray = Cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            return RayToGround(ray);
        }

        static Vector3 RayToGround(Ray ray)
        {
            if (Mathf.Abs(ray.direction.y) < 1e-5f) return ray.origin;
            float t = -ray.origin.y / ray.direction.y;
            return ray.origin + ray.direction * t;
        }
    }
}
