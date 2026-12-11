using Ancient.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The free Human Melee Animations pack's directional run for the leader (docs/plans/free-pack-leader-findings.md; ANCIENT_PACK_LOCO, off by default). When he moves well off the way his chest faces (a step across or back at pace, a
    // cut, aiming while he moves) the eight `Run01` loops (4 m/s, legs and hips pointing the way he goes, feet planted to 0.01 m a metre against 0.08 to 0.11 for the forward run turned by hand) are laid over his own legs and trunk
    // by a layer that takes the body and the legs only: his arms, head and hands stay what the stance and the grip made them. The pack's hips and chest are turned with the run (the hips the way he goes, the chest half of it), so
    // the legs' re-aim (HumanoidBody.Strafe) only supplies what the loops do not (his chest is turned back to the front by the part of the pack's chest turn that is in the pose). No start, stop or turn clips come with the pack:
    // his motor, skid, lean and weight shift stay on top as they are. The leader's body only (built the first time he asks for it); nothing here runs while it is off, and nothing scales with the army.
    public partial class HumanoidBody
    {
        public static bool PackLocoOn = Switches.Bool("ANCIENT_PACK_LOCO", true, false);       // (on in play, off in batch tests)
        public static float PackMinSpeed = 2.4f, PackFullSpeed = 3.0f;        // the loops are 4 m/s runs: under about 0.6 of that they are a slow-motion bound, so the pack comes in between these paces
        public static float PackFromAngle = 28f, PackFullAngle = 55f;         // and from this far off the way the chest faces (degrees)
        public static float PackFlipHold = 0f, PackFlipRate = 20f;           // how long the pack is out while the family changes, and how fast it goes
        public static float PackShareRate = 7f, PackWeightRate = 9f;          // how fast the layer and the choice of loops follow (per second)

        public static bool PackStraight;                                      // (a proposal, code only: the pack's forward loop for the straight walk too, off a sprint; docs/plans/pack-loco-polish-findings.md)
        public bool packWanted;                                               // set by the leader's controller each frame (the switch is on, he is on foot and moving)
        public float packAngle;                                               // degrees, the way he moves against the way he faces (-180 to 180, positive to his right)
        public float PackShare => packShare;
        public bool PackBuilt => packBuilt;
        public float PackHipYaw => packShare * packHip;                       // what the pack's hips already turn (degrees; the re-aim supplies the rest)

        const int PackN = 8;                                                  // Forward, ForwardRight, Right, BackwardRight, Backward, BackwardLeft, Left, ForwardLeft
        static readonly string[] PackNames = { "Forward", "ForwardRight", "Right", "BackwardRight", "Backward", "BackwardLeft", "Left", "ForwardLeft" };
        // From the audit on the leader's rig (SmokeTestRunner.PackLocoAudit): the hips' and the shoulders' mean heading in each loop (degrees; the back loops run facing away from the way they go), and where the left heel comes down (0..1).
        static readonly float[] PackHipYawOf = { 0f, 44f, 88f, -45f, -1f, 43f, -89f, -45f };
        static readonly float[] PackDownOf = { 0f, 0f, 0f, 0.722f, 0.722f, 0.722f, 0f, 0f };
        const float PackPace = 3.99f;                                         // m/s at body scale 1, the same in all eight

        AnimationLayerMixerPlayable packLayers;
        AnimationMixerPlayable packMixer;
        AnimationClipPlayable[] packClips;
        float packLength = 0.6f, packPhase, packHold, packShare, packHip, packRawHead, packStanceHead;
        readonly float[] packW = new float[PackN], packTarget = new float[PackN];
        bool packBuilt, packFailed, packWasBack;
        static AvatarMask packMask;

        // The body, the legs and the feet's IK goals: not the head, the arms or the hands (the stance and the grip keep those).
        static AvatarMask PackMask()
        {
            if (packMask != null) return packMask;
            packMask = new AvatarMask();
            foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
            {
                if (part == AvatarMaskBodyPart.LastBodyPart) continue;
                packMask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.Root || part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.LeftLeg || part == AvatarMaskBodyPart.RightLeg
                    || part == AvatarMaskBodyPart.LeftFootIK || part == AvatarMaskBodyPart.RightFootIK);        // (the feet's IK goals too: without them the feet follow his own run's goals, not the pack's)
            }
            return packMask;
        }

        // The pack's loops from Resources (once, for the leader's body when he first needs them), laid over the locomotion as a layer of their own, below the actions.
        void BuildPack()
        {
            packBuilt = true;
            var found = new AnimationClip[PackN];
            foreach (var c in ClipLib.All("KevinIglesias"))
                for (int i = 0; i < PackN; i++) if (c.name == "HumanM@Run01_" + PackNames[i]) found[i] = c;
            foreach (var c in found) if (c == null) { packFailed = true; return; }
            packLength = found[0].length;
            packLayers = AnimationLayerMixerPlayable.Create(graph, 2);
            packMixer = AnimationMixerPlayable.Create(graph, PackN);
            packClips = new AnimationClipPlayable[PackN];
            for (int i = 0; i < PackN; i++)
            {
                var p = AnimationClipPlayable.Create(graph, found[i]);
                p.SetApplyFootIK(LoopIk);
                p.SetSpeed(0);
                graph.Connect(p, 0, packMixer, i);
                packMixer.SetInputWeight(i, 0f);
                packClips[i] = p;
            }
            graph.Disconnect(layers, 0);
            graph.Connect(loco, 0, packLayers, 0);
            packLayers.SetInputWeight(0, 1f);
            graph.Connect(packMixer, 0, packLayers, 1);
            packLayers.SetInputWeight(1, 0f);
            packLayers.SetLayerMaskFromAvatarMask(1, PackMask());
            graph.Connect(packLayers, 0, layers, 0);
            layers.SetInputWeight(0, 1f);
        }

        // From the end of Loco, every frame. `scale` is the body's stride scale, `v` the real pace.
        void PackTick(float v, float scale, float dt)
        {
            bool want = PackLocoOn && !MocapSet.Active && packWanted && legsFollow && !mounted && !InWork && graph.IsValid() && !SideOnWanted;          // (not over the side-on sword set's own strafes: HumanoidBody.SwordSide)
            if (!want && packShare <= 0f)
            {
                packHip = 0f;
                if (packBuilt) packPhase = phase;                          // (kept in step with the loops for the moment he asks)
                return;
            }
            if (!packBuilt) { if (!want || packFailed) return; BuildPack(); if (packFailed) return; }
            float a = Mathf.Abs(packAngle);
            float gate = want ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PackMinSpeed, PackFullSpeed, cadenceSpeed)) * (PackStraight ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.8f, 6.8f, cadenceSpeed)) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PackFromAngle, PackFullAngle, a))) : 0f;
            if (backward != packWasBack) { packWasBack = backward; packHold = PackFlipHold; }                 // the family of loops changes (the hips turn half way round): his own legs make that turn, the pack is out of it for a moment
            if (packHold > 0f) { packHold -= dt; gate = 0f; }
            packShare = Mathf.MoveTowards(packShare, gate, (gate <= 0f && packHold > 0f ? PackFlipRate : PackShareRate) * dt);

            // Which loops: the forward ones while the legs run forward, the back ones while they run backward (visuals.backward), the two nearest to the way the legs point.
            for (int i = 0; i < PackN; i++) packTarget[i] = 0f;
            if (!backward)
            {
                float e = Mathf.Clamp(packAngle, -100f, 100f), m = Mathf.Abs(e);
                int near = e >= 0f ? 1 : 7, far = e >= 0f ? 2 : 6;
                if (m <= 45f) { packTarget[0] = 1f - m / 45f; packTarget[near] = m / 45f; }
                else { float t = Mathf.Min(1f, (m - 45f) / 45f); packTarget[near] = 1f - t; packTarget[far] = t; }
            }
            else
            {
                float e = Mathf.Clamp(packAngle - Mathf.Sign(packAngle) * 180f, -100f, 100f), m = Mathf.Min(45f, Mathf.Abs(e));
                packTarget[4] = 1f - m / 45f; packTarget[e >= 0f ? 5 : 3] = m / 45f;
            }
            float sum = 0f;
            for (int i = 0; i < PackN; i++) { packW[i] = Mathf.MoveTowards(packW[i], packTarget[i], PackWeightRate * dt); sum += packW[i]; }
            if (sum < 0.001f) { packW[0] = 1f; sum = 1f; }
            float hip = 0f;
            for (int i = 0; i < PackN; i++) { packW[i] /= sum; hip += packW[i] * PackHipYawOf[i]; }
            packHip = hip;

            // Its own cadence: the loops keep a stride of their own, so the real pace sets how fast they turn over (like the gait's loops).
            float stride = PackPace * scale * packLength;
            float freq = Mathf.Clamp(cadenceSpeed / Mathf.Max(0.05f, stride), 0.45f / packLength, 1.7f / packLength);
            if (cadenceSpeed < StandSpeed) freq = 0f;
            packPhase = Mathf.Repeat(packPhase + freq * dt, 1f);
            for (int i = 0; i < PackN; i++)
            {
                packMixer.SetInputWeight(i, packW[i]);
                if (packW[i] > 0.001f) packClips[i].SetTime(Mathf.Repeat(packPhase + PackDownOf[i], 1f) * packLength);
            }
            packLayers.SetInputWeight(1, packShare);
        }

        // The shoulder line's heading against the body's forward (degrees, positive to the right).
        float ShoulderHeading()
        {
            var l = Bone(HumanBodyBones.LeftUpperArm); var r = Bone(HumanBodyBones.RightUpperArm);
            if (l == null || r == null) return 0f;
            Vector3 d = r.position - l.position;
            return Vector3.SignedAngle(transform.forward, Vector3.Cross(new Vector3(d.x, 0f, d.z), Vector3.up), Vector3.up);
        }

        // Called from ApplyLegsTurn before the legs are turned: how far the spine must turn so the shoulders face where his stance had them. The pack's trunk comes with its own twist (the shoulders half way round with the hips), and what the
        // arms and the guard do on top of it differs from one side to the other, so the heading really in the pose is read (slowly: a stride's own twist is left alone) against what it was before the pack came in.
        float PackChestFix(float dt)
        {
            float h = ShoulderHeading();
            packRawHead += Mathf.DeltaAngle(packRawHead, h) * (1f - Mathf.Exp(-dt / 0.3f));
            if (packShare < 0.02f) { packStanceHead = packRawHead; return 0f; }
            return Mathf.DeltaAngle(packRawHead, packStanceHead);
        }
    }
}
