using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The body's ONE state and the blends between states (Combat/BodyState.cs; docs/plans/anim-pipeline-streamline.md, stage A5). Every frame the flags the body already keeps (the pace, mounted, the
    // guard's goal, what each action channel plays) are read into one BodyStateId, with the state before it and when it changed; and the action layers' three times (in, take over, out) are looked up by
    // the state the action came from and the state it leaves into, in place of the same flat time for every pair. Leader, soldiers and townsfolk alike: it is the same body.
    //   ANCIENT_STATE_BLENDS=0: the state is still kept (it is only read), and every time is the flat one it was.
    public partial class HumanoidBody
    {
        public static bool StateBlendsOn = Switches.Bool("ANCIENT_STATE_BLENDS", true, false);
        public static long StateChanges, StateBlendsUsed;          // what was done (the tests count): changes of state, and times a looked-up time differed from the flat one

        BodyStateId bodyState = BodyStateId.Stand, bodyStateWas = BodyStateId.Stand, bodyBase = BodyStateId.Stand;
        float bodyStateAt;
        /// <summary>What the body is doing now, what it was doing before, and for how long it has been doing this.</summary>
        public BodyStateId State => bodyState;
        public BodyStateId StateBefore => bodyStateWas;
        public float StateSeconds => Time.time - bodyStateAt;
        /// <summary>The state underneath any action: standing, under way, guarding or riding.</summary>
        public BodyStateId StateBase => bodyBase;

        // The kind of the action a channel plays now.
        ActionKind KindOf(Channel ch)
        {
            if (ch == null || !ch.Active) return ActionKind.None;
            return BodyState.KindOf(ch.nameKind, ch.idle, ch.work, ch.loop, ch.phased || ch.packAtk, ch.standReact);
        }

        // At Play: what the clip is by its name, the state the body was in as it began, and the kind of the action it cuts short in its layer.
        void StateNotePlay(Channel ch, string clipName)
        {
            ch.cutKind = ch.Active && ch.weight > 0.01f ? KindOf(ch) : ActionKind.None;
            ch.nameKind = BodyState.NameKind(clipName);
            ch.fromState = bodyState;
            ch.leaving = false;
        }

        // Once a frame, before the channels are ticked.
        void TickBodyState()
        {
            ActionKind kind = ActionKind.None;
            if (fullCh != null)
            {
                ActionKind f = KindOf(fullCh), u = KindOf(upperCh);
                bool fullShows = fullCh.Active && (!upperCh.Active || fullCh.weight >= upperCh.weight);
                kind = fullShows ? f : u;
                if (f == ActionKind.Death || u == ActionKind.Death) kind = ActionKind.Death;
                else if (f == ActionKind.Wound || u == ActionKind.Wound || addCur >= 0) kind = ActionKind.Wound;          // (a wound anywhere, the additive layer's too, is what he is doing)
            }
            bodyBase = BodyState.Base(smoothSpeed, mounted, guardGoal > 0f, bodyBase);
            var facts = new BodyFacts { speed = smoothSpeed, mounted = mounted, guarding = guardGoal > 0f, action = kind };
            var now = BodyState.Resolve(facts, bodyBase);
            if (now == bodyState) return;
            bodyStateWas = bodyState; bodyState = now; bodyStateAt = Time.time; StateChanges++;
        }

        // Is the channel's action still fully on (not yet in its fade out)? As before: time left over the fade's length, or held. With the blends by state the fade's length can change while it runs
        // (he sets off, he stops), so once the fade out has begun it is kept going; only a hold or new time (a pose kept up) takes it back.
        bool StateOn(Channel ch, float fadeOut)
        {
            bool on = ch.left > fadeOut || ch.hold;
            if (!StateBlendsOn) return on;
            if (ch.hold || ch.left > fadeOut + 0.3f) { ch.leaving = false; return on; }
            if (!on) ch.leaving = true;
            return on && !ch.leaving;
        }

        float StateFadeIn(Channel ch, float flat)
        {
            float t = BodyState.In(StateBlendsOn, ch.fromState, KindOf(ch), flat);
            if (t != flat) StateBlendsUsed++;
            return t;
        }

        float StateCross(Channel ch, float flat)
        {
            float t = BodyState.Cross(StateBlendsOn, ch.cutKind, KindOf(ch), flat);
            if (t != flat) StateBlendsUsed++;
            return t;
        }

        float StateFadeOut(Channel ch, float flat)
        {
            float t = BodyState.Out(StateBlendsOn, KindOf(ch), bodyBase, flat);
            if (t != flat) StateBlendsUsed++;
            return t;
        }
    }
}
