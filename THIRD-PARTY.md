# Third-party notices

GTABridge is MIT-licensed (see [`LICENSE`](LICENSE)). It also uses, derives from or ships
software and data from the projects below. Their notices are reproduced here because the
released packages and the player zip redistribute some of their binaries.

GTABridge is **not affiliated with Rockstar Games or Take-Two Interactive**. It does not
distribute `gta-vc.exe`, game assets, save games or any third-party binary without a compatible
licence. You need your own legitimate copy of **GTA Vice City 1.0 EN** to use it.

## At a glance

| Component | Licence | How it is used |
|---|---|---|
| [plugin-sdk](https://github.com/DK22Pac/plugin-sdk) | zlib | Reference for class layouts, offsets and game functions |
| [EasyHook](https://github.com/EasyHook/EasyHook) | MIT | Native API hooking; `EasyHook*.dll` is redistributed |
| [.NET runtime packages](https://github.com/dotnet/runtime) | MIT | `System.Buffers`, `System.Collections.Immutable`, `System.Memory`, `System.Numerics.Vectors`, `System.Runtime.CompilerServices.Unsafe`; redistributed |
| [Sanny Builder library](https://github.com/sannybuilder/library) | No licence declared | Opcode names, argument types and enum values (factual data only) |
| [CLEO Redux](https://github.com/cleolibrary/CLEO-Redux) | Freeware, all rights reserved | **Not bundled.** Credits and documentation references only |
| Original GTASDK.NET | MIT | Code and history inherited by GTABridge |

## plugin-sdk â€” zlib licence

Copyright (c) 2013-2014 Dmitry K.  
Copyright (c) 2013-2014 fastman92  
Copyright (c) 2014 LINK/2012 &lt;dma_2012@hotmail.com&gt;

This software is provided 'as-is', without any express or implied warranty. In no event will the
authors be held liable for any damages arising from the use of this software.

Permission is granted to anyone to use this software for any purpose, including commercial
applications, and to alter it and redistribute it freely, subject to the following restrictions:

1. The origin of this software must not be misrepresented; you must not claim that you wrote the
   original software. If you use this software in a product, an acknowledgment in the product
   documentation would be appreciated but is not required.
2. Altered source versions must be plainly marked as such, and must not be misrepresented as
   being the original software.
3. This notice may not be removed or altered from any source distribution.

## EasyHook â€” MIT licence

Copyright (c) 2009 Christoph Husse  
Copyright (c) 2012 Justin Stenning

## .NET runtime packages â€” MIT licence

Copyright (c) .NET Foundation and Contributors

The following assemblies are redistributed with the runtime and with the `GTABridge.VC` package:

- `System.Buffers.dll`
- `System.Collections.Immutable.dll`
- `System.Memory.dll`
- `System.Numerics.Vectors.dll`
- `System.Runtime.CompilerServices.Unsafe.dll`

## MIT licence text (EasyHook and .NET runtime packages)

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and
associated documentation files (the "Software"), to deal in the Software without restriction,
including without limitation the rights to use, copy, modify, merge, publish, distribute,
sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or
substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING
BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

## Sanny Builder library â€” factual data

The generated command catalogue (`GTABridge/Gameplay/Generated`, `docs/comandos-vc.md`,
`docs/catalogos-vc.md`, `docs/coverage.json`) is built from the opcode list published in
[sannybuilder/library](https://github.com/sannybuilder/library) at the pinned commit recorded in
`tools/CommandGen/Sources.cs`. Only factual identifiers are kept: opcode, command name, class,
member, argument types and enum values. Descriptions, examples and GXT text are **not** copied.

The repository does not declare a licence. Sanny Builder and its library are the work of the
Sanny Builder contributors; this project acknowledges them and will adjust the data or its
attribution if the maintainers request it.

## Game data

Model names and IDs come from the `.ide` files, zone keys from `info.zon`, and GXT keys from
`american.gxt` of the user's own GTA Vice City installation. Only short identifiers are stored
(model names, 7-character zone and GXT keys); no game text, textures, audio, models or other
assets are included. Grand Theft Auto and Vice City are trademarks of Take-Two Interactive
Software, Inc. All game assets remain the property of their respective owners.

## CLEO Redux

CLEO Redux is **not** bundled, linked or required. It is mentioned in the documentation for
migration and compatibility guidance. Its freeware licence is available at
[cleolibrary/CLEO-Redux](https://github.com/cleolibrary/CLEO-Redux/blob/master/LICENSE.txt).

## Original GTASDK.NET

GTABridge is the continuation of [EightyVice/GTASDKNET](https://github.com/EightyVice/GTASDKNET),
MIT-licensed, started in 2020 by Zeyad A. and with contributions from uwx. The original MIT
notice is preserved in [`LICENSE`](LICENSE).
