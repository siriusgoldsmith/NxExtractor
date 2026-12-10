# NX Extractor

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/icon-dark.png">
    <img src="docs/icon.png" alt="NX Extractor icon" width="96">
  </picture>
</p>

A simple Windows tool to extract and convert Nintendo Switch game dumps — no command line, no emulator required.

*Español más abajo.*

<p align="center">
  <img src="docs/screenshot.png" alt="NX Extractor screenshot" width="560">
</p>

## Features

**Extract**
- ExeFS, RomFS (with the update applied on top of the base game), DLC RomFS
- `control.nacp` plus icons, and an `info.txt` with the title name and version
- Input: NSP, NSZ, XCI, XCZ
- **Switch 2 `.nup` packages** (already decrypted, no keys needed): ExeFS and RomFS, with updates in the package applied on top of the base

**Convert**
- XCI / XCZ → NSP
- NSZ → NSP
- NSP / XCI → NSZ (zstd level 1–22)
- Extracted Switch 2 game folder → `.nup` (`exefs/` + `romfs/`, or `base/` + `updates/<version>/` + `dlc/<id>/<version>/`), readable by Lichii / Eglantine
- Folder or .nup → .nx ([NXFormat](https://github.com/fab918/nxformat): deduplicated, faster to read, verified after packing), and .nx → .nup. .nx files can also be extracted in the Extract tab
- Batch conversion, drag & drop

**Firmware patch** (run newer games on older firmware)
- Re-encrypts NCA keys for an older key generation, converts titlekey crypto to standard crypto (no ticket needed) and lowers the cnmt RequiredSystemVersion
- Unlike most tools, the content IDs and hashes in the cnmt are updated too, so the output NSP stays consistent
- Input: NSP, NSZ, XCI, XCZ → output NSP. Needs sigpatches; games that use newer system features may still crash

> [!WARNING]
> The firmware patch has only been tested on an emulator (Eglantine, with an older firmware and keys limited to that firmware), not on a real console. If something goes wrong, please report it as a bug in [Issues](../../issues).

**Other**
- Single self-contained `.exe` (no .NET install needed)
- Interface in English, Español, Français, 日本語 and Deutsch

## Usage

1. Download `NxExtractor.exe` from [Releases](../../releases).
2. Provide your own `prod.keys` (and optionally `title.keys`), dumped from your own console.
   If you put them next to the exe or in `%USERPROFILE%\.switch`, they are picked up automatically.
3. **Extract** tab: choose the base game, update and DLC, pick what to extract and click *Extract*.
4. **Convert** tab: add files, choose *to NSP* or *to NSZ* and click *Convert*.

Output layout:

```
<output>/<TitleID>/
  exefs/
  romfs/
  control.nacp
  control/
  info.txt
  dlc/<DLC TitleID>/romfs/
```

## Notes

- This tool does **not** include any keys or game content. Use it only with games you own.
- An update without its base game can only give the ExeFS (the update RomFS is a patch).
- NSP → XCI is not supported.
- NUP files can be extracted, and extracted folders can be packed back into a NUP, but NUP cannot be converted to NSP/NSZ.

## Building

Requires the .NET 8 SDK.

### Windows

```
dotnet publish -c Release -o dist
```

The output is a single `NxExtractor.exe` in `dist/`.

### macOS

From a Mac, this publishes a self-contained `NxExtractor.app` for Apple Silicon (arm64):

```
dotnet publish macos/NxExtractor.Mac.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist/macos
```

Open `dist/macos/NxExtractor.app`. For an Intel Mac, use `-r osx-x64` instead of `-r osx-arm64`.

The bundle is ad-hoc signed. If macOS blocks a copy that came from another machine, right-click the app and choose Open. `prod.keys` and `title.keys` are picked up next to the `.app` or from `~/.switch`. Output folders default to `~/NxExtractor/`.

### Linux (AppImage)

On x86_64 Linux, with the .NET 8 SDK and [appimagetool](https://github.com/AppImage/appimagetool) installed:

```
linux/build-appimage.sh
```

The output is `dist/NxExtractor-x86_64.AppImage`. `prod.keys` and `title.keys` are picked up next to the AppImage or from `~/.switch`. Output folders default to `~/NxExtractor/`.

## Credits

Built on [LibHac](https://github.com/Thealexbarney/LibHac) and [ZstdSharp](https://github.com/oleg-st/ZstdSharp). The firmware patch follows the algorithm of [NSC_Builder](https://github.com/julesontheroad/NSC_Builder) (MIT). The NUP format follows the reader in [Lichii](https://github.com/zortos293/Lichii/tree/nx2) / [Eglantine](https://github.com/Eglantine-Community/Eglantine). .nx support uses the official [nxformat](https://github.com/fab918/nxformat) library (MIT): `nxformat.dll` on Windows, `libnxformat.dylib` on macOS and `libnxformat.so` on Linux, bundled inside the app.

---

## Español

Herramienta para Windows que extrae y convierte dumps de juegos de Nintendo Switch, sin línea de comandos ni emulador.

- **Extraer:** ExeFS, RomFS (con el update aplicado), RomFS de DLC y `control.nacp` con iconos, desde NSP, NSZ, XCI o XCZ. También ExeFS y RomFS de paquetes `.nup` de Switch 2 (ya descifrados, sin claves).
- **Convertir:** XCI/XCZ → NSP, NSZ → NSP, NSP/XCI → NSZ, por lotes. Y carpetas de juegos de Switch 2 extraídos → `.nup`, y carpeta / `.nup` ↔ `.nx` (NXFormat).
- **Firmware:** parchea juegos (NSP/NSZ/XCI) para que corran en firmware más viejo: re-cifra las claves para una generación anterior, quita el cifrado por titlekey y baja el RequiredSystemVersion. Necesita sigpatches. Solo probado en emulador; si algo falla, repórtalo en Issues.
- Un solo `.exe`, sin instalar nada. Interfaz en 5 idiomas.

Las claves (`prod.keys` y `title.keys`) las pones tú, sacadas de tu propia consola. La herramienta no incluye claves ni juegos.
