"""Import the source archive's first room without writing cleartext level JSON."""
import argparse
import base64
import hashlib
import hmac
import json
from pathlib import Path
import re
import secrets
import subprocess
from zipfile import ZipFile

UI_ART = {
    "Header": "ui/topbarBg",
    "SlotBar": "ui/bg_topbar",
    "OrderBox": "ui/img_box2",
    "LockedBox": "ui/img_box1",
    "Counter": "ui/bg4",
    "Slot": "ui/bg2",
    "Video": "common/ad_1",
    "Replay": "failPop/btn_base02",
    "Victory": "winPop/img_Victory",
    "Failure": "failPop/img_failure",
    "Settings": "ui/img_setting",
}


def import_level(archive, project):
    asset_root = project / "Assets"
    art = asset_root / "Sprites" / "Level01"
    items = art / "Items"
    items.mkdir(parents=True, exist_ok=True)
    with ZipFile(archive) as source:
        roots = {name.split("/")[0] for name in source.namelist()}
        if len(roots) != 1:
            raise ValueError("Expected one delivery folder")
        prefix = next(iter(roots)) + "/FengKuangShouZaWu/assets/"

        def read(relative):
            return source.read(prefix + relative)

        original = json.loads(read("config/json/level/level_1.json"))
        categories = {entry["type"]: entry["name"] for entry in
                      json.loads(read("config/json/itemtype.json"))}
        shapes, placements, shape_ids = [], [], {}
        for item in original["content"]:
            sprite = item["id"]
            if not re.fullmatch(r"\d+-\d+", sprite):
                raise ValueError(f"Unexpected item ID {sprite}")
            if sprite not in shape_ids:
                prefab = json.loads(read(f"assets_bundle/prefab/type/{sprite}.prefab"))
                collider, = [entry for entry in prefab if entry["__type__"] == "cc.PolygonCollider2D"]
                if any(collider["_offset"][axis] for axis in ("x", "y")):
                    raise ValueError(f"Unexpected collider offset for {sprite}")
                outline = [{axis: p[axis] for axis in ("x", "y")} for p in collider["_points"]]
                shape_ids[sprite] = len(shapes)
                shapes.append(dict(sprite=sprite, category=int(sprite.split("-")[0]), outline=outline))
                (items / f"{sprite}.png").write_bytes(read(f"assets_bundle/texture/type/{sprite}.png"))
            placements.append(dict(shape=shape_ids[sprite], position=dict(x=item["x"], y=item["y"]),
                                   scale=dict(x=item["scaleX"], y=item["scaleY"]), angle=item["angle"]))
        (art / "Study.jpg").write_bytes(read("assets_level/texture/gamebg/1.jpg"))
        for filename, relative in UI_ART.items():
            (art / f"{filename}.png").write_bytes(read(f"assets_bundle/texture/{relative}.png"))

    orders = [dict(category=o["type"], label=categories[o["type"]], target=o["count"])
              for o in original["order"]]
    payload = json.dumps(dict(title=original["levelName"], orders=orders,
                              placements=placements, shapes=shapes),
                         ensure_ascii=False, separators=(",", ":")).encode()
    reader = (asset_root / "Scripts/Game/Utilities/Levels/EncryptedLevelReader.cs").read_text()
    key = base64.b64decode(re.search(r'KeyMaterial = "([^"]+)"', reader).group(1), validate=True)
    if len(key) != 64:
        raise ValueError("Expected two independent 256-bit keys")
    iv = secrets.token_bytes(16)
    ciphertext = subprocess.run(
        ["openssl", "enc", "-aes-256-cbc", "-K", key[:32].hex(), "-iv", iv.hex()],
        input=payload, capture_output=True, check=True).stdout
    envelope = b"CHL\x01" + iv + ciphertext
    destination = asset_root / "Levels" / "Level01.bytes"
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_bytes(envelope + hmac.digest(key[32:], envelope, hashlib.sha256))
    print(f"Imported {len(placements)} placements and {len(shapes)} item sprites. Wrote {destination}.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    import_level(args.archive, args.project)
