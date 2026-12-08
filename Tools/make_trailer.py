#!/usr/bin/env python3
"""Encode the frames captured by `FormulaRacer.exe -trailer` into a trailer MP4.

Frame capture writes trailer_0000.png ... next to the player build. This script
builds a short procedural engine/ambient bed with numpy and muxes both streams
through the ffmpeg binary that ships with imageio-ffmpeg.

Usage:
    python Tools/make_trailer.py
    python Tools/make_trailer.py --frames Builds/Windows/trailer_frames \
                                 --out Dist/Video/FormulaRacer_Trailer.mp4
"""

import argparse
import glob
import math
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FPS = 30
SR = 44100


def smoothstep(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3.0 - 2.0 * x)


def window(t, start, length, attack=0.15, release=0.25):
    """Attack/sustain/release envelope starting at `start` seconds."""
    x = (t - start) / max(length, 1e-6)
    up = np.clip((t - start) / max(attack, 1e-6), 0.0, 1.0)
    down = np.clip((start + length - t) / max(release, 1e-6), 0.0, 1.0)
    body = np.clip(np.minimum(x * 4.0, 1.0), 0.0, 1.0)
    return smoothstep(up) * smoothstep(down) * body


def shaped_noise(rng, n, low, high):
    x = rng.standard_normal(n)
    spectrum = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    f = np.maximum(freqs, 1.0)
    gain = 1.0 / (1.0 + (low / f) ** 4)
    gain *= 1.0 / (1.0 + (f / high) ** 4)
    return np.fft.irfft(spectrum * gain, n)


def make_audio(duration, path):
    n = int(duration * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(20261208)

    left = np.zeros(n)
    right = np.zeros(n)

    def add(signal, gain, pan=0.0):
        nonlocal left, right
        l = gain * (1.0 - max(pan, 0.0))
        r = gain * (1.0 + min(pan, 0.0))
        left += signal * l
        right += signal * r

    # ---------------------------------------------------------------- ambience
    wind = shaped_noise(rng, n, 40.0, 900.0)
    wind_env = 0.05 + 0.10 * smoothstep((t - 2.4) / 3.0) - 0.09 * smoothstep((t - 20.8) / 1.2)
    add(wind * np.clip(wind_env, 0.0, None), 0.35, -0.35)
    add(np.roll(wind, 971) * np.clip(wind_env, 0.0, None), 0.35, 0.35)

    # ---------------------------------------------------------------- dark pad
    pad = (np.sin(2 * np.pi * 55.0 * t) * 0.55
           + np.sin(2 * np.pi * 82.41 * t) * 0.30
           + np.sin(2 * np.pi * 110.0 * t) * 0.18)
    pad *= 0.75 + 0.25 * np.sin(2 * np.pi * 0.11 * t)
    pad_gain = 0.050 + 0.030 * smoothstep((t - 21.4) / 0.8)
    pad_gain *= 1.0 - 0.55 * smoothstep((t - 22.2) / 1.0)
    add(pad * pad_gain, 1.0)

    # ---------------------------------------------------------------- whooshes
    for at in (2.35, 7.15):
        whoosh = shaped_noise(rng, n, 180.0, 2600.0)
        env = np.clip((t - at) / 0.42, 0.0, 1.0) * np.clip((at + 1.3 - t) / 0.9, 0.0, 1.0)
        add(whoosh * smoothstep(env) * 0.16, 1.0, 0.15)

    # ---------------------------------------------------------------- countdown
    for at in (7.55, 8.55, 9.55):
        beep = np.sin(2 * np.pi * 660.0 * t) * window(t, at, 0.16, 0.01, 0.06)
        add(beep, 0.10)
    high = np.sin(2 * np.pi * 1320.0 * t) * window(t, 10.45, 0.34, 0.01, 0.15)
    add(high, 0.12)

    # ---------------------------------------------------------------- engine
    race_start = 10.4
    rev_env = smoothstep((t - race_start) / 2.2)
    rev = np.clip(0.18 + 0.72 * rev_env, 0.0, 1.0)
    rev *= 0.86 + 0.14 * np.sin(2 * np.pi * 0.23 * t + 0.7)
    rev += 0.05 * np.sin(2 * np.pi * 0.9 * t)
    rev = np.clip(rev, 0.0, 1.0)

    freq = 62.0 + 118.0 * rev
    phase = 2 * np.pi * np.cumsum(freq) / SR
    engine = (0.55 * np.sin(phase)
              + 0.26 * np.sin(2.0 * phase + 0.4)
              + 0.13 * np.sin(3.01 * phase + 1.1)
              + 0.07 * np.sin(4.97 * phase))
    engine = np.tanh(engine * 1.6) * 0.5

    engine_env = smoothstep((t - race_start) / 0.6)
    engine_env *= 1.0 - smoothstep((t - 20.7) / 1.1)
    add(engine * engine_env, 0.155)

    # tyre / air rush that follows the rev
    rush = shaped_noise(rng, n, 500.0, 4200.0) * rev
    add(rush * engine_env, 0.030, 0.25)

    # ---------------------------------------------------------------- title boom
    at = 21.35
    boom_t = np.clip(t - at, 0.0, None)
    boom = np.sin(2 * np.pi * (42.0 - 10.0 * boom_t) * boom_t) * np.exp(-2.6 * boom_t)
    add(boom * 0.34, 1.0)
    hit = shaped_noise(rng, n, 120.0, 1800.0) * np.exp(-7.0 * boom_t) * (t >= at)
    add(hit * 0.16, 1.0)

    # ---------------------------------------------------------------- master
    peak = max(np.max(np.abs(left)), np.max(np.abs(right)), 1e-6)
    target = 0.80
    if peak > target:
        left *= target / peak
        right *= target / peak

    # short fades at both ends
    fade = np.clip(t / 0.25, 0.0, 1.0) * np.clip((duration - t) / 0.6, 0.0, 1.0)
    left *= fade
    right *= fade

    data = np.empty(n * 2, dtype=np.int16)
    data[0::2] = np.clip(left, -1.0, 1.0) * 32767
    data[1::2] = np.clip(right, -1.0, 1.0) * 32767

    with wave.open(path, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def find_frames(frames_dir):
    files = sorted(glob.glob(os.path.join(frames_dir, "trailer_*.png")))
    if not files:
        raise SystemExit("No trailer_*.png frames found in " + frames_dir)
    return files


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--frames", default=os.path.join(ROOT, "Builds", "Windows", "trailer_frames"))
    ap.add_argument("--out", default=os.path.join(ROOT, "Dist", "Video", "FormulaRacer_Trailer.mp4"))
    ap.add_argument("--fps", type=int, default=FPS)
    ap.add_argument("--crf", type=int, default=19)
    args = ap.parse_args()

    frames = find_frames(args.frames)

    # frame numbers should be contiguous; rename nothing, just build a pattern
    first = os.path.basename(frames[0])
    last = os.path.basename(frames[-1])
    if len(frames) != int(frames[-1][-8:-4]) - int(frames[0][-8:-4]) + 1:
        raise SystemExit("Frame sequence has gaps between %s and %s" % (first, last))

    duration = len(frames) / float(args.fps)
    print("frames: %d  duration: %.2fs" % (len(frames), duration))

    import imageio_ffmpeg
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()

    tmp_wav = os.path.join(tempfile.gettempdir(), "formula_racer_trailer.wav")
    try:
        make_audio(duration, tmp_wav)
        audio_args = ["-i", tmp_wav, "-c:a", "aac", "-b:a", "160k"]
    except Exception as exc:  # audio is optional
        print("audio synthesis skipped:", exc)
        audio_args = []

    os.makedirs(os.path.dirname(args.out), exist_ok=True)

    cmd = [ffmpeg, "-y", "-hide_banner", "-loglevel", "error",
           "-framerate", str(args.fps), "-i", os.path.join(args.frames, "trailer_%04d.png")]
    cmd += audio_args
    cmd += ["-c:v", "libx264", "-preset", "medium", "-crf", str(args.crf),
            "-pix_fmt", "yuv420p", "-movflags", "+faststart"]
    if audio_args:
        cmd += ["-shortest"]
    cmd += [args.out]

    subprocess.check_call(cmd)

    if os.path.exists(tmp_wav):
        os.remove(tmp_wav)

    size = os.path.getsize(args.out)
    print("video: %s  %.1f MB" % (args.out, size / (1024.0 * 1024.0)))


if __name__ == "__main__":
    main()
