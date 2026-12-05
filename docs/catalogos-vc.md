# Catalogos de Vice City 1.0 EN

> Generado por `tools/CommandGen`. **No editar a mano.**

## Enums

Los enums que ya existen en el SDK se reutilizan y solo se amplian con alias:
`PedType`, `Weather`, `PickupType`, `GarageType`, `BlipColor`, `BlipDisplay`,
`DayOrNight`, `GangId`. El resto se genera en `GTABridge.Gameplay`.

| Enum | Miembros | Ejemplos |
|---|---:|---|
| `AnimGroup` | 61 | Man, Van, Coach, Bikes, Bikev |
| `AnnouncementTrack` | 2 | BridgeClosed, BridgeOpen |
| `Bone` | 22 | Root, Pelvis, Spine, Spine1, Neck |
| `Button` | 20 | LeftStickX, LeftStickY, RightStickX, RightStickY, LeftShoulder1 |
| `CameraMode` | 47 | None, TopDown, GTAClassic, BehindCar, FollowPed |
| `CarDoor` | 6 | Hood, Trunk, LeftFrontDoor, RightFrontDoor, LeftRearDoor |
| `CarLock` | 8 | NotUsed, Unlocked, Locked, LockoutPlayerOnly, LockedPlayerInside |
| `CarMission` | 27 | None, Cruise, RamPlayerFaraway, RamPlayerClose, BlockPlayerFaraway |
| `Clothing` | 13 | Street, Soiree, Coveralls, CountryClub, Havana |
| `CoronaType` | 9 | Star, Normal, Moon, Reflect, Headlight |
| `CounterDisplay` | 2 | Number, Bar |
| `DrivingMode` | 5 | StopForCars, SlowDownForCars, AvoidCars, PloughThrough, StopForCarsIgnoreLights |
| `EntityStatus` | 12 | Player, PlayerPlaybackFromBuffer, Simple, Physics, Abandoned |
| `ExplosionType` | 12 | Grenade, Molotov, Rocket, Car, CarQuick |
| `Facing` | 4 | Forward, Left, Back, Right |
| `Fade` | 3 | Out, In, None |
| `FlareType` | 3 | None, Sun, Headlights |
| `FollowRoute` | 4 | Invalid, Once, BackForward, Loop |
| `TextFont` | 4 | Bank, Standard, Heading, Japanese |
| `HudObject` | 3 | Armor, Health, Radar |
| `Interior` | 19 | MainMap, Hotel, Mansion, Bank, Mall |
| `KeyCode` | 193 | LeftButton, RightButton, Cancel, MiddleButton, CustomButton1 |
| `MissionAudioSlot` | 2 | Slot1, Slot2 |
| `ObjBuyIceCreamStatus` | 2 | Failed, Success |
| `PadId` | 2 | Pad1, Pad2 |
| `ParticleObject` | 22 | PavementSteam, PavementSteamSlowmotion, WallSteam, WallSteamSlowmotion, DarkSmoke |
| `PedStat` | 40 | Player, Cop, Medic, Fire, Gang1 |
| `PlayerMood` | 4 | Calm, PissedOff, Angry, Wisecracking |
| `Property` | 15 | Malibu, Printworks, FilmStudio, IceCream, CarShowroom |
| `RadarSprite` | 40 | None, Centre, MapHere, North, Avery |
| `RadioChannel` | 12 | Wildstyle, FlashFM, KChat, Fever, VRock |
| `ScriptSound` | 70 | SoundBankAlarmLoop, SoundPartMissionComplete, SoundPoliceCellDoorSlidingLoop, SoundPoliceCellDoorClunk, SoundGarageDoorSlidingLoop |
| `ScrollbarMessage` | 3 | Hotring, Bloodring, Dirtring |
| `SeatId` | 9 | FrontRight, RearLeft, RearRight, Passenger4, Passenger5 |
| `SetPieceType` | 8 | None, TwoCopCarsInAlley, CarBlockingPlayerFromSide, CarRammingPlayerFromSide, CreateCopperOnFoot |
| `ShadowTextureType` | 9 | None, Car, Ped, Explosion, Heli |
| `StuntType` | 9 | NoStunt, Insane, PerfectInsane, DoubleInsane, PerfectDoubleInsane |
| `SwitchType` | 3 | None, Interpolation, JumpCut |
| `TempAction` | 11 | None, Wait, Reverse, HandbrakeTurnLeft, HandbrakeTurnRight |
| `TextStyle` | 6 | Middle, BottomRight, GreenBottomRight, MiddleSmaller, MiddleSmallerHigher |
| `TimerDirection` | 2 | Up, Down |
| `WaitState` | 36 | False, TrafficLights, CrossRoad, CrossRoadLook, LookPed |
| `WanderDirection` | 8 | North, NorthEast, East, SouthEast, South |
| `WeaponSlot` | 10 | Slot1, Slot2, Slot3, Slot4, Slot5 |
| `WeaponType` | 48 | Unarmed, BrassKnuckles, Screwdriver, GolfClub, NightStick |
| `WheelId` | 7 | FrontLeft, RearLeft, FrontRight, RearRight, Any |

## Armas

`WeaponModel` resuelve el objeto visual del arma. `WeaponType` es el tipo que
lleva el ped; son dominios distintos.

| Propiedad | Modelo .ide |
|---|---|
| `WeaponModel.Bat` | `bat` |
| `WeaponModel.Bomb` | `bomb` |
| `WeaponModel.Brassknuckle` | `brassknuckle` |
| `WeaponModel.Buddyshot` | `buddyshot` |
| `WeaponModel.Camera` | `camera` |
| `WeaponModel.Cellphone` | `cellphone` |
| `WeaponModel.Chnsaw` | `chnsaw` |
| `WeaponModel.Chromegun` | `chromegun` |
| `WeaponModel.Cleaver` | `cleaver` |
| `WeaponModel.Colt45` | `colt45` |
| `WeaponModel.Fingers` | `fingers` |
| `WeaponModel.Flame` | `flame` |
| `WeaponModel.Golfclub` | `golfclub` |
| `WeaponModel.Grenade` | `grenade` |
| `WeaponModel.Hammer` | `hammer` |
| `WeaponModel.Ingramsl` | `ingramsl` |
| `WeaponModel.Katana` | `katana` |
| `WeaponModel.Knifecur` | `knifecur` |
| `WeaponModel.Laser` | `laser` |
| `WeaponModel.M4` | `m4` |
| `WeaponModel.M60` | `M60` |
| `WeaponModel.Machete` | `machete` |
| `WeaponModel.Minigun` | `minigun` |
| `WeaponModel.Minigun2` | `minigun2` |
| `WeaponModel.Missile` | `missile` |
| `WeaponModel.Molotov` | `molotov` |
| `WeaponModel.Mp5lng` | `mp5lng` |
| `WeaponModel.Nitestick` | `nitestick` |
| `WeaponModel.Python` | `python` |
| `WeaponModel.Rocketla` | `rocketla` |
| `WeaponModel.Ruger` | `ruger` |
| `WeaponModel.Screwdriver` | `screwdriver` |
| `WeaponModel.Shotgspa` | `shotgspa` |
| `WeaponModel.Sniper` | `sniper` |
| `WeaponModel.Teargas` | `teargas` |
| `WeaponModel.Tec9` | `tec9` |
| `WeaponModel.Uzi` | `uzi` |

## Zonas

Hay dos tablas distintas y no son intercambiables. `ZoneKey` envuelve la clave
de 7 caracteres de `info.zon` (la zona informativa que devuelve `Zone.At`). Son 44 zonas.

| Propiedad | Clave |
|---|---|
| `ZoneKey.Airport` | `Airport` |
| `ZoneKey.Armybas` | `Armybas` |
| `ZoneKey.Baggag` | `Baggag` |
| `ZoneKey.Beach1` | `beach1` |
| `ZoneKey.Beach2` | `beach2` |
| `ZoneKey.Beach3` | `Beach3` |
| `ZoneKey.Bikarea` | `Bikarea` |
| `ZoneKey.Boatyrd` | `Boatyrd` |
| `ZoneKey.Busines` | `Busines` |
| `ZoneKey.Caryrd` | `Caryrd` |
| `ZoneKey.Club1` | `Club1` |
| `ZoneKey.Club2` | `Club2` |
| `ZoneKey.Constru` | `Constru` |
| `ZoneKey.Docks` | `Docks` |
| `ZoneKey.Gang1` | `Gang1` |
| `ZoneKey.Gang2` | `Gang2` |
| `ZoneKey.Ghetto1` | `Ghetto1` |
| `ZoneKey.Ghetto2` | `Ghetto2` |
| `ZoneKey.Golf1` | `Golf1` |
| `ZoneKey.Golf2` | `Golf2` |
| `ZoneKey.Iccream` | `Iccream` |
| `ZoneKey.Kaufcab` | `Kaufcab` |
| `ZoneKey.Oceand1` | `OceanD1` |
| `ZoneKey.Oceand2` | `OceanD2` |
| `ZoneKey.Pornstu` | `PornStu` |
| `ZoneKey.Printwk` | `Printwk` |
| `ZoneKey.Rich1` | `Rich1` |
| `ZoneKey.Rich2` | `Rich2` |
| `ZoneKey.Rich3` | `Rich3` |
| `ZoneKey.Shop1` | `Shop1` |
| `ZoneKey.Shop2` | `Shop2` |
| `ZoneKey.Shop3` | `Shop3` |
| `ZoneKey.Shop4` | `Shop4` |
| `ZoneKey.Shop5` | `Shop5` |
| `ZoneKey.Street1` | `Street1` |
| `ZoneKey.Street2` | `Street2` |
| `ZoneKey.Street3` | `street3` |
| `ZoneKey.Street4` | `Street4` |
| `ZoneKey.Street5` | `Street5` |
| `ZoneKey.Street6` | `Street6` |
| `ZoneKey.Terminl` | `Terminl` |
| `ZoneKey.Testt` | `testt` |
| `ZoneKey.Tour1` | `Tour1` |
| `ZoneKey.Tour2` | `Tour2` |

`NavZoneKey` envuelve la etiqueta de `navig.zon`, que es la que buscan los
opcodes de zona (`IS_PLAYER_IN_ZONE`, `IS_CHAR_IN_ZONE`, `SET_ZONE_*`,
`GET_RANDOM_CHAR_IN_ZONE`). La comparacion es byte a byte, asi que la caja importa.
Son 12 zonas:

| Propiedad | Clave |
|---|---|
| `NavZoneKey.APort` | `A_PORT` |
| `NavZoneKey.Beach1` | `BEACH1` |
| `NavZoneKey.Beach2` | `BEACH2` |
| `NavZoneKey.Beach3` | `BEACH3` |
| `NavZoneKey.Docks` | `DOCKS` |
| `NavZoneKey.Dtown` | `DTOWN` |
| `NavZoneKey.Golfc` | `GOLFC` |
| `NavZoneKey.Haiti` | `HAITI` |
| `NavZoneKey.Havana` | `HAVANA` |
| `NavZoneKey.Junky` | `JUNKY` |
| `NavZoneKey.Porni` | `PORNI` |
| `NavZoneKey.Stari` | `STARI` |

## GXT

`GxtKey` contiene las 2449 claves de `TEXT/american.gxt`. Solo se guardan las claves, nunca el texto.
Ejemplos: ACCURA, ADMIRAL, AMBULAN, AMBUL_M, AMMU, AMMUHLP, ANGEL, ANSWER, APACHE, APR, ARMOUR, ASM, ASM1_1, ASM1_2, ASM1_3, ASM1_4, ASM1_B, ASM1_C, ASM3_1, ASM3_10, ASM3_2, ASM3_3, ASM3_4, ASM3_5, ASM3_6.

## Objetos

`ObjectModel` incluye los objetos comunes de `default.ide` y `generic.ide`.
Los objetos de mapa (~4.000) se resuelven con `Model.Find("nombre")`; no se
generan todos para no convertir IntelliSense en una lista inmanejable.
