"""Synthesises the station's looping ambience (reactor hum, lava, ventilation, electrical buzz).
Run: python3 ArtSource/make_audio.py   (needs numpy)
Every partial completes a whole number of cycles and all noise is built from an inverse FFT, so the loops are seamless."""
import os, sys, wave
import numpy as np
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/Audio/Ambience")
R, T = 22050, 8; N = R * T; t = np.arange(N) / R; rng = np.random.default_rng(4)
tone = lambda f, p=0: np.sin(2 * np.pi * round(f * T) / T * t + p)

def noise(lo, hi, tilt=0.0):
    f = np.fft.rfftfreq(N, 1 / R); m = np.where(f > 0, np.maximum(f, 1) ** -tilt, 0) / (1 + (lo / np.maximum(f, .1)) ** 4) / (1 + (f / hi) ** 4)
    a = np.fft.irfft(m * np.exp(1j * rng.uniform(0, 2 * np.pi, len(f))), N); return a / a.std()

def blips(count, f0, f1, dur, rise):
    """Short rising sine 'bloops', wrapped round the end of the loop."""
    a = np.zeros(N)
    for _ in range(count):
        n = int(R * dur * rng.uniform(.6, 1.6)); x = np.arange(n) / R; f = rng.uniform(f0, f1); k = x / x[-1]
        s = np.sin(2 * np.pi * (f * x + f * rise * x * k / 2)) * np.sin(np.pi * k) ** 1.5 * (1 - k) * rng.uniform(.3, 1); a[(rng.integers(N) + np.arange(n)) % N] += s
    return a

def save(name, a, level):
    a = np.tanh(a / a.std() * level * 1.1) ; a *= min(1, .95 / np.abs(a).max())
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((a * 32767).astype("<i2").tobytes())
    print(name, "rms %.2f peak %.2f seam %.4f" % (a.std(), np.abs(a).max(), abs(a[0] - a[-1])))

os.makedirs(OUT, exist_ok=True)
pulse = .75 + .25 * tone(.5)
save("ReactorHum", (tone(55) + .9 * tone(55.25, 1) + .55 * tone(110.25) + .35 * tone(165, 2) + .22 * tone(220.5) + .12 * tone(331)) * pulse + .5 * noise(60, 260, .3) + .07 * noise(1400, 4200) * (.5 + .5 * tone(1)), .22)
save("Lava", 1.2 * noise(25, 140, .4) * (1 + .3 * tone(.375)) + .30 * noise(500, 1600, .3) * (1 + .5 * tone(.25)) + 2.6 * blips(46, 70, 190, .16, .9), .20)
save("Vent", .8 * noise(90, 700, .55) * (1 + .22 * tone(7)) + .35 * tone(58) + .16 * tone(116) + .05 * noise(1500, 5000), .16)
crackle = np.zeros(N)
for s in rng.integers(0, N, 26): n = int(rng.uniform(.004, .03) * R); crackle[(s + np.arange(n)) % N] += rng.normal(size=n) * np.linspace(1, 0, n) ** 2 * rng.uniform(.5, 1)
save("Buzz", .5 * np.tanh(3 * tone(100)) * (.7 + .3 * tone(3)) + .3 * tone(200) + .2 * tone(400) + 3.2 * crackle, .12)
