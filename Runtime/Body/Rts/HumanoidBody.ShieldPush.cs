using UnityEngine;

namespace Ancient.Rts
{
    // The board driven forward for a shield bash (Rts/CombatExtras.cs). The guard holds the shield arm on the board (HumanoidBody.Guard), so a clip cannot drive that arm: the board itself goes out and the arm follows it.
    // Out over `rise` seconds, back over `fall`; one comparison a frame while no bash is on.
    public partial class HumanoidBody
    {
        float pushAt = -1f, pushRise, pushFall, pushMetres;

        public void ShieldPush(float rise, float fall, float metres) { pushAt = Time.time; pushRise = Mathf.Max(0.05f, rise); pushFall = Mathf.Max(0.05f, fall); pushMetres = metres; }

        Vector3 ShieldPushOffset()
        {
            if (pushAt < 0f) return Vector3.zero;
            float t = Time.time - pushAt;
            if (t >= pushRise + pushFall) { pushAt = -1f; return Vector3.zero; }
            float k = t < pushRise ? t / pushRise : 1f - (t - pushRise) / pushFall;
            return transform.forward * (pushMetres * Mathf.SmoothStep(0f, 1f, k));
        }
    }
}
