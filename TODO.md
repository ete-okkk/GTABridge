# TODO — cabos sueltos

> Lista corta de cosas detectadas en partida que no bloquean el build. Cada entrada lleva la
> evidencia (log/minidump), las hipótesis y el siguiente paso concreto. Al cerrar una, se borra
> de aquí y se actualiza `docs/gameplay-implementacion.md`.

## Abierto

- Nada pendiente del lote de vehículos especiales: se cerró en partida el 2026-12-03 con la demo
  0.5.3, incluido el barco (§5.26 y §6.9 de `docs/gameplay-implementacion.md`).

## Notas

- La demo 0.4.6 deja la cabina encendida 4 s y espera a la mitad silenciosa antes de `TurnOn`;
  desde que se pulsa **B** hasta que suena pueden pasar hasta ~1,9 s. Cada lote tarda ~10 s.
- El garaje de la demo se crea en `(-1600, 1600, 20)`, fuera del mapa y sin puerta física: es
  invisible a propósito; se valida por las consultas `IsOpen`/`IsClosed`, no yendo a mirarlo.
- Pendientes sin entrada propia todavía: las clases que faltan (`Pad`, `CarGenerator`,
  `Cutscene`, `ObjectPath`).
