# TODO — cabos sueltos

> Lista corta de cosas detectadas en partida que no bloquean el build. Cada entrada lleva la
> evidencia (log/minidump), las hipótesis y el siguiente paso concreto. Al cerrar una, se borra
> de aquí y se actualiza `docs/gameplay-implementacion.md`.

## Abierto

Nada abierto. El timbre de la cabina se cerró el 2026-12-03: era la fase de 1880 ms de
`CPhoneInfo::Update`, no la reutilización del handle. La demo 0.4.6 alinea el encendido con la
mitad silenciosa y el lote **B** quedó `Verified` (ver `docs/gameplay-implementacion.md` §5.22
y §6.8).

## Notas

- La demo 0.4.6 deja la cabina encendida 4 s y espera a la mitad silenciosa antes de `TurnOn`;
  desde que se pulsa **B** hasta que suena pueden pasar hasta ~1,9 s. Cada lote tarda ~10 s.
- El garaje de la demo se crea en `(-1600, 1600, 20)`, fuera del mapa y sin puerta física: es
  invisible a propósito; se valida por las consultas `IsOpen`/`IsClosed`, no yendo a mirarlo.
- Pendientes de una pasada específica, sin entrada propia todavía: vehículos especiales
  (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`) y clases que faltan (`Pad`, `CarGenerator`, `Cutscene`,
  `ObjectPath`).
