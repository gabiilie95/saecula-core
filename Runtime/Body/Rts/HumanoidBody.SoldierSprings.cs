using Ancient.Combat;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Reaction springs for SOLDIERS (docs/plans/anim-pipeline-streamline.md, stage B4; the owner, 2026-12-10: "the world reacts more"). The leader's trunk and head are sprung when he is struck
    // (HumanoidBody.ReactionSprings); everyone else played the blow weight's fixed curve alone, so a struck man in a line gave the same nod every time. With the switch on, a soldier, a townsman or a
    // beast-fighter STRUCK by a blow gets the same trunk and head springs, a little smaller (SpringRules.SoldierShare), along the way the blow travelled: shoved, past, back, at rest. Not the weapon
    // hand's follow-through when he strikes (the soldiers' grips, the spear's two fists and the shield solve are posed for the clip; the leader's alone were tested with it).
    // Cost: nothing until a blow lands; then six numbers for under a second, and only bodies animated in full (AnimLod.Full: near the camera) take the kick at all. A bump's kick (springGuest,
    // HumanoidBody.BumpReact) is its own and stays as it is. ANCIENT_SOLDIER_SPRINGS=0: the leader only, as before.
    public partial class HumanoidBody
    {
        public static bool SoldierSpringsOn = Switches.Bool("ANCIENT_SOLDIER_SPRINGS", true, false);
        public static long SoldierSpringKicks;                   // what was done (the tests count): kicks given to a body that is neither the leader's nor a bump's guest

        // May this body, not the leader's, take a blow's kick: struck, not striking.
        bool SpringSoldier(bool commit) => SoldierSpringsOn && !commit && !SpringLeader;

        // The size of this body's kick against the leader's.
        float SpringSoldierShare() => SpringLeader || springGuest ? 1f : SpringRules.SoldierShare;
    }
}
