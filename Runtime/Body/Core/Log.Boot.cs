using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // Reads the log switches once, before the first scene (docs/DEBUG_MENU.md, Diagnostics): ANCIENT_LOG is the level (empty: info, everything logged as before; the owner decided 2026-11-25 to keep
    // released players logging everything), ANCIENT_LOG_MUTE a list of categories whose info lines are dropped. Log.cs stays engine-free; this half is not on the pure-logic list.
    public static partial class Log
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() => Configure(Switches.Raw("ANCIENT_LOG"), Switches.Raw("ANCIENT_LOG_MUTE"));
    }
}
