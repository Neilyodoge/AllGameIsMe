"""List and selectively extract Wayfinder's Unreal PAK V11 assets.

The shipped patch PAK has deletion records (encoded offset INT32_MIN). repak
0.2.3 treats these as ordinary non-encoded entries and crashes. This reader
skips deletion records and applies the patch over the base PAK.
"""

from __future__ import annotations

import argparse
import csv
import hashlib
import io
import struct
import zlib
from dataclasses import dataclass
from pathlib import Path


MAGIC = bytes.fromhex("e1126f5a")


class Reader:
    def __init__(self, data: bytes):
        self.stream = io.BytesIO(data)

    def unpack(self, fmt: str):
        fmt = "<" + fmt
        data = self.stream.read(struct.calcsize(fmt))
        if len(data) != struct.calcsize(fmt):
            raise EOFError("PAK index ended unexpectedly")
        return struct.unpack(fmt, data)[0]

    def read(self, count: int) -> bytes:
        data = self.stream.read(count)
        if len(data) != count:
            raise EOFError("PAK index ended unexpectedly")
        return data

    def string(self) -> str:
        length = self.unpack("i")
        if length > 0:
            return self.read(length).rstrip(b"\0").decode("utf-8", "replace")
        if length < 0:
            return self.read(-2 * length).decode("utf-16le").rstrip("\0")
        return ""


@dataclass
class Entry:
    offset: int
    compressed: int
    uncompressed: int
    compression_slot: int
    blocks: list[tuple[int, int]]
    encrypted: bool = False


def _encoded_entry(data: bytes, position: int) -> Entry:
    r = Reader(data)
    r.stream.seek(position)
    bits = r.unpack("I")
    slot = (bits >> 23) & 0x3F
    encrypted = bool(bits & (1 << 22))
    block_count = (bits >> 6) & 0xFFFF
    block_size = bits & 0x3F
    if block_size == 0x3F:
        block_size = r.unpack("I")
    else:
        block_size <<= 11

    def variable(bit: int) -> int:
        return r.unpack("I" if bits & (1 << bit) else "Q")

    offset = variable(31)
    uncompressed = variable(30)
    compressed = variable(29) if slot else uncompressed
    header_size = 53 + (4 + 16 * block_count if slot else 0)
    blocks: list[tuple[int, int]] = []
    if block_count == 1 and not encrypted:
        blocks.append((header_size, header_size + compressed))
    elif block_count:
        start = header_size
        for _ in range(block_count):
            size = r.unpack("I")
            blocks.append((start, start + size))
            start += (size + 15) & ~15 if encrypted else size
    return Entry(offset, compressed, uncompressed, slot, blocks, encrypted)


def _regular_entry(r: Reader) -> Entry:
    offset = r.unpack("Q")
    compressed = r.unpack("Q")
    uncompressed = r.unpack("Q")
    slot = r.unpack("I")
    r.read(20)  # SHA-1 stored in the index
    blocks = []
    if slot:
        for _ in range(r.unpack("I")):
            blocks.append((r.unpack("Q"), r.unpack("Q")))
    flags = r.unpack("B")
    r.unpack("I")  # compression block size
    return Entry(offset, compressed, uncompressed, slot, blocks, bool(flags & 1))


class Pak:
    def __init__(self, path: Path, prefixes: tuple[str, ...]):
        self.path = path
        self.file = path.open("rb")
        self.entries: dict[str, Entry | None] = {}
        self._read_index(prefixes)

    def _slice(self, offset: int, length: int) -> bytes:
        self.file.seek(offset)
        data = self.file.read(length)
        if len(data) != length:
            raise EOFError(f"Short read in {self.path.name} at {offset}")
        return data

    def _read_index(self, prefixes: tuple[str, ...]) -> None:
        self.file.seek(-256, 2)
        footer = self.file.read(256)
        magic = footer.find(MAGIC)
        if magic < 0 or struct.unpack_from("<I", footer, magic + 4)[0] != 11:
            raise ValueError(f"{self.path}: expected Unreal PAK V11 footer")
        index_offset, index_size = struct.unpack_from("<QQ", footer, magic + 8)
        index = Reader(self._slice(index_offset, index_size))
        index.string()  # mount point, ../../../ in this build
        index.unpack("I")  # total entry count
        index.unpack("Q")  # path hash seed
        if index.unpack("I"):
            index.read(16 + 20)  # path hash offset, size, SHA-1
        if not index.unpack("I"):
            raise ValueError(f"{self.path}: no full directory index")
        directory_offset = index.unpack("Q")
        directory_size = index.unpack("Q")
        index.read(20)
        encoded = index.read(index.unpack("I"))
        regular = [_regular_entry(index) for _ in range(index.unpack("I"))]

        dirs = Reader(self._slice(directory_offset, directory_size))
        for _ in range(dirs.unpack("I")):
            directory = dirs.string().lstrip("/")
            for _ in range(dirs.unpack("I")):
                filename = dirs.string()
                entry_offset = dirs.unpack("i")
                path = directory + filename
                if prefixes and not path.startswith(prefixes):
                    continue
                if entry_offset == -0x80000000:
                    self.entries[path] = None  # patch deleted this path
                elif entry_offset < 0:
                    self.entries[path] = regular[-entry_offset - 1]
                else:
                    self.entries[path] = _encoded_entry(encoded, entry_offset)

    def extract(self, path: str, destination: Path) -> tuple[int, str]:
        entry = self.entries[path]
        if entry is None:
            raise ValueError(f"Deleted path: {path}")
        if entry.encrypted:
            raise ValueError(f"Encrypted file: {path}")
        self.file.seek(entry.offset)
        header = Reader(self.file.read(53 + (4 + 16 * len(entry.blocks) if entry.compression_slot else 0)))
        disk_entry = _regular_entry(header)
        if (disk_entry.compressed, disk_entry.uncompressed, disk_entry.compression_slot) != (
            entry.compressed, entry.uncompressed, entry.compression_slot
        ):
            raise ValueError(f"Index/data mismatch: {path}")
        data_start = entry.offset + header.stream.tell()
        destination.parent.mkdir(parents=True, exist_ok=True)
        digest = hashlib.sha256()
        written = 0
        with destination.open("wb") as out:
            if entry.compression_slot == 0:
                self.file.seek(data_start)
                remaining = entry.compressed
                while remaining:
                    chunk = self.file.read(min(1024 * 1024, remaining))
                    if not chunk:
                        raise EOFError(path)
                    out.write(chunk)
                    digest.update(chunk)
                    written += len(chunk)
                    remaining -= len(chunk)
            elif entry.compression_slot == 1:  # Zlib in both shipped PAKs
                for start, end in entry.blocks:
                    chunk = zlib.decompress(self._slice(entry.offset + start, end - start))
                    out.write(chunk)
                    digest.update(chunk)
                    written += len(chunk)
            else:
                raise ValueError(f"Unsupported compression slot {entry.compression_slot}: {path}")
        if written != entry.uncompressed:
            destination.unlink(missing_ok=True)
            raise ValueError(f"Size mismatch: {path}: {written} != {entry.uncompressed}")
        return written, digest.hexdigest()


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("command", choices=("list", "extract"))
    ap.add_argument("--pak-dir", type=Path, required=True)
    ap.add_argument("--prefix", action="append", default=[])
    ap.add_argument("--output", type=Path)
    args = ap.parse_args()
    if args.command == "extract" and args.output is None:
        ap.error("extract requires --output")
    prefixes = tuple(args.prefix)
    base = Pak(args.pak_dir / "Atlas-WindowsNoEditor.pak", prefixes)
    patch = Pak(args.pak_dir / "Atlas-WindowsNoEditor_0_P.pak", prefixes)
    paths = sorted(base.entries.keys() | patch.entries.keys())
    if args.command == "list":
        for path in paths:
            source = "patch" if path in patch.entries else "base"
            if source == "patch" and patch.entries[path] is None:
                continue
            print(f"{source}\t{path}")
        return
    args.output.mkdir(parents=True, exist_ok=True)
    with (args.output / "wayfinder_source_manifest.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(("source_pak", "pak_path", "bytes", "sha256"))
        for number, path in enumerate(paths, 1):
            source = patch if path in patch.entries else base
            if source.entries[path] is None:
                continue
            output = args.output / path
            if not output.resolve().is_relative_to(args.output.resolve()):
                raise ValueError(f"PAK path escapes output directory: {path}")
            size, digest = source.extract(path, output)
            writer.writerow((source.path.name, path, size, digest))
            if number % 100 == 0:
                print(f"{number}/{len(paths)}: {path}", flush=True)
    print(f"Extracted selected assets to {args.output}")


if __name__ == "__main__":
    main()
