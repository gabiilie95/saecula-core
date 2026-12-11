using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Blows struck on the move keep the gait's trunk (owner 2026-11-23, "the leader's attacks still look wrong"; docs/plans/anim-diagnosis-2026-11-23.md, cause B). A blow struck while he moves plays in the upper layer, whose mask
    // (UpperMask, RightArmMask) holds the `Body` part: the take's spine and chest replaced the gait's, and a take filmed as a lunge laid its 35 to 45 degree fold over the running legs. With ANCIENT_MOVING_BLOW_MASK (default on)
    // such a blow is played in a mask of the arms, the fingers and the head only: the legs' layer keeps the trunk, the blow is the arm's. A blow struck standing is not touched (it plays on the whole body when it can).
    // "Moving" is the body's own speed above StandReactMaxSpeed, the line the stand reactions use. Cost: two more masks, built once; nothing a frame.
    public partial class HumanoidBody
    {
        public static bool MovingBlowOn = Switches.Bool("ANCIENT_MOVING_BLOW_MASK", true, true);
        bool phasedNoBody;                                     // PlayPhased asks the next Play for the mask without the trunk

        bool MovingBlowNoBody() => MovingBlowOn && !mounted && speedNow > StandReactMaxSpeed;

        static AvatarMask noBodyUpperMask, noBodyRightMask;
        static AvatarMask UpperMaskFor(bool rightArmOnly, bool noBody)
        {
            if (!noBody) return rightArmOnly ? RightArmMask() : UpperMask();
            ref AvatarMask m = ref (rightArmOnly ? ref noBodyRightMask : ref noBodyUpperMask);
            if (m != null) return m;
            m = new AvatarMask();
            foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
            {
                if (part == AvatarMaskBodyPart.LastBodyPart) continue;
                bool on = part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.RightFingers
                       || (!rightArmOnly && (part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.LeftFingers));
                m.SetHumanoidBodyPartActive(part, on);
            }
            return m;
        }
    }
}
