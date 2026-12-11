using Saecula.Core.Settings;
namespace Ancient.Core
{
    // ANCIENT_ELBOW_FIX: the body's elbow weights smoothed (Rts/HumanoidBody.ElbowFix.cs). On in play, off in a batch run.
    public static class ElbowFix
    {
        public static bool On = Switches.Bool("ANCIENT_ELBOW_FIX", true, false);
    }
}
