"""
Mapa del Nivel 2: salto en la pared y deslizamiento.

Diseño:
 - El camino principal se completa con salto normal (piso + plataformas de a 2-3).
 - Las CHIMENEAS (dos paredes enfrentadas a 3 de distancia) son atajos con
   monedas: para subir hay que rebotar entre las paredes con el salto en pared.
 - Los tramos largos y lisos son para deslizarse (C) y juntar las monedas del piso.

Símbolos: '#' bloque   '^' pincho   'o' moneda   'C' checkpoint   'G' meta   'P' inicio
"""

SECCIONES = [
    # 1) Piso liso para deslizarse y juntar monedas
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "      oo     oo     ",
        " P                  ",
        "####################",
    ],
    # 2) Chimenea: dos paredes enfrentadas con monedas arriba
    [
        "                    ",
        "                    ",
        "                    ",
        "     #   #          ",
        "     #   # oooo     ",
        "     #   #######    ",
        "     #   #          ",
        "     #   #          ",
        "     #   #          ",
        "                    ",
        "                    ",
        "####################",
    ],
    # 3) Túnel bajo: hay que deslizarse con C para pasar
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "     ##########     ",
        "   oooooooooooo     ",
        "####################",
    ],
    # 4) Segunda chimenea y la meta
    [
        "                    ",
        "                    ",
        "                    ",
        "     #   #          ",
        "     #   # oooo     ",
        "     #   #######    ",
        "     #   #          ",
        "     #   #          ",
        "     #   #          ",
        "                    ",
        "            ooo   G ",
        "####################",
    ],
]


def construir(secs):
    ancho = len(secs) * 20
    mapa = [[" "] * ancho for _ in range(12)]
    for s, sec in enumerate(secs):
        for r, fila in enumerate(sec):
            for c, ch in enumerate(fila):
                mapa[r][s * 20 + c] = ch
    return mapa, ancho


def validar(secs):
    mapa, ancho = construir(secs)
    problemas = []

    def solido(c, y):
        r = 11 - y
        return 0 <= r < 12 and 0 <= c < ancho and mapa[r][c] in "#^"

    def superficie(c, y):
        return solido(c, y - 1) and not solido(c, y)

    # huecos de piso
    c = 0
    while c < ancho:
        if solido(c, 0):
            c += 1
            continue
        ini = c
        while c < ancho and not solido(c, 0):
            c += 1
        if c - ini > 4:
            problemas.append("hueco de %d en x=%d" % (c - ini, ini))

    # P, C, G con piso debajo
    for r in range(12):
        for c in range(ancho):
            if mapa[r][c] in "PCG" and not solido(c, 11 - r - 1):
                problemas.append("%s sin piso en x=%d" % (mapa[r][c], c))

    # alcanzabilidad con salto normal
    superficies = [(c, y) for c in range(ancho) for y in range(1, 12) if superficie(c, y)]
    alcanzables = set((c, y) for (c, y) in superficies if y == 1)
    cola = list(alcanzables)

    while cola:
        c1, y1 = cola.pop()
        for c2, y2 in superficies:
            if (c2, y2) in alcanzables or abs(c2 - c1) > 4 or y2 - y1 > 3:
                continue
            alcanzables.add((c2, y2))
            cola.append((c2, y2))

    for (c, y) in superficies:
        if (c, y) not in alcanzables:
            problemas.append("(informativo) plataforma x=%d y=%d solo con salto en pared" % (c, y))

    # monedas: cerca de una superficie alcanzable
    for r in range(12):
        for c in range(ancho):
            if mapa[r][c] != "o":
                continue
            y = 11 - r
            ok = any(abs(c2 - c) <= 3 and 0 <= y - y2 <= 3 for (c2, y2) in alcanzables)
            if not ok:
                problemas.append("(informativo) moneda x=%d y=%d sobre plataforma con pared" % (c, y))

    # ¿hay paredes para el salto en pared?
    chimeneas = 0
    for c in range(ancho - 4):
        alto = sum(1 for y in range(1, 10) if solido(c, y) and solido(c + 4, y))
        if alto >= 4:
            chimeneas += 1
    print("ancho:", ancho,
          "| monedas:", sum(f.count("o") for s in secs for f in s),
          "| columnas con chimenea:", chimeneas,
          "| superficies:", len(superficies), "| con salto normal:", len(alcanzables))
    return problemas


if __name__ == "__main__":
    for p in validar(SECCIONES):
        print("  -", p)
