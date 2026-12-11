using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The heavy blow's raise held at its top (BodyVisuals.RaiseWeaponFor: the click held past the threshold) is let go in whichever action layer it plays. Since the layers (HumanoidBody.BlowLayer) a raise struck
    // standing plays on the WHOLE body, and LetGo (the bow's, the upper layer only) never looked there: a heavy given up (the guard raised while drawn back, no stamina at the release) kept the sword up for good,
    // and the spear's heavy, whose release is the procedural thrust (ThrustRig) and plays no clip over the raise, left the spear raised over his head until the next action (the owner's rc9 video, 28 to 33 s:
    // "spear got stuck after"). A new clip in either layer always let go of it (HumanoidBody.Play); this is for the routes that play none. ANCIENT_HELD_RAISE_FIX=0: the old LetGo only.
    public partial class HumanoidBody
    {
        public static bool HeldRaiseFix = Switches.Raw("ANCIENT_HELD_RAISE_FIX") != "0";

        // Lets go of an action held on its frame in either layer (not a pose kept by HumanoidBody.Pose): it fades out as any action ends.
        public void LetGoHeld()
        {
            if (!HeldRaiseFix) { LetGo(); return; }
            LetGoHeld(fullCh); LetGoHeld(upperCh);
        }

        void LetGoHeld(Channel ch)
        {
            if (ch == null || !ch.Active || !ch.hold || ch.loop) return;
            ch.hold = false;
            ch.left = Mathf.Min(ch.left, FadeOut);
        }
    }
}
