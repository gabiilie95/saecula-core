using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Core
{
    // A game's clip library: the clips of Saecula Anims its list ships (ClipListRules), each with its key (the path the code asks for). Written before every player build into the game's
    // Resources/SaeculaAnims/ClipLibrary.asset by the editor (Saecula.Core.Editor ClipLibraryWriter), never by hand; the editor itself answers from the package through the same list (ClipLib.EditorFind),
    // so a test in the editor sees exactly the clips the player will have. Referencing the clips (not their files) leaves the files' meshes, avatars and materials out of the build.
    public sealed class ClipLibrary : ScriptableObject
    {
        public const string ResourceName = "SaeculaAnims/ClipLibrary";

        [Serializable]
        public struct Entry
        {
            public string key;
            public AnimationClip clip;
        }

        public List<Entry> clips = new List<Entry>();
        [TextArea] public string list;          // the list it was written from (the log and the smoke sections print it)
        public int packageClips;                // how many clips the package had when it was written (shipped / package = the share this game keeps)

        // The clips a ClipLib query answers (the folder itself or anything under it, or one file), in the order they were written (by key).
        public AnimationClip[] Find(string query)
        {
            string q = ClipListRules.Normal(query);
            var found = new List<AnimationClip>();
            foreach (var e in clips) if (e.clip != null && ClipListRules.Covers(q, e.key)) found.Add(e.clip);
            return found.ToArray();
        }
    }
}
