using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Rts
{
    // The engine-free rules of the humanoid import step (Editor/MeshyHumanoidImport.cs, docs/plans/meshy-humanoid.md): which bone of a foreign rig is which Humanoid bone, the frame the figure stands in, how far a bone that is off the
    // T-pose is turned back, and which way a foot's sole really points. Any rigged biped goes through the same rules (Meshy's `meshyrig`, Meshy's `unity_humanoid` template, Mixamo, our own bodies), so no character needs work of its own.
    // Checked with no engine in tools/purelogic (area `humanoidrig`, Dev/HumanoidRigPureChecks.cs).
    public static class HumanoidRigRules
    {
        // A bone's name without its namespace (`mixamorig:LeftHand`, `Armature|Hips`), lower case, with `_ . -` and spaces dropped: the key the alias table is written in.
        public static string Key(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int i = Mathf.Max(name.LastIndexOf(':'), name.LastIndexOf('|')); if (i >= 0) name = name.Substring(i + 1);
            var sb = new System.Text.StringBuilder(name.Length);
            foreach (char c in name) if (c != '_' && c != '.' && c != '-' && c != ' ') sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        // Humanoid bone -> the names a rig may give it (keys, see Key). The spine is NOT here: it is read from the hierarchy (Map), because rigs number it both ways (Meshy's meshyrig is Hips > Spine02 > Spine01 > Spine > neck,
        // Mixamo is Hips > Spine > Spine1 > Spine2 > Neck) and a map by name hunches one of them.
        static readonly (string human, string[] keys)[] Aliases =
        {
            ("Hips", new[] { "hips", "pelvis", "hip", "root_hips" }),
            ("Neck", new[] { "neck", "neck01", "neck1" }),
            ("Head", new[] { "head" }),
            ("LeftShoulder", new[] { "leftshoulder", "claviclel", "lshoulder", "shoulderl", "leftclavicle" }), ("RightShoulder", new[] { "rightshoulder", "clavicler", "rshoulder", "shoulderr", "rightclavicle" }),
            ("LeftUpperArm", new[] { "leftarm", "leftupperarm", "upperarml", "lupperarm" }), ("RightUpperArm", new[] { "rightarm", "rightupperarm", "upperarmr", "rupperarm" }),
            ("LeftLowerArm", new[] { "leftforearm", "leftlowerarm", "lowerarml", "forearml", "lforearm" }), ("RightLowerArm", new[] { "rightforearm", "rightlowerarm", "lowerarmr", "forearmr", "rforearm" }),
            ("LeftHand", new[] { "lefthand", "handl", "lhand" }), ("RightHand", new[] { "righthand", "handr", "rhand" }),
            ("LeftUpperLeg", new[] { "leftupleg", "leftupperleg", "thighl", "upperlegl", "lthigh", "leftthigh" }), ("RightUpperLeg", new[] { "rightupleg", "rightupperleg", "thighr", "upperlegr", "rthigh", "rightthigh" }),
            ("LeftLowerLeg", new[] { "leftleg", "leftlowerleg", "calfl", "lowerlegl", "lcalf", "leftshin", "leftcalf" }), ("RightLowerLeg", new[] { "rightleg", "rightlowerleg", "calfr", "lowerlegr", "rcalf", "rightshin", "rightcalf" }),
            ("LeftFoot", new[] { "leftfoot", "footl", "lfoot" }), ("RightFoot", new[] { "rightfoot", "footr", "rfoot" }),
            ("LeftToes", new[] { "lefttoebase", "lefttoes", "lefttoe", "balll", "toesl", "ltoe" }), ("RightToes", new[] { "righttoebase", "righttoes", "righttoe", "ballr", "toesr", "rtoe" }),
        };

        // Fingers: Unity's finger, then the names a rig uses for it (after `Left`/`Right` + `Hand`), then the three joints. Meshy's meshyrig has thumb, middle and pinky only; a finger that is not there is simply not mapped.
        static readonly (string unity, string[] rig)[] Fingers = { ("Thumb", new[] { "thumb" }), ("Index", new[] { "index" }), ("Middle", new[] { "middle" }), ("Ring", new[] { "ring" }), ("Little", new[] { "pinky", "little" }) };
        static readonly string[] Joints = { "Proximal", "Intermediate", "Distal" };

        public static readonly string[] Required =
        {
            "Hips", "Spine", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand",
            "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "RightUpperLeg", "RightLowerLeg", "RightFoot",
        };

        // The Humanoid map of a rig: Humanoid bone name (Unity's own spelling, `LeftUpperArm`, `Left Thumb Proximal`) -> index into `names`. `parents[i]` is the index of bone i's parent (-1 for a root).
        // `problems` gets one sentence for each thing that stops the rig from being a Humanoid (a required bone missing, a spine that does not lead from the hips to the head); empty means the map is whole.
        public static Dictionary<string, int> Map(IReadOnlyList<string> names, IReadOnlyList<int> parents, List<string> problems, bool toes = true, bool fingers = true)
        {
            var map = new Dictionary<string, int>(); var byKey = new Dictionary<string, int>();
            for (int i = 0; i < names.Count; i++) { string k = Key(names[i]); if (k.Length > 0 && !byKey.ContainsKey(k)) byKey[k] = i; }
            foreach (var (human, keys) in Aliases)
            {
                if (!toes && human.EndsWith("Toes")) continue;
                foreach (string k in keys) if (byKey.TryGetValue(k, out int i)) { map[human] = i; break; }
            }
            // The spine: every bone on the way from the neck (or the head) down to the hips, lowest first. One bone is the Spine, two are Spine and Chest, three Spine, Chest and UpperChest; of more, the lowest two and the highest.
            if (map.TryGetValue("Hips", out int hips) && (map.ContainsKey("Neck") || map.ContainsKey("Head")))
            {
                int top = map.ContainsKey("Neck") ? map["Neck"] : map["Head"];
                var chain = new List<int>(); int at = parents[top], guard = 0; bool reached = false;
                while (at >= 0 && guard++ < 64) { if (at == hips) { reached = true; break; } chain.Add(at); at = parents[at]; }
                if (!reached) problems.Add("the " + (map.ContainsKey("Neck") ? "neck" : "head") + " (" + names[top] + ") does not hang under the hips (" + names[hips] + ")");
                else
                {
                    chain.Reverse();
                    if (chain.Count >= 1) map["Spine"] = chain[0];
                    if (chain.Count >= 2) map["Chest"] = chain[1];
                    if (chain.Count >= 3) map["UpperChest"] = chain[chain.Count - 1];
                }
            }
            if (fingers)
                foreach (string side in new[] { "Left", "Right" })
                    foreach (var (unity, rig) in Fingers)
                        for (int j = 0; j < 3; j++)
                            foreach (string r in rig)
                                if (byKey.TryGetValue(side.ToLowerInvariant() + "hand" + r + (j + 1), out int i) || byKey.TryGetValue(r + "0" + (j + 1) + (side == "Left" ? "l" : "r"), out i)) { map[side + " " + unity + " " + Joints[j]] = i; break; }
            foreach (string need in Required) if (!map.ContainsKey(need)) problems.Add("no bone for " + need);
            // Unity refuses a map whose limbs do not hang in order (its "X is not an ancestor of Y"): say it here, in plain words, before Unity does.
            void Under(string child, string parent)
            {
                if (!map.TryGetValue(child, out int c) || !map.TryGetValue(parent, out int p)) return;
                int a = parents[c], g = 0; while (a >= 0 && a != p && g++ < 64) a = parents[a];
                if (a != p) problems.Add(names[c] + " (" + child + ") does not hang under " + names[p] + " (" + parent + ")");
            }
            Under("Spine", "Hips"); Under("Chest", "Spine"); Under("UpperChest", "Chest"); Under("Head", "Spine");
            foreach (string s in new[] { "Left", "Right" }) { Under(s + "LowerArm", s + "UpperArm"); Under(s + "Hand", s + "LowerArm"); Under(s + "UpperArm", "Spine"); Under(s + "LowerLeg", s + "UpperLeg"); Under(s + "Foot", s + "LowerLeg"); Under(s + "UpperLeg", "Hips"); Under(s + "Toes", s + "Foot"); }
            return map;
        }

        // The frame a figure stands in, from where its hips and shoulders are: `right` runs from its left side to its right (flat on the ground), `up` is the world's, `forward` is where it faces.
        // Unity's left-handed axes: right x up = forward. A figure made to Unity's rule gives (1,0,0), (0,1,0), (0,0,1).
        public static void Frame(Vector3 leftUpperLeg, Vector3 rightUpperLeg, Vector3 leftUpperArm, Vector3 rightUpperArm, out Vector3 right, out Vector3 up, out Vector3 forward)
        {
            up = Vector3.up;
            right = Vector3.ProjectOnPlane((rightUpperLeg - leftUpperLeg) + (rightUpperArm - leftUpperArm), up).normalized;
            if (right == Vector3.zero) right = Vector3.right;
            forward = Vector3.Cross(right, up).normalized;
        }

        // How much of the turn back to the T-pose a bone gets, Unity's own rule ("Enforce T-Pose"): nothing while it is inside its tolerance, and beyond it only enough to come back inside (never the whole way, so a figure's own build is kept).
        // `maxDeg` 0 or less asks for the whole turn (the arms: a T is a T).
        public static float AdjustFraction(float angleDeg, float maxDeg)
        {
            if (angleDeg <= 0.01f) return 0f;
            if (maxDeg <= 0f) return 1f;
            return angleDeg > maxDeg * 0.99f ? Mathf.Clamp01(1.05f - maxDeg / angleDeg) : 0f;
        }

        // Unity's T-pose tolerances, degrees (AvatarSetupTool's table): trunk 30, shoulders 20, upper legs 15, lower legs and feet 20.
        public const float TrunkTol = 30f, ShoulderTol = 20f, UpperLegTol = 15f, LowerLegTol = 20f;
        // Where Unity's T-pose puts the legs: very slightly apart, the shin a little back of the thigh. `side` is -1 for the figure's left leg, +1 for its right.
        // The legs as OUR body stands in its T-pose (measured on the file: thigh straight down, shin 6.4 degrees back, nothing to the side), and a figure's legs are turned to that the whole way. Unity's own rule
        // leaves a leg alone inside 15 and 20 degrees, which left the Meshy legionary's legs 5.2 degrees apart at each thigh as his "straight": every clip then played his legs that much off ours, and the foot IK,
        // which holds the feet where the clip had them, took it out on the knee (the left shin 15.7 degrees off ours at mid-step).
        public static Vector3 OurUpperLegDir(Vector3 up) => -up;
        public static Vector3 OurLowerLegDir(Vector3 up, Vector3 forward) => (-up - forward * 0.112f).normalized;

        public static Vector3 UpperLegDir(Vector3 right, Vector3 up, float side) => (right * (0.05f * side) - up).normalized;
        public static Vector3 LowerLegDir(Vector3 right, Vector3 up, Vector3 forward, float side) => (right * (0.05f * side) - up - forward * 0.15f).normalized;

        // Which way a foot really points: the long axis of its sole (the points of the foot's skin near the ground), as a yaw in degrees from `forward`, positive toward `right`. The ankle-to-toe bone is no guide: an auto-rigger
        // puts the toe joint where it likes (the Meshy legionary's bones say 27 degrees out, his sandals stand 15 out). `elongation` is the sole's length over its width: under about 1.5 the answer is not to be trusted.
        public static float SoleYawDeg(IReadOnlyList<Vector3> sole, Vector3 forward, Vector3 right, out float elongation)
        {
            elongation = 0f; int n = sole.Count; if (n < 8) return 0f;
            double mx = 0, mz = 0; for (int i = 0; i < n; i++) { mx += Vector3.Dot(sole[i], right); mz += Vector3.Dot(sole[i], forward); }
            mx /= n; mz /= n;
            double a = 0, b = 0, c = 0;
            for (int i = 0; i < n; i++) { double x = Vector3.Dot(sole[i], right) - mx, z = Vector3.Dot(sole[i], forward) - mz; a += x * x; b += x * z; c += z * z; }
            double theta = 0.5 * System.Math.Atan2(2 * b, a - c);          // (the principal axis, measured from `right` toward `forward`)
            double dx = System.Math.Cos(theta), dz = System.Math.Sin(theta); if (dz < 0) { dx = -dx; dz = -dz; }
            double mean = (a + c) / 2, diff = System.Math.Sqrt((a - c) * (a - c) / 4 + b * b); double big = mean + diff, small = System.Math.Max(mean - diff, 1e-12);
            elongation = (float)System.Math.Sqrt(big / small);
            return (float)(System.Math.Atan2(dx, dz) * 180.0 / System.Math.PI);
        }

        // The points of `pts` within `band` (along `up`) of the lowest one: a foot's sole.
        public static List<Vector3> LowBand(IReadOnlyList<Vector3> pts, Vector3 up, float band)
        {
            var o = new List<Vector3>(); if (pts.Count == 0) return o;
            float lo = float.MaxValue; for (int i = 0; i < pts.Count; i++) lo = Mathf.Min(lo, Vector3.Dot(pts[i], up));
            for (int i = 0; i < pts.Count; i++) if (Vector3.Dot(pts[i], up) - lo <= band) o.Add(pts[i]);
            return o;
        }

        // The stamp the import step leaves in the model's import settings: the step's version and the file it was made from. A model whose stamp differs (a new file, a newer step) is done again; one that matches is left alone.
        // A figure's step against our body's: the share of its legs (or of its Humanoid scale) to ours, both measured at the figure's own size. Nothing to measure: ours. Held to what a person's build can be.
        public static float StrideShare(float theirs, float ours) => theirs > 0.0001f && ours > 0.0001f ? System.Math.Min(1.3f, System.Math.Max(0.7f, theirs / ours)) : 1f;

        // How much of the clip's reach a figure's legs can take: its legs' share of its Humanoid scale (the hips' height) against our body's. Unity's foot IK puts the feet where the clip had them times that scale, so a
        // figure whose legs are a smaller share of it (hips set high, ankles high: the Meshy legionary 0.790 against our 0.848) is asked to reach further than its legs go, and the leg straightens at each end of the step.
        // Never over 1 (longer legs reach the places easily) and not under 0.85 (below that the figure is no person's build and the gait would not be the clip's any more).
        public static float LegWarp(float theirLegs, float theirScale, float ourLegs, float ourScale)
        {
            if (theirLegs <= 0.0001f || theirScale <= 0.0001f || ourLegs <= 0.0001f || ourScale <= 0.0001f) return 1f;
            return System.Math.Min(1f, System.Math.Max(0.85f, (theirLegs / theirScale) / (ourLegs / ourScale)));
        }

        // Where the toe joint sits along the foot's skin, from the heel (0) to the tip (1), measured flat along the way from the ankle to that joint. Our body's is at the ball (0.73). An automatic rig may put it in the
        // arch (the Meshy legionary: 0.43), and then the "toes" carry the front half of the foot: every clip that curls the toes folds the foot in the middle and it reads as toes in the air. -1: nothing to measure.
        public static float ToeJointShare(IReadOnlyList<Vector3> footSkin, Vector3 ankle, Vector3 toeJoint, Vector3 up)
        {
            Vector3 d = toeJoint - ankle; d -= up * Vector3.Dot(d, up);
            if (footSkin == null || footSkin.Count < 8 || d.magnitude < 1e-5f) return -1f;
            d = d.normalized; float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < footSkin.Count; i++) { float a = Vector3.Dot(footSkin[i] - ankle, d); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); }
            return hi - lo > 1e-4f ? Mathf.Clamp01((Vector3.Dot(toeJoint - ankle, d) - lo) / (hi - lo)) : -1f;
        }
        // The toes are mapped only when their joint is at the ball of the foot or beyond; else the foot stays one piece (a stiff sole), which is what a foot folded at the arch should have been.
        public const float ToeJointMinShare = 0.6f;
        public static bool ToesAtTheBall(float share) => share < 0f || share >= ToeJointMinShare;

        public const int StepVersion = 5;
        public static string Stamp(string fileHash) => "meshyhumanoid:" + StepVersion + ":" + fileHash;
        public static bool StampFits(string userData, string fileHash) => !string.IsNullOrEmpty(userData) && userData.Trim() == Stamp(fileHash);
    }
}
