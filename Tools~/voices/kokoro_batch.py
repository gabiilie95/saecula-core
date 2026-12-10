#!/usr/bin/env python3
"""Runs INSIDE the Kokoro venv (tools/voices/fetch_kokoro.sh): reads a jobs file [{"out": "a.wav", "voice": "am_onyx", "speed": 1.0, "text": "..."}]
and writes each as a mono 24 kHz wav with kokoro-onnx, loading the model once. Used by gen_voices.py; not run by hand.
usage: kokoro_batch.py JOBS.json MODEL.onnx VOICES.bin"""
import json, sys
import soundfile as sf
from kokoro_onnx import Kokoro

jobs = json.load(open(sys.argv[1])); k = Kokoro(sys.argv[2], sys.argv[3])
for j in jobs:
    samples, rate = k.create(j["text"], voice=j["voice"], speed=float(j.get("speed", 1.0)), lang="en-us" if j["voice"][0] == "a" else "en-gb")
    sf.write(j["out"], samples, rate); print("ok", j["out"], flush=True)
