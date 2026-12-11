using Ancient.Combat;

namespace Saecula.Core.Controls
{
    // Where a body's intent comes from, with no game type in it: a game's keyboard and pad, a test's script, a recording, a remote player. Ancient Empires' IFounderInput is the same contract with its
    // controller passed in (it has older sources that read the controller's test statics); a new game implements this one.
    public interface IOnFootInput
    {
        // This frame's intent. The same for every call in one frame, and it uses nothing up: a source that keeps a press until the body has taken it says so in Took.
        FounderIntent Read(float dt);
        // The body acted on (or looked at) these presses this frame.
        void Took(FounderButtons b);
        // True for the body whose view is this machine's screen (it drives the camera).
        bool Local { get; }
    }

    // Plays a fixed intent (tests, picture runs, cut scenes): what `Now` says, every frame; presses are for one Read only.
    public sealed class FixedOnFootInput : IOnFootInput
    {
        public FounderIntent Now;
        public bool Local { get; set; } = true;
        public FounderIntent Read(float dt) { var i = Now; Now.pressed = FounderButtons.None; return i; }
        public void Took(FounderButtons b) { }
    }
}
