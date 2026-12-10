# Voices and talking mouths (0.4.0, 2026-12-10)

Gabriel (2026-12-10): Subura's people should have the AI voices Ancient Empires uses "until we figure out a better way", and the
mouth animation should be in both games.

## Clips by key

A spoken line's clip is named by its words: `VoiceKey.Key(who, text)` = FNV-1a 32 of `who|text` after folding white space, 8 hex
digits. Ancient Empires' story clips (`Resources/Story/voice/<key>.ogg`, `StoryVoiceKey`) use the same key, so either game can find a
clip with `VoiceBank.Clip(folder, who, text)`. An edited line has no clip until it is voiced again; the subtitle carries it.

Making clips: `Tools~/voices/voice_gen.py generate <lines.json> --cast <cast.json> --out <Resources folder> --meta`. Kokoro-82M v1.0
(Apache 2.0 weights, run locally with kokoro-onnx; the voices are placeholders like Ancient Empires'). A game writes its own lines
file from its dialogue and keeps its own cast file.

## Talking mouths without a face rig

Our bodies (Quaternius Universal Base Characters and the shapes made from them) have no jaw bone and no blend shapes. Their heads do
have modelled lips and a shallow pocket behind them, so `MouthShape` finds the mouth in the head's own vertices, in a frame built from
the bones (head, neck, upper arms, a foot and its toes), and makes three shapes:

- **Open**: the jaw turned down 11 degrees about a hinge in front of the ear; the upper lip lifts a little.
- **Wide**: the lips drawn back at the corners ("ee").
- **Round**: the lips pushed forward and gathered ("oo").

The lips touch at the front: on the man's head on two rows of unjoined vertices in the same place, on the woman's head across faces.
`MouthShape.Part` labels each vertex of the lips' front upper or lower (nearest along the skin) and gives faces that join the two lips
copies of their upper corners, so the mouth opens along the upper lip's lowest row; shut, nothing shows. A dark strip hung on the head
bone stands behind the lips while the jaw is down (the heads have no mouth inside).

`MouthRig.Ensure(skin, animator)` puts this on a body: the first `Drive` builds a copy of the mesh with the three blend shapes (shared by
every body wearing that mesh) and puts it on the renderer. `LipSync.For(rig).Begin(audioSource)` drives it from the sound playing
(loudness opens the jaw; a high crossing rate draws the lips wide, a low one rounds them; a hiss keeps the teeth close); `End()` lets
it close and sleep. Beards and moustaches are not moved yet (a beard skinned to the head stays still while the chin drops).

Tests: pure areas `voicekey`, `lipsignal`, `mouthshape` (the three real heads; `MOUTH_DUMP=<dir>` writes the shapes and OBJ meshes for
pictures). Each game has its own smoke section with a real body.

## Later

- Phoneme-timed visemes baked when a clip is made (Kokoro knows its phonemes): better than the sound's shape alone.
- A real face rig (jaw bone and shapes in Blender) when the character bodies move here (extraction step 3).
- uLipSync (MIT, free) or NVIDIA Audio2Face (offline bake) if the sound-driven mouth is not enough: each needs Gabriel's yes.

## A game that swaps body meshes itself

`MouthRig` puts its copy on the renderer whenever it drives the mouth. A game that also sets `sharedMesh` (Ancient Empires' `ClothesSkin`
cuts the skin under clothes) must read through `MouthRig.SourceOf(cur)` and leave the renderer alone when the mesh it wants is the
mouthed copy's source; otherwise each would replace the other's mesh every frame.
