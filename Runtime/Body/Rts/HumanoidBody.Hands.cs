using System;
using UnityEngine;

namespace Ancient.Rts
{
    // Hands that close round what they hold. The animations leave the hands loose and open; once the animator has run, the fingers of a
    // hand that holds something are curled round it. Every finger bone bends toward the palm by turning about its own x axis (this rig's
    // finger bones are oriented so that is true of the left hand and the right alike); the thumb is brought across separately.
    public partial class HumanoidBody
    {
        public enum Hand { Right = 0, Left = 1 }

        // How far each joint of a finger closes in a full fist, in degrees: knuckle, middle joint, tip.
        public static Vector3 FistCurl = new Vector3(55f, 80f, 45f);
        // The thumb: how its root turns across the palm (euler angles about its own axes) and how its two joints close.
        public static Vector3 ThumbRoot = new Vector3(0f, 0f, 0f);
        public static Vector3 ThumbCurl = new Vector3(0f, 25f, 20f);
        public Vector3 thumbRoot = new Vector3(float.NaN, 0f, 0f);       // per body (the gallery tries several); NaN = use the static one

        static readonly string[] Fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
        static readonly string[] Joints = { "Proximal", "Intermediate", "Distal" };

        readonly Transform[][] digits = new Transform[2][];
        readonly Quaternion[][] basis = new Quaternion[2][];             // the bone's rotation before the grip was put on it
        readonly Quaternion[][] applied = new Quaternion[2][];           // what the grip set it to (to tell whether the animator has rewritten it)
        readonly bool[][] gripping = new bool[2][];
        readonly float[] grip = new float[2], gripTarget = new float[2];

        // How tightly a hand holds: 0 leaves the animation's own hand, 1 is a fist.
        public void SetGrip(Hand hand, float amount) { gripTarget[(int)hand] = Mathf.Clamp01(amount); }
        public float Grip(Hand hand) => grip[(int)hand];

        Transform[] DigitsOf(Hand hand)
        {
            int h = (int)hand;
            if (digits[h] != null) return digits[h];
            var list = new Transform[15];
            string side = hand == Hand.Right ? "Right" : "Left";
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                    list[f * 3 + j] = Bone((HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), side + Fingers[f] + Joints[j]));
            digits[h] = list;
            basis[h] = new Quaternion[15]; applied[h] = new Quaternion[15]; gripping[h] = new bool[15];
            return list;
        }

        // Called every frame after the animator: closes the fingers of each hand that holds something, and lets go cleanly.
        void ApplyHands()
        {
            for (int h = 0; h < 2; h++)
            {
                float want = h == (int)Hand.Left ? Mathf.Max(gripTarget[h], leftWorkGrip) : gripTarget[h];     // the left closes on a two-handed tool's shaft (Reach)
                if (lifeCurl[h] > want) want = lifeCurl[h];                          // an empty hand hangs loose, not flat (HumanoidBody.IdleLife)
                grip[h] = Mathf.MoveTowards(grip[h], want, Time.deltaTime * 9f);
                if (grip[h] <= 0f && digits[h] == null) continue;                  // never gripped: nothing to do
                var list = DigitsOf((Hand)h);
                float g = grip[h];
                for (int i = 0; i < 15; i++)
                {
                    var b = list[i];
                    if (b == null) continue;
                    Quaternion cur = b.localRotation;
                    // If the bone still holds what the grip set last frame the animator did not touch it: start again from what it was
                    // before the grip. Otherwise the animator has written a fresh pose, and that is where to start.
                    Quaternion start = gripping[h][i] && cur == applied[h][i] ? basis[h][i] : cur;
                    if (g <= 0.001f)
                    {
                        if (gripping[h][i]) { b.localRotation = start; gripping[h][i] = false; }
                        continue;
                    }
                    basis[h][i] = start;
                    Quaternion q = start * Curl(i, g);
                    b.localRotation = q;
                    applied[h][i] = q;
                    gripping[h][i] = true;
                }
            }
        }

        Quaternion Curl(int i, float g)
        {
            int finger = i / 3, joint = i % 3;
            if (finger == 0)
            {
                if (joint == 0) { var root = float.IsNaN(thumbRoot.x) ? ThumbRoot : thumbRoot; return Quaternion.Euler(root * g); }
                return Quaternion.AngleAxis((joint == 1 ? ThumbCurl.y : ThumbCurl.z) * g, Vector3.right);
            }
            float k = finger == 4 ? 1.1f : finger == 1 ? 0.9f : 1f;                  // the little finger closes most, the first least
            float a = joint == 0 ? FistCurl.x : joint == 1 ? FistCurl.y : FistCurl.z;
            return Quaternion.AngleAxis(a * k * g, Vector3.right);
        }
    }
}
