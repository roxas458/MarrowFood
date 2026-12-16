"""Check package structure, not game compatibility. Standard library only."""
import argparse
import json
import pathlib
import struct
import zipfile

NAMES = ("Apple", "Bread", "Sandwich", "Cheese", "Water", "Juice", "Milk", "Glass", "Mug")

def validate(path):
    with zipfile.ZipFile(path) as z:
        names = [x.filename.replace("\\", "/") for x in z.infolist() if not x.is_dir()]
        if len(set(names)) != len(names):
            raise ValueError("Duplicate archive entry")
        for n in names:
            p = pathlib.PurePosixPath(n)
            if p.is_absolute() or ".." in p.parts or ":" in p.parts[0]:
                raise ValueError("Unsafe archive entry")
        dll = "CodeMod/Mods/MarrowFood.dll"
        prefix = "ContentMod/roxas458.MarrowFood/"
        manifest = prefix + "pallet.json"
        if not {dll, manifest, "INSTALL.md"}.issubset(names):
            raise ValueError("Missing game DLL, pallet.json or installation guide")
        data = z.read(dll)
        if len(data) < 64 or data[:2] != b"MZ":
            raise ValueError("Invalid PE assembly")
        off = struct.unpack_from("<I", data, 60)[0]
        if off + 24 > len(data) or data[off:off+4] != b"PE\x00\x00":
            raise ValueError("Invalid PE signature")
        optional = off + 24
        if optional + 2 > len(data):
            raise ValueError("Missing optional header")
        magic = struct.unpack_from("<H", data, optional)[0]
        base = optional + (96 if magic == 0x10b else 112)
        if magic not in (0x10b, 0x20b) or base + 15*8 > len(data):
            raise ValueError("Missing PE data directories")
        cli_rva, cli_size = struct.unpack_from("<II", data, base + 14*8)
        if not cli_rva or not cli_size:
            raise ValueError("DLL does not advertise CLR metadata")
        obj = json.loads(z.read(manifest))
        if not isinstance(obj, dict):
            raise ValueError("Invalid pallet manifest")
        def strings(value):
            if isinstance(value, dict):
                for v in value.values():
                    yield from strings(v)
            elif isinstance(value, list):
                for v in value:
                    yield from strings(v)
            elif isinstance(value, str):
                yield value
        vals = set(strings(obj))
        missing = [n for n in NAMES if not any(v == n or v.endswith(".Spawnable." + n) for v in vals)]
        if missing:
            raise ValueError("Missing crate references/titles: " + ", ".join(missing))
        bundles = [n for n in names if n.startswith(prefix) and n.endswith(".bundle")]
        if not bundles or any(z.getinfo(n).file_size == 0 for n in bundles):
            raise ValueError("Missing or empty content bundles")
        if any(not (n == dll or n == "INSTALL.md" or n.startswith(prefix)) for n in names):
            raise ValueError("Unexpected archive file")
        if any(n.lower().endswith(".dll") and n != dll for n in names):
            raise ValueError("Unexpected dependency DLL in content")
        broken = z.testzip()
        if broken:
            raise ValueError("ZIP checksum failure: " + broken)
        print(f"Package structure OK: {len(bundles)} bundle(s), nine crate identifiers, managed PE header")
        print("Android target, shader variants and runtime behavior require Unity/device validation.")

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("archive")
    validate(parser.parse_args().archive)
