#!/usr/bin/env python3
"""
Prüft, ob die nativen 64-Bit-Bibliotheken (arm64-v8a, x86_64) in .aab/.apk auf 16 KB ausgerichtet sind.
Google Play lehnt sonst ab: „Deine App unterstützt keine Speicherseiten mit 16 KB“.

    python3 tools/check_16k.py <datei.aab|datei.apk> [...]

Geprüft wird die Ausrichtung der LOAD-Segmente jeder .so (wie llvm-readelf -l). Endet mit Fehler, wenn eine
Bibliothek kleiner als 16 KB ausgerichtet ist. 32-Bit-ABIs (armeabi-v7a) sind von der Vorgabe ausgenommen.
"""
import struct
import sys
import zipfile

PAGE = 16384
ABIS = ("arm64-v8a", "x86_64")


def min_load_alignment(data: bytes) -> int | None:
    if data[:4] != b"\x7fELF" or data[4] != 2:  # nur 64-Bit-ELF
        return None
    phoff, = struct.unpack_from("<Q", data, 0x20)
    entsize, count = struct.unpack_from("<HH", data, 0x36)
    aligns = []
    for i in range(count):
        offset = phoff + i * entsize
        p_type, = struct.unpack_from("<I", data, offset)
        if p_type == 1:  # PT_LOAD
            aligns.append(struct.unpack_from("<Q", data, offset + 48)[0])
    return min(aligns) if aligns else None


def main(paths: list[str]) -> int:
    if not paths:
        print(__doc__.strip(), file=sys.stderr)
        return 2
    status = 0
    for path in paths:
        bad, checked = [], 0
        with zipfile.ZipFile(path) as archive:
            for name in archive.namelist():
                parts = name.split("/")
                if not name.endswith(".so") or "lib" not in parts:
                    continue
                abi = parts[parts.index("lib") + 1]
                if abi not in ABIS:
                    continue
                align = min_load_alignment(archive.read(name))
                if align is None:
                    continue
                checked += 1
                if align < PAGE:
                    bad.append(f"{abi}/{parts[-1]} ({align // 1024} KB)")
        if bad:
            status = 1
            for entry in bad:
                print(f"::error::{path}: {entry} ist nicht auf 16 KB ausgerichtet")
        else:
            print(f"{path}: {checked} Bibliotheken auf 16 KB ausgerichtet")
    return status


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
