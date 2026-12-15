"""
Genera los loops de música del juego por síntesis (sin dependencias externas).

Uso:  py Tools/generar_musica.py

Escribe tres .wav en Assets/Resources/Music/:
  Menu.wav  -> menú principal (ambiente tranquilo)
  Nivel.wav -> nivel 1 (ritmo constante)
  Jefe.wav  -> pelea del jefe (más tensa y rápida)

Los loops son exactamente de N compases y las notas que se pasan del final se
envuelven al principio, así que el corte al repetir no se escucha.
"""

import math
import os
import random
import wave

SR = 44100
DESTINO = os.path.join("Assets", "Resources", "Music")

# ------------------------------------------------------------------ utilidades


def hz(nota_midi):
    return 440.0 * (2.0 ** ((nota_midi - 69) / 12.0))


def envolvente_ad(i, n, ataque, caida):
    """Ataque lineal corto + caída exponencial."""
    t = i / SR
    a = t / ataque if ataque > 0 and t < ataque else 1.0
    return a * math.exp(-t / caida)


def render_sierra(freq, dur, amp, caida=0.35, ataque=0.005, filtro=0.35):
    n = int(dur * SR)
    out = [0.0] * n
    fase = 0.0
    inc = freq / SR
    lp = 0.0
    for i in range(n):
        fase += inc
        if fase >= 1.0:
            fase -= 1.0
        v = 2.0 * fase - 1.0
        lp += filtro * (v - lp)
        out[i] = lp * envolvente_ad(i, n, ataque, caida) * amp
    return out


def render_cuadrada(freq, dur, amp, caida=0.25, ataque=0.004, filtro=0.5):
    n = int(dur * SR)
    out = [0.0] * n
    fase = 0.0
    inc = freq / SR
    lp = 0.0
    for i in range(n):
        fase += inc
        if fase >= 1.0:
            fase -= 1.0
        v = 1.0 if fase < 0.5 else -1.0
        lp += filtro * (v - lp)
        out[i] = lp * envolvente_ad(i, n, ataque, caida) * amp
    return out


def render_seno(freq, dur, amp, caida=0.4, ataque=0.005):
    n = int(dur * SR)
    out = [0.0] * n
    fase = 0.0
    inc = freq / SR
    for i in range(n):
        fase += inc
        out[i] = math.sin(2.0 * math.pi * fase) * envolvente_ad(i, n, ataque, caida) * amp
    return out


def render_pad(freqs, dur, amp, ataque=0.6, caida=2.0, detune=0.004):
    """Acorde sostenido con dos sierras desafinadas: colchón de fondo."""
    n = int(dur * SR)
    out = [0.0] * n
    lp = [0.0] * len(freqs) * 2
    fases = [0.0] * len(freqs) * 2

    incs = []
    for f in freqs:
        incs.append((f * (1.0 - detune)) / SR)
        incs.append((f * (1.0 + detune)) / SR)

    ataque_s = max(ataque, 0.001)

    for i in range(n):
        t = i / SR
        env = min(1.0, t / ataque_s) * math.exp(-t / caida)
        s = 0.0

        for k in range(len(incs)):
            fases[k] += incs[k]
            if fases[k] >= 1.0:
                fases[k] -= 1.0
            v = 2.0 * fases[k] - 1.0
            lp[k] += 0.12 * (v - lp[k])
            s += lp[k]

        out[i] = (s / len(incs)) * env * amp

    return out


def render_bombo(dur=0.35, amp=0.9):
    n = int(dur * SR)
    out = [0.0] * n
    fase = 0.0

    for i in range(n):
        t = i / SR
        f = 45.0 + 130.0 * math.exp(-t / 0.045)
        fase += f / SR
        out[i] = math.sin(2.0 * math.pi * fase) * math.exp(-t / 0.16) * amp

    return out


def render_caja(dur=0.20, amp=0.45):
    n = int(dur * SR)
    out = [0.0] * n
    anterior = 0.0

    for i in range(n):
        t = i / SR
        ruido = random.uniform(-1.0, 1.0)
        brillante = ruido - anterior * 0.6  # paso alto simple
        anterior = ruido
        tono = math.sin(2.0 * math.pi * 190.0 * t) * 0.4
        out[i] = (brillante * 0.6 + tono) * math.exp(-t / 0.07) * amp

    return out


def render_charles(dur=0.06, amp=0.18):
    n = int(dur * SR)
    out = [0.0] * n
    anterior = 0.0

    for i in range(n):
        t = i / SR
        ruido = random.uniform(-1.0, 1.0)
        brillante = ruido - anterior
        anterior = ruido
        out[i] = brillante * 0.5 * math.exp(-t / 0.018) * amp

    return out


# ------------------------------------------------------------------- la pista


class Pista:
    def __init__(self, compases, bpm, nombre):
        self.bpm = bpm
        self.negro = 60.0 / bpm
        self.compases = compases
        self.duracion = compases * 4 * self.negro
        self.n = int(round(self.duracion * SR))
        self.buf = [0.0] * self.n
        self.nombre = nombre

    def sumar(self, cuando, muestra):
        inicio = int(cuando * SR)
        n = self.n
        for i, v in enumerate(muestra):
            self.buf[(inicio + i) % n] += v

    def guardar(self, ruta):
        pico = max(1e-9, max(abs(v) for v in self.buf))
        escala = 0.72 / pico

        datos = bytearray()
        for v in self.buf:
            s = int(max(-1.0, min(1.0, v * escala)) * 32767)
            datos += s.to_bytes(2, "little", signed=True)

        with wave.open(ruta, "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(SR)
            w.writeframes(bytes(datos))

        print("  %-28s %5.1fs  %.1f MB" % (os.path.basename(ruta), self.duracion,
                                           os.path.getsize(ruta) / 1048576.0))


# ----------------------------------------------------------------- composición

# Acordes en La menor: (bajo midi, notas del arpegio en midi, notas del pad)
ACORDES = {
    "Am": (45, [69, 72, 76], [57, 60, 64]),   # A  C  E
    "F":  (41, [65, 69, 72], [53, 57, 60]),   # F  A  C
    "C":  (48, [72, 76, 79], [55, 60, 64]),   # C  E  G
    "G":  (43, [67, 71, 74], [55, 59, 62]),   # G  B  D
}

PROGRESION = ["Am", "F", "C", "G"]


def armar(nombre, bpm, compases, bajo_por_negro, arpegio_por_negro,
          pad_amp, bombo, caja, charles, arp_amp, bajo_amp, pad_caida, semilla):
    random.seed(semilla)

    p = Pista(compases, bpm, nombre)
    negro = p.negro
    compas = 4 * negro

    for c in range(compases):
        acorde = PROGRESION[c % len(PROGRESION)]
        raiz, arpegio, pad = ACORDES[acorde]
        inicio = c * compas

        # --- bajo (sierras cortas) ---
        pasos_bajo = int(4 * bajo_por_negro)
        for k in range(pasos_bajo):
            cuando = inicio + k * (compas / pasos_bajo)
            nota = raiz + (12 if (k % 4 == 3) else 0)
            p.sumar(cuando, render_sierra(hz(nota), compas / pasos_bajo * 1.6,
                                          bajo_amp, caida=0.22, filtro=0.30))

        # --- pad (colchón) ---
        p.sumar(inicio, render_pad([hz(n) for n in pad], compas * 1.02,
                                   pad_amp, ataque=0.5 * negro, caida=pad_caida))

        # --- arpegio ---
        pasos_arp = int(4 * arpegio_por_negro)
        for k in range(pasos_arp):
            cuando = inicio + k * (compas / pasos_arp)
            nota = arpegio[k % len(arpegio)] + (12 if k % 8 >= 4 else 0)
            p.sumar(cuando, render_cuadrada(hz(nota), compas / pasos_arp * 2.2,
                                            arp_amp, caida=0.09, filtro=0.45))

        # --- batería ---
        for negra in range(4):
            cuando = inicio + negra * negro

            if bombo and negra in (0, 2):
                p.sumar(cuando, render_bombo())

            if caja and negra in (1, 3):
                p.sumar(cuando, render_caja())

            if charles:
                for medio in (0.0, 0.5):
                    p.sumar(cuando + medio * negro, render_charles())

    ruta = os.path.join(DESTINO, nombre + ".wav")
    p.guardar(ruta)


def main():
    os.makedirs(DESTINO, exist_ok=True)

    print("Generando música en", DESTINO)

    # Menú: lento, sin batería, apenas un pulso de bajo y mucho pad.
    armar("Menu", bpm=84, compases=8,
          bajo_por_negro=0.5, arpegio_por_negro=1.0,
          pad_amp=0.30, bombo=False, caja=False, charles=False,
          arp_amp=0.055, bajo_amp=0.22, pad_caida=3.0, semilla=7)

    # Nivel: ritmo constante, batería completa.
    armar("Nivel", bpm=124, compases=8,
          bajo_por_negro=2.0, arpegio_por_negro=2.0,
          pad_amp=0.16, bombo=True, caja=True, charles=True,
          arp_amp=0.085, bajo_amp=0.30, pad_caida=1.8, semilla=19)

    # Jefe: más rápido y más agresivo.
    armar("Jefe", bpm=152, compases=8,
          bajo_por_negro=2.0, arpegio_por_negro=4.0,
          pad_amp=0.10, bombo=True, caja=True, charles=True,
          arp_amp=0.075, bajo_amp=0.34, pad_caida=1.2, semilla=31)

    print("Listo.")


if __name__ == "__main__":
    main()
