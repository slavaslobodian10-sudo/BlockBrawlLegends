using UnityEngine;

namespace BlockBrawl
{
    public enum CamMode { MenuOrbit, Preview, Follow }

    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        public Camera cam;
        public CamMode mode = CamMode.MenuOrbit;
        public Transform target;
        public float yaw, pitch = 18f;
        float trauma, dist;
        Vector3 focus;
        public Vector3 previewOffset = new Vector3(-1.6f, 1.55f, 0f);

        void Awake() { I = this; cam = GetComponent<Camera>(); dist = 6.5f; }

        public static void Shake(float amount)
        {
            if (I == null || !Save.D.settings.shake) return;
            I.trauma = Mathf.Min(1f, I.trauma + amount * Save.D.settings.shakeAmt);
        }

        public static void ShakeAt(Vector3 p, float amount)
        {
            if (I == null) return;
            float d = Vector3.Distance(I.transform.position, p);
            Shake(amount * Mathf.Clamp01(1.2f - d / 30f));
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            var s = Save.D.settings;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, s.fov + (mode == CamMode.Follow && Game.I.player != null && Game.I.player.Raging ? 6f : 0f), 1f - Mathf.Exp(-6f * dt));
            Vector3 pos; Quaternion rot;

            if (mode == CamMode.MenuOrbit)
            {
                yaw += dt * 6f;
                Quaternion q = Quaternion.Euler(12f, yaw, 0);
                Vector3 c = new Vector3(0, 1.6f, 0);
                pos = c - q * Vector3.forward * 9f + q * Vector3.right * -2.6f;
                rot = Quaternion.LookRotation((c + q * Vector3.right * -2.6f) - pos);
            }
            else if (mode == CamMode.Preview)
            {
                Vector3 c = (target != null ? target.position : Vector3.zero);
                pos = c + new Vector3(0, 1.9f, 5.6f);
                rot = Quaternion.LookRotation((c + new Vector3(0, 1.5f, 0) + new Vector3(previewOffset.x, 0, 0)) - pos);
                pos += rot * Vector3.right * 0f;
            }
            else
            {
                if (Game.I.state == GState.Playing)
                {
                    Vector2 look = Inp.Look() * s.sens * 2.2f;
                    yaw += look.x;
                    pitch += (s.invertY ? 1f : -1f) * look.y;
                    pitch = Mathf.Clamp(pitch, -25f, 70f);
                    s.camDistance = Mathf.Clamp(s.camDistance - Inp.Scroll() * 0.6f, 3.5f, 12f);
                }
                if (target != null) focus = Vector3.Lerp(focus, target.position + Vector3.up * 2.0f, 1f - Mathf.Exp(-14f * dt));
                rot = Quaternion.Euler(pitch, yaw, 0);
                float want = s.camDistance;
                Vector3 back = rot * Vector3.back;
                Vector3 shoulder = rot * Vector3.right * 0.6f;
                if (Physics.SphereCast(focus + shoulder * 0.5f, 0.3f, back, out RaycastHit hit, want, 1, QueryTriggerInteraction.Ignore))
                    want = Mathf.Max(1.2f, hit.distance - 0.1f);
                dist = Mathf.Lerp(dist, want, 1f - Mathf.Exp(-(want < dist ? 25f : 5f) * dt));
                pos = focus + shoulder + back * dist;
            }

            if (trauma > 0)
            {
                float sh = trauma * trauma;
                float t = Time.unscaledTime * 30f;
                rot *= Quaternion.Euler((Mathf.PerlinNoise(t, 0) - 0.5f) * 6f * sh, (Mathf.PerlinNoise(0, t) - 0.5f) * 6f * sh, (Mathf.PerlinNoise(t, t) - 0.5f) * 8f * sh);
                pos += new Vector3(Mathf.PerlinNoise(t, 3) - 0.5f, Mathf.PerlinNoise(5, t) - 0.5f, 0) * 0.5f * sh;
                trauma = Mathf.Max(0, trauma - dt * 1.6f);
            }

            if (mode == CamMode.Follow) { transform.position = pos; transform.rotation = rot; }
            else
            {
                float k = 1f - Mathf.Exp(-5f * dt);
                transform.position = Vector3.Lerp(transform.position, pos, k);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
            }
        }

        public void SnapFollow(Transform t)
        {
            target = t; mode = CamMode.Follow;
            yaw = t.eulerAngles.y; pitch = 18f;
            focus = t.position + Vector3.up * 2f;
            dist = Save.D.settings.camDistance;
        }
    }
}
