using Ancient.Combat;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The owner's own motion capture (Assets/ThirdParty/OwnMocap/Resources/OwnMocap, imported and cut by Editor/OwnMocapImport.cs). The folder is read the first time one of its clips is asked for
    // (HumanoidBody.Clip), as the UAL2 library is, and the clips are listed in the action layers only while the jab is switched on (ANCIENT_OWN_JAB).
    public static class OwnMocapClips
    {
        public const string Folder = "OwnMocap";
        public static readonly string[] All = { OwnJabTable.GuardClip, OwnJabTable.JabClip, OwnJabTable.Jab4Clip };

        public static bool Has(string clip) => clip == OwnJabTable.JabClip || clip == OwnJabTable.Jab4Clip || clip == OwnJabTable.GuardClip;

        static bool loaded;
        public static void Ensure()
        {
            if (loaded) return;
            loaded = true;
            using (CoreWatch.Watch("load the own mocap animations", 40)) HumanoidBody.AddClips(Folder);
        }
    }
}
