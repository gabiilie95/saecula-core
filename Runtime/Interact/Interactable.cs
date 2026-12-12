using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Core
{
    // A spot in the world the walker on foot can use with his use key: a door, a ladder, a console, a man to talk to. Moved from Ancient Empires' Core/Interactable.cs into Saecula Core 0.25.0 (name,
    // namespace and GUID kept: scenes and prefabs keep their component), so both games' doors, talkers and stores are the same thing, found the same way and prompted the same way (`Line`, UsePrompt).
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public string prompt;
        public float radius = 2.5f;
        public Action onUse;
        public bool netUse;          // a joiner's body on foot in a versus match may use it (a stall's window): what it opens only asks the host, which judges everything again (Ancient Empires: Combat/CommanderController.Input.cs)

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Use() { onUse?.Invoke(); }

        public static Interactable Nearest(Vector3 from)
        {
            Interactable best = null;
            float bestSqr = float.MaxValue;
            foreach (var i in All)
            {
                float sqr = (i.transform.position - from).sqrMagnitude;
                if (sqr <= i.radius * i.radius && sqr < bestSqr) { bestSqr = sqr; best = i; }
            }
            return best;
        }

        public static Interactable Create(Transform parent, Vector3 worldPos, string prompt, float radius, Action onUse)
        {
            var go = new GameObject("Interact: " + prompt);
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            var i = go.AddComponent<Interactable>();
            i.prompt = prompt;
            i.radius = radius;
            i.onUse = onUse;
            return i;
        }

        // The prompt line for the nearest spot (Saecula Core 0.25.0): "<key>: <prompt>", null when there is none. `key` is the game's own label for its use key ("F", "E", "X" on a pad).
        public static string Line(Interactable near, string key) => near != null ? key + ": " + near.prompt : null;
    }
}
