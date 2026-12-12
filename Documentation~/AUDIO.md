# Audio (Saecula.Core.Audio)

Moved from Ancient Empires on 2026-12-12 with GUIDs, names and the namespace (`Ancient.Core`) kept, so assets and tests read as before. Only what is plain arithmetic or can be reached through hooks moved; the sound engine itself stays in each game (see below).

| File | What |
|---|---|
| `Pure/AudioPackLogic.cs` | `Shuffler` (a bag of numbers dealt without repeats, its own random generator), `RateLimiter` (cooldown + starts per window, no allocation), `MusicMath` (equal-power cross-fade, when the next track is due, calm/tense mix). |
| `Pure/AudioPackKinds.cs` | `PackKind`, `PackKinds.Of(path, bytes)`: how an audio-pack file is imported by its folder and size. |
| `Pure/CameraSoundRules.cs` | The camera-following sound: low-pass by height, the day/dusk/night beds, quiet workshops at night. |
| `Pure/FootfallRules.cs` | `StepGround`, and the footsteps' sums: which heel counts, the cone round the line of sight, the eight shared places, which ground picks the cue. |
| `Footfalls.cs` | The gait's heel hook (`OnFootHost.FootPlanted = Footfalls.Plant`): near the middle of the picture, at most eight bodies, a rate limit, quieter in a crowd. |
| `FootfallHooks.cs` | What a game fills in: `Voice` (play the heard heel), `Ground`, `OnIce`, `Heel`, `Load`. Unset, the footsteps are silent. |

## What a game does

- **Ancient Empires** fills the hooks in `Rts/FootfallHostRts.cs` (its cue per `StepGround`, the leader's weight and thud, frozen lakes, the road/deck/season/rain ground) from `OnFootHostRts.Wire`; the pack, `Sfx`, `Cue`, music, ambient emitters and the camera sound's engine side stay there.
- **Subura** fills `Voice` (and `Ground`) with its own clips and sets `OnFootHost.FootPlanted = Footfalls.Plant` (`SUBURA_SHARED_AUDIO`).

## Not moved, and why

`AudioPack`, `Sfx`, `MusicPlayer`, `AmbientEmitters`, `CameraSound`, `FreeAssets`, `GeneratedMusic` and the pack manifest are tied to Ancient Empires' `Cue` enum, `FactionId`, `Climate`, `Match` and its clip packs. A later step can lift the cue table when Subura has cues of its own.
