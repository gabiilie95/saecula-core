using UnityEngine;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // A turn on the spot with a real clip (the owner's Locomotion and Female Basic Locomotion packs: Rts/EverydayClips.cs, ANCIENT_ANIM_TURNS). The unit's own facing still turns at 720 degrees a second
    // (the game's, untouched); the body is drawn where it faced until the unit has finished turning, then the clip whose angle is nearest plays as a whole-body idle (it is not an action: nothing
    // waits for it and a blow, work or a step cuts it), and the body's turn against its unit (the one local rotation of HumanoidBody.Loco2) is set so that what the clip turns in the pose and what
    // the body is turned add up to the way from the old facing to the new one, by the clip's own curve: at the clip's own angle the body does not turn at all and the feet stand as the clip plants
    // them; at another angle the difference is spread over the turn (the feet pivot by it). While it is pending or playing the loco pass 2 turn does nothing for this body (its rate, its stepping
    // feet and its head lead are off: HumanoidBody.Loco2, Loco2Feet); below TurnClipFrom, beyond the near figures, in a sword or bow stance, in a pose or a mood, and whenever the clip is cut, that
    // turn is what he gets, from wherever the clip left him. Nothing here is saved or sent.
    public partial class HumanoidBody
    {
        public struct TurnClip
        {
            public string name; public bool female, pack; public float angle;          // degrees the clip turns the body, positive to the right
            public float from, to;                                                 // the part of the clip that is played (fractions): its turn without the standing about at either end
            public float[] share;                                                  // how much of the turn is done at nine equal moments of the whole clip (0..1)
        }

        // Measured on the game's bodies (AnimationLab, ANCIENT_ANIM_ONLY=everyday: the hips' line about the upright).
        public static readonly TurnClip[] TurnClipTable =
        {
            new TurnClip { name = "Turn_L90", female = false, angle = -90f, from = 0f, to = 1f, share = new[] { 0f, 0.122f, 0.244f, 0.333f, 0.422f, 0.533f, 0.711f, 0.911f, 1f } },
            new TurnClip { name = "Turn_R90", female = false, angle = 102f, from = 0f, to = 1f, share = new[] { 0f, 0.069f, 0.157f, 0.255f, 0.392f, 0.637f, 0.824f, 0.912f, 1f } },
            new TurnClip { name = "Turn_L", female = false, angle = -176f, from = 0f, to = 1f, share = new[] { 0f, 0.085f, 0.193f, 0.324f, 0.489f, 0.642f, 0.784f, 0.903f, 1f } },
            new TurnClip { name = "Turn_R", female = false, angle = 175f, from = 0f, to = 1f, share = new[] { 0f, 0.091f, 0.2f, 0.337f, 0.497f, 0.651f, 0.783f, 0.903f, 1f } },
            new TurnClip { name = "TurnF_L", female = true, angle = -90f, from = 0f, to = 1f, share = new[] { 0f, 0.122f, 0.256f, 0.389f, 0.511f, 0.611f, 0.733f, 0.867f, 1f } },
            // The bought pack's turns for the sword stance in Combat (Rts/YummyPack.cs; measured on the figure: smoke section yummymeasure). It has no right 180: that turn is the loco turn's.
            new TurnClip { name = "RM_turn_90_L", pack = true, angle = -92f, from = 0f, to = 1f, share = new[] { 0f, 0.040f, 0.247f, 0.532f, 0.754f, 0.981f, 1f, 1f, 1f } },
            new TurnClip { name = "RM_turn_90_R", pack = true, angle = 94f, from = 0f, to = 1f, share = new[] { 0f, 0.063f, 0.260f, 0.422f, 0.643f, 0.840f, 0.963f, 0.999f, 1f } },
            new TurnClip { name = "RM_turn_180", pack = true, angle = -180f, from = 0f, to = 1f, share = new[] { 0f, 0f, 0f, 0.149f, 0.378f, 0.640f, 0.836f, 0.964f, 1f } },
            new TurnClip { name = "TurnF_R", female = true, angle = 90f, from = 0f, to = 1f, share = new[] { 0f, 0.122f, 0.256f, 0.389f, 0.511f, 0.611f, 0.733f, 0.867f, 1f } },
        };
        public static float TurnClipFrom = 50f, TurnClipLow = 0.55f, TurnClipHigh = 1.45f, TurnClipSpeed = 1.3f, TurnClipWait = Ancient.Combat.ResponseTable.TurnWait;

        int tcState;                                             // 0 none, 1 waiting for the unit to finish turning, 2 the clip plays
        int tcAt;
        float tcTheta, tcLastRoot, tcWait;                       // the turn there is to make: the body against its unit as it would be with no clip (kept running as the unit turns: an about-face has no sign of its own)
        public bool TurnClipPlaying => tcState == 2;
        public bool TurnClipBusy => tcState != 0;
        public int TurnClipsPlayed { get; private set; }
        public string TurnClipName => tcState == 2 ? TurnClipTable[tcAt].name : null;

        bool TurnClipFree(float mps)
        {
            bool civil = EverydayClips.Turns && stance == Stance.Civil && stanceWeight[(int)Stance.Civil] > 0.99f;
            return (civil || PackTurnNow) && animBand == AnimLod.Full && L2Near() && mps <= L2TurnStandBelow && !Acting && !InWork && !InPose && !backward && guardW <= 0.02f
                && mood == Mood.None && upperCh != null && !(upperCh.Active && !upperCh.idle);
        }

        // The pack's turns: a man with a drawn sword in Combat (the sword stance fully in) turns on its clips.
        bool PackTurnNow => YummyPack.On && stance == Stance.Sword && ready == Readiness.Combat && stanceWeight[(int)Stance.Sword] > 0.99f && !mounted;

        static float TurnShare(in TurnClip c, float t)
        {
            float x = Mathf.Clamp01(t) * (c.share.Length - 1);
            int i = Mathf.Min(c.share.Length - 2, (int)x);
            return Mathf.Lerp(c.share[i], c.share[i + 1], x - i);
        }

        // Called from L2TurnNow with the unit's facing and the body's turn against it (`off`: the body's yaw less the unit's). True while this owns the turn; `off` is then what the body is to be turned by.
        bool TurnClipTick(float mps, float dt, float rootYaw, ref float off)
        {
            if (tcState == 0)
            {
                if (Mathf.Abs(l2Off) > 1f || Mathf.Abs(off) < 6f || !TurnClipFree(mps)) return false;          // (a turn that begins now, from a body that faced as its unit did)
                tcState = 1; tcTheta = off; tcLastRoot = rootYaw; tcWait = 0f;
                return true;
            }
            if (tcState == 1)
            {
                if (!TurnClipFree(mps)) { tcState = 0; return false; }
                tcWait += dt;
                float turned = Mathf.DeltaAngle(tcLastRoot, rootYaw);
                bool turning = Mathf.Abs(turned) > 0.5f;
                tcLastRoot = rootYaw; tcTheta -= turned;
                off = tcTheta;
                if (turning && tcWait < TurnClipWait) return true;
                if (!TurnClipStart(off)) { tcState = 0; return false; }
            }
            ref readonly TurnClip c = ref TurnClipTable[tcAt];
            string now = ActionClip(true, out float w);
            if (now != c.name || mps > L2TurnStandBelow || InWork || guardW > 0.02f)
            {
                if (now == c.name) CutShort(true, 0.15f);
                tcState = 0;
                return false;                                    // (the loco pass 2 turn takes what is left, from where the body is)
            }
            float yn = TurnShare(c, TurnClipTime01());
            tcTheta -= Mathf.DeltaAngle(tcLastRoot, rootYaw); tcLastRoot = rootYaw;
            off = tcTheta * (1f - yn) - w * c.angle * yn;
            return true;
        }

        bool TurnClipStart(float off)
        {
            float a = Mathf.Abs(off);
            if (a < TurnClipFrom) return false;
            int best = -1; float bestMiss = float.MaxValue;
            bool female = build == BodyBuild.Female, packNow = PackTurnNow;
            for (int pass = 0; pass < 2 && best < 0; pass++)          // (a woman's own clips first, then the men's)
                for (int i = 0; i < TurnClipTable.Length; i++)
                {
                    ref readonly TurnClip c = ref TurnClipTable[i];
                    if (c.pack != packNow || (!packNow && c.female != (female && pass == 0)) || c.angle * off > 0f) continue;          // (the body is to the left of its unit: it turns right)
                    float ratio = a / Mathf.Abs(c.angle);
                    if (ratio < TurnClipLow || ratio > TurnClipHigh) continue;
                    float miss = Mathf.Abs(a - Mathf.Abs(c.angle));
                    if (miss < bestMiss && Clip(c.name) != null) { bestMiss = miss; best = i; }
                }
            if (best < 0) return false;
            ref readonly TurnClip t = ref TurnClipTable[best];
            float seconds = (t.to - t.from) * Clip(t.name).length / TurnClipSpeed;
            if (!Play(t.name, seconds, false, t.from, t.to)) return false;
            idlePlaying = true;                                  // (not an action: a blow, a stroke of work or a step takes over from it as from an idle variant)
            l2TurnFeet = false; l2TurnW = 0f;
            tcAt = best; tcState = 2; TurnClipsPlayed++;
            return true;
        }

        // How far through the whole clip the turn's playable is (0..1).
        float TurnClipTime01()
        {
            if (fullCh == null || fullCh.current < 0) return 1f;
            var p = fullCh.slots[fullCh.current];
            var clip = Clip(TurnClipTable[tcAt].name);
            return clip != null && clip.length > 0f ? (float)(p.GetTime() / clip.length) : 1f;
        }
    }
}
