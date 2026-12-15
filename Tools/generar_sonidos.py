"""
Genera el sonido de deslizamiento (frisa contra el piso).

Uso:  py Tools/generar_sonidos.py

Escribe: Assets/Resources/Sonidos/Deslizamiento.wav
Se puede regenerar o reemplazar por otro .wav con el mismo nombre.
"""

import math
import os
import random
import wave

SR = 44100
DESTINO = os.path.join("Assets", "Resources", "Sonidos")
ARCHIVO = "Deslizamiento.wav"


def generar_frisa(duracion=0.55, semilla=5):
    """Ruido filtrado con el corte cerrándose + textura de fricción + un golpe grave."""
    random.seed(semilla)

    n = int(duracion * SR)
    salida = [0.0] * n

    lp = 0.0      # paso bajo (la frisa se va apagando)
    cuerpo = 0.0  # paso bajo grave (peso del cuerpo)

    for i in range(n):
        t = i / SR
        avance = t / duracion

        ruido = random.uniform(-1.0, 1.0)

        # El filtro se cierra con el tiempo: empieza brillante y termina opaco.
        corte = 0.55 - 0.42 * avance
        lp += corte * (ruido - lp)

        # Textura: pequeña modulación para que no suene a soplido constante.
        textura = 0.72 + 0.28 * math.sin(2.0 * math.pi * 27.0 * t)

        # Envolvente: ataque corto y caída suave.
        env = min(1.0, t / 0.018) * math.exp(-t / 0.22)

        # Golpe grave del cuerpo al tirarse (solo al principio).
        cuerpo += 0.06 * (ruido - cuerpo)
        grave = math.sin(2.0 * math.pi * 82.0 * t) * math.exp(-t / 0.05) * 0.5

        salida[i] = lp * textura * env + (cuerpo * 1.6 + grave) * math.exp(-t / 0.12)

    return salida


def guardar(muestras, ruta, pico_objetivo=0.68):
    pico = max(1e-9, max(abs(v) for v in muestras))
    escala = pico_objetivo / pico

    datos = bytearray()
    for v in muestras:
        s = int(max(-1.0, min(1.0, v * escala)) * 32767)
        datos += s.to_bytes(2, "little", signed=True)

    with wave.open(ruta, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(bytes(datos))

    print("  %-24s %.2fs  %.0f KB" % (os.path.basename(ruta), len(muestras) / float(SR),
                                      os.path.getsize(ruta) / 1024.0))


def main():
    os.makedirs(DESTINO, exist_ok=True)
    print("Generando sonidos en", DESTINO)
    guardar(generar_frisa(), os.path.join(DESTINO, ARCHIVO))
    print("Listo.")


if __name__ == "__main__":
    main()
