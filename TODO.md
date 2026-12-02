# TODO — cabos sueltos

> Lista corta de cosas detectadas en partida que no bloquean el build. Cada entrada lleva la
> evidencia (log/minidump), las hipótesis y el siguiente paso concreto. Al cerrar una, se borra
> de aquí y se actualiza `docs/gameplay-implementacion.md`.

## Abierto

### 1. La misma cabina solo suena la primera vez (demo 0.4.3)

- **Estado:** abierto (2026-12-02, tras la pasada del lote **B**).
- **Qué se ve:** `Phone.Grab` reutiliza `Phone(0)` correctamente (el log muestra la misma cabina
  en las cinco pulsaciones) y cada pulsación llama a `TurnOn`/`TurnOff`, pero **solo la primera
  se oye**. Las siguientes ponen el estado 9 y se apagan sin sonido.
- **Evidencia:** `GTASDK.NET\logs\gtasdk-2026-12-02_195418.log` (demo 0.4.3):
  activaciones a las 19:55:16, 19:55:30, 19:55:45, 19:55:57 y 19:56:08; todas `Phone(0)`,
  todas seguidas de `apagado`; sin AV ni excepciones. El usuario confirma que solo sonó la
  primera. En la misma pasada el garaje ya dio `open=True closed=True`.
- **Hipótesis (por orden):**
  1. El jugador está a menos de 1 m y mirando la cabina, así que `CPhoneInfo::Update` arranca la
     animación de descolgar (`bPickingUpPhone`, `pCallBackPed`, `PED_MAKE_CALL`). En la rama de
     `PHONE_STATE_9`, si `bPickingUpPhone` está activo se fuerza `scratchTheCabinet = false` y no
     se reproduce `SCRIPT_SOUND_PAYPHONE_RINGING`. `TURN_PHONE_OFF` no resetea esos globales.
  2. `m_visibleToCam` a `false`: el sonido solo se emite con la cámara a menos de 60 m del
     `m_vecPos` de la cabina.
  3. Cadencia del timbre: el sonido se dispara en el flanco de `(now / 1880) % 2 == 1`; la demo
     deja el estado 9 solo 1,2 s, así que algunas pulsaciones pueden caer en la mitad silenciosa.
- **Siguiente paso:** instrumentar sin tocar la API (volcar en el log `m_nState`,
  `m_visibleToCam`, `bPickingUpPhone` y `pCallBackPed` en cada `TurnOn`/`TurnOff`) y repetir la
  prueba:
  1. de espaldas a la cabina;
  2. a ~2 m (fuera del radio de descolgar, que es 1 m);
  3. dejando la cabina encendida 3 s.
  Según el resultado: resetear el estado de descolgado antes de `TurnOn` (valorar
  `PhonePutDownCB`) o documentar que una cabina no se puede re-armar mientras el jugador la está
  descolgando.
- **No tocar:** la reserva de la cabina (`GRAB_PHONE`) y el fix de §5.20 son correctos; el
  problema es solo la re-activación audible.

### 2. Cerrar el lote B como `Verified`

- **Estado:** bloqueado por el punto 1 (el resto ya pasó en partida).
- **Hecho (0.4.2/0.4.3):** `Gang` (9 slots leídos y cubano reescrito), `Txd` (`intro` cargado y
  retirado), `Phone` (reserva, `TurnOn`/`TurnOff` sin AV), `Garage` (tipo 19, 4 s,
  `open=True closed=True`) y `Restart` (override aplicado y cancelado).
- **Siguiente paso:** cuando el punto 1 esté resuelto, una última pasada de **B** y mover
  `Gang`/`Garage`/`Restart`/`Phone`/`Txd` a `Verified` en `docs/gameplay-implementacion.md` §2 y
  en `docs/plan-gameplay-api.md`.

## Notas

- La demo 0.4.4 añade `garaje open=... closed=...` al mensaje en pantalla y ya está desplegada.
- El garaje de la demo se crea en `(-1600, 1600, 20)`, fuera del mapa y sin puerta física: es
  invisible a propósito; se valida por las consultas `IsOpen`/`IsClosed`, no yendo a mirarlo.
- Pendientes de una pasada específica, sin entrada propia todavía: vehículos especiales
  (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`) y clases que faltan (`Pad`, `CarGenerator`, `Cutscene`,
  `ObjectPath`).
