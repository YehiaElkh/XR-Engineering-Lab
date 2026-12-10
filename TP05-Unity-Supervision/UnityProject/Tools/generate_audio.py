#!/usr/bin/env python3
"""
generate_audio.py : génère les 4 sons du TP5 (aucune dépendance, Python 3 seul).

  motor_loop.wav     : ronronnement de moteur (boucle)
  movement_loop.wav  : bruit de roulement / pas (boucle)
  warning_loop.wav   : sirène d'alerte (boucle)
  collision.wav      : bruit de choc (une seule fois)

Usage :  python3 Tools/generate_audio.py
Les fichiers sont écrits dans Assets/Audio/ (16 bits, mono, 44100 Hz).
Vous pouvez les remplacer par vos propres sons (mêmes noms de fichiers).
"""
import math
import os
import random
import struct
import wave

RATE = 44100
OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Audio")


def write_wav(name, samples):
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, name)
    with wave.open(path, "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        data = b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s)) * 32767)) for s in samples)
        f.writeframes(data)
    print("écrit :", os.path.normpath(path), "(%.2f s)" % (len(samples) / RATE))


def motor_loop():
    # 2 s ; fréquences entières -> nombre entier de périodes -> boucle sans clic
    n = RATE * 2
    out = []
    for i in range(n):
        t = i / RATE
        am = 0.8 + 0.2 * math.sin(2 * math.pi * 10 * t)          # modulation 10 Hz
        s = (0.5 * math.sin(2 * math.pi * 100 * t)
             + 0.3 * math.sin(2 * math.pi * 200 * t)
             + 0.15 * math.sin(2 * math.pi * 300 * t))
        out.append(0.6 * am * s)
    return out


def movement_loop():
    # 2 s ; 8 petits "tic" réguliers (4 par seconde), chacun s'éteint avant le suivant
    random.seed(7)
    n = RATE * 2
    out = [0.0] * n
    period = RATE // 4
    burst = int(0.12 * RATE)
    for start in range(0, n, period):
        for k in range(burst):
            if start + k >= n:
                break
            env = math.exp(-k / (0.025 * RATE))
            noise = random.uniform(-1, 1)
            tone = math.sin(2 * math.pi * 500 * k / RATE)
            out[start + k] += 0.6 * env * (0.6 * noise + 0.4 * tone)
    return out


def warning_loop():
    # 2 s ; sirène : la fréquence oscille entre 600 et 1200 Hz, 1 fois par seconde
    n = RATE * 2
    out = []
    phase = 0.0
    for i in range(n):
        t = i / RATE
        freq = 900 + 300 * math.sin(2 * math.pi * 1 * t)
        phase += 2 * math.pi * freq / RATE
        out.append(0.5 * math.sin(phase))
    return out


def collision():
    # 0.8 s ; claquement de bruit + "boum" grave qui s'éteint
    random.seed(11)
    n = int(0.8 * RATE)
    out = []
    for i in range(n):
        t = i / RATE
        noise = random.uniform(-1, 1) * math.exp(-t / 0.08)
        thump = math.sin(2 * math.pi * 70 * t) * math.exp(-t / 0.25)
        out.append(0.9 * (0.6 * noise + 0.8 * thump) * 0.8)
    return out


if __name__ == "__main__":
    write_wav("motor_loop.wav", motor_loop())
    write_wav("movement_loop.wav", movement_loop())
    write_wav("warning_loop.wav", warning_loop())
    write_wav("collision.wav", collision())
    print("Terminé.")
