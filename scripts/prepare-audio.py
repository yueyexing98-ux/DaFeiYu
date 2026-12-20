"""Rebuild the shipped audio from the credits' original downloads.

Run with the local cache directory as the only argument. Put Sweater Weather,
RPGsounds_Kenney, FisheefectsComplete and 100-CC0-SFX_0 ZIPs, water.wav,
waterReentry.wav, and the Salamander MP3s there. Requires numpy, scipy,
imageio-ffmpeg. Nothing is downloaded when the widget starts.
"""
import sys
import subprocess
import wave
import zipfile
from pathlib import Path

import imageio_ffmpeg
import numpy as np
from scipy import signal

cache = Path(sys.argv[1])
audio = Path(__file__).resolve().parents[1] / "src" / "audio"
foley = audio / "foley"
foley.mkdir(exist_ok=True, parents=True)
ff = imageio_ffmpeg.get_ffmpeg_exe()
hz = 32000


def read(name, pack=None, channels=1):
    if pack:
        with zipfile.ZipFile(cache / (pack + ".zip")) as archive:
            data = archive.read(next(p for p in archive.namelist() if p.split("/")[-1] == name))
    else:
        data = (cache / name).read_bytes()
    raw = subprocess.check_output([ff, "-v", "error", "-i", "pipe:0", "-ac", str(channels),
                                   "-ar", str(hz), "-f", "f32le", "pipe:1"], input=data)
    return np.frombuffer(raw, "<f4").reshape(-1, channels).copy()


def score():
    # Keep the recording's stereo image and performance dynamics. Join only
    # the very ends of each release; the loop begins and ends in silence.
    names = ["05 - Comfy Cozy", "01 - Nottoway Park", "15 - The Coziest"]
    with subprocess.Popen([ff, "-y", "-loglevel", "error", "-f", "f32le", "-ac", "2",
                           "-ar", str(hz), "-i", "pipe:0", "-c:a", "libvorbis", "-q:a", "5",
                           "-metadata", "artist=Matthew C. Wright", "-metadata", "album=Sweater Weather",
                           "-metadata", "title=Comfy Cozy / Nottoway Park / The Coziest",
                           "-metadata", "license=https://creativecommons.org/licenses/by/4.0/",
                           str(audio / "harbor.ogg")], stdin=subprocess.PIPE) as proc:
        for name in names:
            data = read(name + ".ogg", "sweater_weather_-_ogg_vorbis", 2)
            data *= min(.88 / np.max(np.abs(data)), .073 / data.std())
            data[:hz//8] *= np.linspace(0, 1, hz//8)[:, None]
            data[-hz*2:] *= np.linspace(1, 0, hz*2)[:, None]
            proc.stdin.write(data.astype("<f4").tobytes())
        proc.stdin.close()
        if proc.wait():
            raise RuntimeError("Vorbis encode failed")


def clip(name, source, pack=None, length=1.4, low=90, high=9700):
    data = read(source, pack)[:, 0]
    data = signal.sosfilt(signal.butter(2, [low, high], fs=hz, btype="bandpass", output="sos"), data)
    lead = np.flatnonzero(abs(data) > .045 * max(abs(data)))[0]
    start = max(0, lead - 320)
    data = data[start:start + int(hz*length)]
    data[:32] *= np.linspace(0, 1, 32)
    end = min(len(data)//4, int(hz*(.48 if length > 2 else .072)))
    data[-end:] *= np.linspace(1, 0, end)
    rms = np.std(data[:len(data)//640*640].reshape(-1, 640), axis=1).max()
    data *= min(.87 / max(abs(data)), .22 / rms)
    with wave.open(str(foley / (name + ".wav")), "wb") as writer:
        writer.setnchannels(1)
        writer.setsampwidth(2)
        writer.setframerate(hz)
        writer.writeframes((data*32767).astype("<i2").tobytes())


if __name__ == "__main__":
    score()
    for name in ["footstep00", "footstep01", "footstep04", "footstep05", "cloth1", "cloth2",
                 "cloth3", "cloth4", "bookFlip1", "bookFlip2", "bookFlip3", "doorOpen_1",
                 "doorClose_2", "handleCoins2", "dropLeather", "beltHandle1", "handleSmallLeather"]:
        clip(name, name+".ogg", "RPGsounds_Kenney")
    for name in ["switch_01", "switch_02", "wooden_01", "wooden_02", "dishes_04", "bell_01",
                 "splash_01", "splash_02", "plop_01", "plop_02"]:
        clip(name, name+".ogg", "100-CC0-SFX_0", high=7600)
    clip("reel", "reel.wav", "FisheefectsComplete", .81, 140, 4200)
    for name in ["water", "waterReentry"]:
        clip(name, name+".wav")
    for key in range(48, 97, 6):
        note = ("Fs" if key % 12 else "C") + str(key//12-1)
        clip("key"+str(key), note+".mp3", length=3.2, low=48, high=12200)
