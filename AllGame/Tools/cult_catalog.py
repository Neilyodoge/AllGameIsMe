"""Resolve Cult of the Lamb Addressables paths to original bundle files.

The catalog's location table is 28-byte records. No bundle is unpacked here.
"""

from __future__ import annotations

import base64
import json
from pathlib import Path
import struct

DATA = Path(r"D:\game\steam\steamapps\common\Cult of the Lamb\Cult Of The Lamb_Data")
AA = DATA / "StreamingAssets/aa"
BUNDLES = AA / "StandaloneWindows64"


class Catalog:
    def __init__(self, path: Path = AA / "catalog.json"):
        self.data = json.loads(path.read_text(encoding="utf-8"))
        buckets = base64.b64decode(self.data["m_BucketDataString"])
        offset = 4
        self.buckets = []
        for _ in range(struct.unpack_from("<I", buckets)[0]):
            key_offset, count = struct.unpack_from("<II", buckets, offset)
            offset += 8
            entries = struct.unpack_from(f"<{count}I", buckets, offset) if count else ()
            offset += 4 * count
            self.buckets.append((key_offset, entries))
        self.keys = base64.b64decode(self.data["m_KeyDataString"])
        entry_data = base64.b64decode(self.data["m_EntryDataString"])
        self.entries = [struct.unpack_from("<7i", entry_data, 4 + i * 28)
                        for i in range(struct.unpack_from("<I", entry_data)[0])]
        self.by_path = {}
        for index, entry in enumerate(self.entries):
            self.by_path.setdefault(self.data["m_InternalIds"][entry[0]], []).append(index)

    def key(self, index: int):
        offset = self.buckets[index][0]
        kind = self.keys[offset]
        if kind in (0, 1):
            size = struct.unpack_from("<I", self.keys, offset + 1)[0]
            return self.keys[offset + 5:offset + 5 + size].decode(
                "ascii" if kind == 0 else "utf-16le")
        if kind in (2, 3, 4):
            code = {2: "H", 3: "I", 4: "i"}[kind]
            return struct.unpack_from("<" + code, self.keys, offset + 1)[0]
        return f"unsupported-key-type-{kind}"

    def resolve(self, asset_path: str) -> dict:
        index = self.by_path[asset_path][0]
        entry = self.entries[index]
        dependencies = []
        if entry[2] >= 0:
            for dependency_index in self.buckets[entry[2]][1]:
                path = self.data["m_InternalIds"][self.entries[dependency_index][0]]
                if ".bundle" in path:
                    filename = path.replace("\\", "/").split("/")[-1]
                    dependencies.append(filename)
        return {
            "asset": asset_path,
            "entry": index,
            "provider": self.data["m_ProviderIds"][entry[1]],
            "primary_key": self.key(entry[5]),
            "bundles": dependencies,
            "main_bundle": dependencies[0] if dependencies else None,
        }


if __name__ == "__main__":
    import sys
    catalog = Catalog()
    for asset in sys.argv[1:]:
        print(json.dumps(catalog.resolve(asset), ensure_ascii=False, indent=2))
