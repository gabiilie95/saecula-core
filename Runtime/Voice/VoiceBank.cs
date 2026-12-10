// Finds the clip of a spoken line: <folder>/<VoiceKey.Key(who, text)> under Resources (an .ogg or .wav made by Tools~/voices/voice_gen.py).
// A line with no clip has none (the subtitle carries it). Clips are cached, misses too.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saecula.Core.Voice
{
    public static class VoiceBank
    {
        public static Func<string, AudioClip> Loader = path => Resources.Load<AudioClip>(path);          // (a test swaps it)
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public static AudioClip Clip(string folder, string who, string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string path = folder.TrimEnd('/') + "/" + VoiceKey.Key(who, text);
            if (!cache.TryGetValue(path, out var c)) { c = Loader(path); cache[path] = c; }
            return c;
        }

        public static void Forget() { cache.Clear(); }
    }
}
