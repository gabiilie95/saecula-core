using UnityEngine;

namespace Ancient.Core
{
    // Screen shake, the trauma way: events add trauma (0 to 1) and the shake is its square, so small knocks hardly move the picture, big ones shake it hard,
    // and it dies away within a second. Both cameras call Apply at the end of their LateUpdate. F7 turns it off (for anyone it makes ill).
    public static class CameraShake
    {
        // Shake, flashes and hit-stop are the 'Impact effects' setting (Combat/ImpactSetting.cs: full, reduced or off, F7); off in automated runs (the camera stays still for the tests).
        public static bool Enabled
        {
            get { return Ancient.Combat.ImpactSetting.Any; }
            set { Ancient.Combat.ImpactSetting.Level = value ? (Ancient.Combat.ImpactSetting.Any ? Ancient.Combat.ImpactSetting.Level : Ancient.Combat.ImpactLevel.Full) : Ancient.Combat.ImpactLevel.Off; }
        }
        static float trauma;

        public static float Trauma => trauma;
        public static void Clear() { trauma = 0f; }

        // F7 steps full, reduced and off (Combat/ImpactSetting.cs); true while any of it is on.
        public static bool Toggle()
        {
            Ancient.Combat.ImpactSetting.Cycle();
            if (!Enabled) trauma = 0f;
            return Enabled;
        }

        public static void Add(float amount)
        {
            if (Enabled) trauma = Mathf.Clamp01(trauma + amount * Ancient.Combat.ImpactSetting.ShakeScale);
        }

        // A knock somewhere in the world: felt when it is on the screen, and more the nearer the camera is (not at all beyond `range` metres past the first twelve).
        public static void AddAt(Vector3 at, float amount, float range = 100f)
        {
            if (!Enabled) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(at);                              // not felt if it happens off the screen
            if (v.z <= 0f || v.x < -0.05f || v.x > 1.05f || v.y < -0.05f || v.y > 1.05f) return;
            float near = 1f - Mathf.Clamp01(Mathf.Max(0f, Vector3.Distance(cam.transform.position, at) - 12f) / range);
            Add(amount * near);
        }

        // How strong the shake is this instant (0 to 1).
        public static float Strength => trauma * trauma;

        // Moves and tilts the camera by this frame's shake. `metres` is how far the biggest shake moves it (a camera far above the ground needs more).
        public static void Apply(Transform cam, float metres = 0.3f, float degrees = 1.6f)
        {
            if (trauma <= 0f) return;
            trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.5f);
            if (!Enabled) { trauma = 0f; return; }
            float s = trauma * trauma, t = Time.unscaledTime * 26f;
            float N(float seed) => Mathf.PerlinNoise(t, seed * 17.3f) * 2f - 1f;
            cam.position += (cam.right * N(1f) + cam.up * N(2f)) * metres * s;
            cam.rotation *= Quaternion.Euler(N(3f) * degrees * s, N(4f) * degrees * s, N(5f) * degrees * 0.5f * s);
        }
    }
}
