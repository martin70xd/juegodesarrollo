"""
Mapa del Nivel 1 (8 secciones de 20 x 12).

Física medida del juego: el jugador salta ~3,8 de alto y ~5,8 de largo caminando.
Un bloque en la fila y ocupa [y, y+1]: pararse encima deja los pies en y+1.
Coordenadas: columna 0..159, fila r -> y = 11 - r (r = 11 es el piso).

Símbolos: '#' bloque   '^' pincho   'o' moneda   'C' checkpoint   'G' meta   'P' inicio
"""

SECCIONES = [
    # 1) Aprender a moverse: piso liso, monedas en arco
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "         ooo        ",
        "    oo              ",
        " P                  ",
        "####################",
    ],
    # 2) Primer hueco (3 de ancho) con monedas encima
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "     ooo            ",
        "   oo               ",
        "                    ",
        "####   #############",
    ],
    # 3) Escalera hacia arriba, checkpoint al pie y monedas en la cima
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "            ooo     ",
        "          ######### ",
        "        ###         ",
        "      ###           ",
        " C  ###             ",
        "####################",
    ],
    # 4) Bajada con pinchos y plataforma sobre el hueco
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "        oooo        ",
        "        #####       ",
        "   oo          oo   ",
        "   ^^          ^^   ",
        "#########    #######",
    ],
    # 5) Cruce de dos huecos anchos con monedas en el aire
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "     oo           oo",
        "                    ",
        "                    ",
        "####    ####    ####",
    ],
    # 6) Campo de pinchos y plataforma con monedas
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "            oooo    ",
        "            ####    ",
        "      oooo          ",
        "     ^^^^           ",
        "####################",
    ],
    # 7) Subida final en escalera con checkpoint
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                ooo ",
        "                ####",
        "             ###    ",
        "          ###       ",
        "       ###          ",
        " C  ###             ",
        "####################",
    ],
    # 8) Llegada: bajada, monedas y la meta
    [
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "                    ",
        "####                ",
        "    ###             ",
        "       ###          ",
        "          ###       ",
        "             ooo  G ",
        "####################",
    ],
]

ALCANCE_ALTO = 3      # bloques que puede subir de un salto
ALCANCE_LARGO = 4     # columnas de separación máxima entre plataformas


def construir(secs):
    ancho = len(secs) * 20
    mapa = [[" "] * ancho for _ in range(12)]
    for s, sec in enumerate(secs):
        assert len(sec) == 12, "la sección %d tiene %d filas" % (s + 1, len(sec))
        for r, fila in enumerate(sec):
            assert len(fila) == 20, "sección %d fila %d mide %d caracteres" % (s + 1, r, len(fila))
            for c, ch in enumerate(fila):
                mapa[r][s * 20 + c] = ch
    return mapa, ancho


def validar(secs):
    mapa, ancho = construir(secs)
    problemas = []

    def solido(c, y):
        r = 11 - y
        return 0 <= r < 12 and mapa[r][c] in "#^"

    def superficie(c, y_pies):
        """Altura a la que se paran los pies: bloque justo debajo y aire arriba."""
        return solido(c, y_pies - 1) and not solido(c, y_pies)

    # 1) huecos de piso
    c = 0
    while c < ancho:
        if solido(c, 0):
            c += 1
            continue
        ini = c
        while c < ancho and not solido(c, 0):
            c += 1
        if c - ini > 4:
            problemas.append("hueco de %d en x=%d (máximo 4)" % (c - ini, ini))

    # 2) P, C y G con piso justo debajo
    for r in range(12):
        for c in range(ancho):
            if mapa[r][c] in "PCG" and not solido(c, 11 - r - 1):
                problemas.append("%s en x=%d y=%d sin piso debajo" % (mapa[r][c], c, 11 - r))

    # 3) pinchos con piso debajo
    for r in range(12):
        for c in range(ancho):
            if mapa[r][c] == "^" and not solido(c, 11 - r - 1):
                problemas.append("pincho flotante en x=%d y=%d" % (c, 11 - r))

    # 4) alcanzabilidad de superficies desde el piso (recorrido en anchura)
    superficies = [(c, y) for c in range(ancho) for y in range(1, 12) if superficie(c, y)]
    alcanzables = set()
    cola = [(c, y) for (c, y) in superficies if y == 1]

    for n in cola:
        alcanzables.add(n)

    while cola:
        c1, y1 = cola.pop()
        for c2, y2 in superficies:
            if (c2, y2) in alcanzables:
                continue
            if abs(c2 - c1) > ALCANCE_LARGO:
                continue
            if y2 - y1 > ALCANCE_ALTO:
                continue
            alcanzables.add((c2, y2))
            cola.append((c2, y2))

    for (c, y) in superficies:
        if (c, y) not in alcanzables:
            problemas.append("plataforma inalcanzable en x=%d y=%d" % (c, y))

    # 5) monedas cerca de una superficie alcanzable
    for r in range(12):
        for c in range(ancho):
            if mapa[r][c] != "o":
                continue
            y = 11 - r
            ok = any(abs(c2 - c) <= 3 and 0 <= y - y2 <= 3 for (c2, y2) in alcanzables)
            if not ok:
                problemas.append("moneda inalcanzable en x=%d y=%d" % (c, y))

    # 6) una sola meta, al final del nivel
    gx = [c for r in range(12) for c in range(ancho) if mapa[r][c] == "G"]
    if len(gx) != 1:
        problemas.append("hay %d metas (debe haber 1)" % len(gx))
    elif gx[0] < ancho - 25:
        problemas.append("la meta está muy atrás (x=%d)" % gx[0])

    print("ancho:", ancho, "| monedas:", sum(f.count("o") for s in secs for f in s),
          "| pinchos:", sum(f.count("^") for s in secs for f in s),
          "| checkpoints:", sum(f.count("C") for s in secs for f in s),
          "| superficies:", len(superficies), "| alcanzables:", len(alcanzables))
    return problemas


if __name__ == "__main__":
    problemas = validar(SECCIONES)
    if problemas:
        print("\nPROBLEMAS:")
        for p in problemas:
            print("  -", p)
    else:
        print("\nmapa OK")
