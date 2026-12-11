#if UNITY_EDITOR
namespace Ancient.Rts
{
    public partial class HumanoidBody
    {
        // What the leader's run slot is made of, for the section onfootsame.
        public string OnFootState() => $"fastLoop {(jgFast >= 0 && loops != null && jgFast < loops.Length ? loops[jgFast].name : "none")} asked {jgFastAsked} legsFollow {legsFollow} inWork {InWork} mounted {mounted} backward {backward} runFeelW {runFeelW:0.00} runFixW {runFixW:0.00} legW {LoopLegWeight():0.00} cadence {cadenceSpeed:0.0} runClip '{MocapSet.RunClip}' clipOk {Clip(MocapSet.RunClip) != null}";
    }
}
#endif
