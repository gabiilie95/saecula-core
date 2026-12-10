#!/usr/bin/env python3
"""Placeholder AI voices for either game (Documentation~/VOICES.md): voices every line of a lines file with Kokoro and writes
<out>/<key>.ogg, the key being Runtime/Voice/Pure/VoiceKey.cs's (FNV-1a 32 of "who|text", white space folded), so the game finds a
clip by the words alone (VoiceBank). A line whose words change gets a new key: `generate` makes its clip, `prune` drops the old one.

  voice_gen.py list     LINES --cast CAST --out DIR          every line, its key, its voice and whether its clip exists
  voice_gen.py generate LINES --cast CAST --out DIR [--force] [--meta]
  voice_gen.py prune    LINES --out DIR                      delete clips (and .meta) no line asks for

LINES: {"lines": [{"who": "Opimia", "text": "..."}, ...]} (a game writes it from its own dialogue). CAST: {"Opimia": {"voice": "af_sarah",
"speed": 1.0}, "default": {...}} (Kokoro voice ids: am_/bm_ male, af_/bf_ female). --meta writes a Unity .meta (fresh GUID) beside each
new clip so a cloud commit needs no editor. Kokoro: $KOKORO_HOME (default ~/UnityDev/voices/kokoro) holding venv/bin/python,
kokoro-v1.0.onnx and voices-v1.0.bin (Ancient Empires' tools/voices/fetch_kokoro.sh makes it). Needs ffmpeg for .ogg (else .wav).
"""
import argparse, json, os, shutil, subprocess, sys, tempfile, uuid

HERE = os.path.dirname(os.path.abspath(__file__))
KOKORO_HOME = os.environ.get("KOKORO_HOME", os.path.expanduser("~/UnityDev/voices/kokoro"))

def fold(s): return " ".join((s or "").split())

def key(who, text):
    h = 2166136261
    for b in (fold(who) + "|" + fold(text)).encode("utf-8"):
        h ^= b; h = (h * 16777619) & 0xFFFFFFFF
    return "%08x" % h

def load_lines(path):
    seen, out = set(), []
    for l in json.load(open(path, encoding="utf-8"))["lines"]:
        who, text = fold(l.get("who", "")), fold(l.get("text", ""))
        if not text: continue
        k = key(who, text)
        if k in seen: continue
        seen.add(k); out.append((k, who, text))
    return out

def clip(out, k):
    for ext in (".ogg", ".wav"):
        if os.path.exists(os.path.join(out, k + ext)): return os.path.join(out, k + ext)
    return None

META = """fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

def generate(lines, cast, out, force, meta):
    py = os.path.join(KOKORO_HOME, "venv", "bin", "python")
    model, voices = os.path.join(KOKORO_HOME, "kokoro-v1.0.onnx"), os.path.join(KOKORO_HOME, "voices-v1.0.bin")
    for p in (py, model, voices):
        if not os.path.exists(p): sys.exit("Kokoro is not set up: missing %s (set KOKORO_HOME)" % p)
    todo = [l for l in lines if force or not clip(out, l[0])]
    print("%d line(s) to voice" % len(todo))
    if not todo: return
    os.makedirs(out, exist_ok=True); ff = shutil.which("ffmpeg")
    with tempfile.TemporaryDirectory() as t:
        jobs = []
        for k, who, text in todo:
            c = cast.get(who) or cast["default"]
            jobs.append({"out": os.path.join(t, k + ".wav"), "voice": c["voice"], "speed": c.get("speed", 1.0), "text": text})
        jf = os.path.join(t, "jobs.json"); json.dump(jobs, open(jf, "w"))
        subprocess.run([py, "-I", os.path.join(HERE, "kokoro_batch.py"), jf, model, voices], check=True, stdout=subprocess.DEVNULL)
        for (k, who, text), j in zip(todo, jobs):
            if ff:
                dst = os.path.join(out, k + ".ogg")
                subprocess.run([ff, "-y", "-loglevel", "error", "-i", j["out"], "-ac", "1", "-af", "volume=-3dB", "-c:a", "libvorbis", "-q:a", "3", dst], check=True)
            else:
                dst = os.path.join(out, k + ".wav"); shutil.copy(j["out"], dst)
            if meta and not os.path.exists(dst + ".meta"): open(dst + ".meta", "w").write(META % uuid.uuid4().hex)
            print("%s  %-18s %s" % (k, who or "narrator", text[:70]))

def prune(lines, out):
    want = {l[0] for l in lines}; n = 0
    for f in sorted(os.listdir(out)) if os.path.isdir(out) else []:
        base, ext = os.path.splitext(f)
        if ext in (".ogg", ".wav") and base not in want:
            os.remove(os.path.join(out, f)); n += 1
            if os.path.exists(os.path.join(out, f + ".meta")): os.remove(os.path.join(out, f + ".meta"))
    print("pruned %d clip(s)" % n)

def main():
    a = argparse.ArgumentParser(); a.add_argument("cmd", choices=["list", "generate", "prune"]); a.add_argument("lines")
    a.add_argument("--cast"); a.add_argument("--out", required=True); a.add_argument("--force", action="store_true"); a.add_argument("--meta", action="store_true")
    o = a.parse_args(); lines = load_lines(o.lines)
    cast = json.load(open(o.cast, encoding="utf-8")) if o.cast else {"default": {"voice": "am_adam", "speed": 1.0}}
    if o.cmd == "list":
        for k, who, text in lines:
            c = cast.get(who) or cast["default"]
            print("%s  %-18s %-10s %s  %s" % (k, who or "narrator", c["voice"], "made   " if clip(o.out, k) else "pending", text[:60]))
    elif o.cmd == "generate": generate(lines, cast, o.out, o.force, o.meta)
    else: prune(lines, o.out)

if __name__ == "__main__": main()
