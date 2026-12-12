using Ancient.Core;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Runtime/Audio/Pure: the shuffler, the rate limiter, the music sums, the camera sound's sums, the footsteps' rules (Ancient Empires checks the same in its smoke section `soundtocore`).
    static class AudioChecks
    {
        [Area("audio")]
        static void Audio()
        {
            var s = new Shuffler(5, 12345u);
            int prev = -1; bool repeat = false; var seen = new bool[5]; int dealt = 0;
            for (int i = 0; i < 100; i++) { int n = s.Next(); if (n == prev) repeat = true; prev = n; if (i < 5) { seen[n] = true; dealt++; } }
            bool all = true; foreach (var b in seen) all &= b;
            Check.That(!repeat && all && dealt == 5, "the shuffler deals every number once a round and never the same twice in a row");
            Check.That(new Shuffler(1, 1u).Next() == 0, "a bag of one deals zero");

            var r = new RateLimiter(0.1f, 1f, 3);
            Check.That(r.Allow(0f) && !r.Allow(0.05f) && r.Allow(0.2f) && r.Allow(0.4f) && !r.Allow(0.6f) && r.Allow(1.3f), "the limiter keeps the cooldown and at most three starts a second");
            Check.That(r.Allow(0f), "the clock going back starts it again");

            MusicMath.EqualPower(0.5f, out float o, out float n2);
            Check.That(System.Math.Abs(o * o + n2 * n2 - 1f) < 1e-5f, "the cross-fade keeps its power");
            Check.That(MusicMath.CrossfadeSeconds(6f, 30f, 20f) <= 20f * 0.34f + 1e-4f && MusicMath.NextDue(30f, 25f, 6f) && !MusicMath.NextDue(30f, 10f, 6f), "the cross-fade is a third of the shorter track at most; the next track is due near the end");
            MusicMath.Mix(1f, 1f, 1f, out float calm, out float tense);
            Check.That(System.Math.Abs(calm - 0.25f) < 1e-5f && System.Math.Abs(tense - 1f) < 1e-5f, "full tension ducks the calm layer to a quarter");

            Check.That(System.Math.Abs(CameraSoundRules.CutoffHz(0f) - CameraSoundRules.OpenHz) < 1f && System.Math.Abs(CameraSoundRules.CutoffHz(1f) - CameraSoundRules.FarHz) < 1f, "the camera's low-pass runs from open to far");
            var day = CameraSoundRules.BedsFor(0f, false); var night = CameraSoundRules.BedsFor(1f, true);
            Check.That(day.morning == 1f && day.dusk == 0f && night.nightWind == 1f && System.Math.Abs(CameraSoundRules.WorkVolume(1f) - 0.25f) < 1e-5f, "the day's bed is the morning, the night's is the wind; work is a quarter at night");

            Check.That(PackKinds.Of("a/music/x.ogg", 1) == PackKind.Music && PackKinds.Of("a/music/sting_x.ogg", 1) == PackKind.Sting && PackKinds.Of("a/amb/wind.ogg", 1) == PackKind.Loop
                       && PackKinds.Of("a/amb/bird_x.ogg", 1) == PackKind.Short && PackKinds.Of("a/sfx/hit.ogg", PackKinds.LongEffectBytes + 1) == PackKind.Long && PackKinds.Of("a/sfx/wood_x.ogg", 1) == PackKind.Long, "the pack's files are kept by folder and size");

            Check.That(FootfallRules.Crossed(0.9f, 0.05f) && FootfallRules.Crossed(0.45f, 0.55f) && !FootfallRules.Crossed(0.1f, 0.2f) && !FootfallRules.Crossed(0.6f, 0.9f) && !FootfallRules.Crossed(0.3f, 0.3f), "a heel comes down when the step phase passes 0 or 0.5");
            Check.That(FootfallRules.Audible(50f, 0f, out float sc) && sc == 0f && !FootfallRules.Audible(0.5f, 0f, out _) && !FootfallRules.Audible(50f, 31f, out _) && FootfallRules.Audible(50f, 20f, out float se) && se > 0.5f, "only what is near the middle of the picture is heard");
            FootfallRules.ResetSlots();
            int held = 0; for (int id = 1; id <= 30; id++) if (FootfallRules.Claim(id, id / 40f, 10f) >= 0) held++;
            int nearer = FootfallRules.Claim(99, 0f, 10.2f);
            int later = 0; for (int id = 31; id <= 40; id++) if (FootfallRules.Claim(id, 0.5f, 15f) >= 0) later++;
            Check.That(held == FootfallRules.Slots && nearer >= 0 && later >= FootfallRules.Slots - 1, "a company of thirty is eight bodies sounding; a nearer one takes the furthest's place; the slots are free again later");
            Check.That(FootfallRules.PickGround(true, true, true, 1f) == StepGround.Wood && FootfallRules.PickGround(false, true, true, 1f) == StepGround.Snow && FootfallRules.PickGround(false, false, true, 1f) == StepGround.Stone
                       && FootfallRules.PickGround(false, false, false, 0.9f) == StepGround.Mud && FootfallRules.PickGround(false, false, false, 0.1f) == StepGround.Grass, "the ground picks the sound: a deck is wood, snow covers a road, a road is stone, rain makes mud, else grass");
        }
    }
}
