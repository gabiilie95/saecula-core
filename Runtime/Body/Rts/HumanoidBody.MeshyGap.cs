namespace Ancient.Rts
{
    // Read-only views of the action layers for the Meshy gap clips' smoke section (`meshygap`): which channel an action sits in and which one plays now.
    public partial class HumanoidBody
    {
        internal bool UpperChannelHas(string clipName) => upperCh != null && upperCh.index.ContainsKey(clipName);
        internal bool FullChannelHas(string clipName) => fullCh != null && fullCh.index.ContainsKey(clipName);
        internal bool UpperChannelPlaying => upperCh != null && upperCh.Active;
        internal bool FullChannelPlaying => fullCh != null && fullCh.Active;
        internal static bool UpperMaskActive(UnityEngine.AvatarMaskBodyPart part) => UpperMask().GetHumanoidBodyPartActive(part);
    }
}
