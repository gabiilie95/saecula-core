using UnityEngine;

namespace Ancient.Combat
{
    // The sheathed leader's punch (the owner, 2026-11-04: "attack when sheathed should be punched, it's a bit frustrating how it unsheathes accidentally"; docs/plans/leader-feel-bundle-findings.md).
    // With the weapon put away (R, LeaderSheathe) the attack button throws a short cross with the empty fist and never takes the weapon up: R is the only key that draws. The punch is light (a third of
    // his base damage, a small shove, a few frames of freeze, a small cost in wind) and has a clip of its own (Melee_Punch, tools/blender/make_melee_clips.py). A friend in front of him (his own people)
    // is only shoved: no damage, no wound, no fright (CommanderController.Punch). Work is not a blow: a click at a tree, a rock or a site still works the tool. Armed combat is not touched.
    // Moved from Ancient Empires' Combat/LeaderPunch.cs into Saecula Core 0.28.0 (name, namespace and GUID kept): Subura's fists are these numbers (OnFootFighter).
    public static class LeaderPunch
    {
        public static float Anticipation = 0.12f, Recovery = 0.30f;       // seconds from the click to the fist's contact, and from the contact until he is free (the clip's own is 0.6 s)
        public static float Reach = 2.0f, MinDot = 0.35f;                 // metres from his middle to the man's (a fist's reach), and the arc in front (cosine)
        public static float DamageShare = 0.3f;                           // of his base damage (the weapon's is not in it)
        public static float Knock = 2.0f, ShoveKnock = 3.5f;              // the shove of a punch at a foe, and at a friend (a push, no harm)
        public static float Cost = 4f;                                    // wind: 0.4 of a light blow's
        public static float Freeze = 0.03f, Shake = 0.03f, Kick = 0.02f;  // what a punch that lands is felt as
        public static float Buffer = 0.2f;                                // a click pressed this long before the last punch is over is kept
        public static float Lunge = 0.35f, LungeStop = 1.2f;              // the step into it, to a foe in front (stopping this short of his middle)
        public static float TurnRate = 540f;                              // degrees a second he turns to the man while the fist is coming
        public static float WalkAnticipation = 0.5f, WalkRecovery = 1f;   // his pace in the anticipation and at the end of the recovery

        // What the punches have done (for the tests and the log).
        public static int Thrown, Landed, Shoves;
        public static float LastDamage;
        public static int LastHits, LastShoved;

        public static float DamageOf(float baseDamage, float skillMult) => Mathf.Max(0f, baseDamage) * Mathf.Max(0f, skillMult) * DamageShare;
    }
}
