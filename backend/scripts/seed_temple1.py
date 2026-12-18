"""Seeds a site from the app's bundled folder (default: temple1): uploads its chunks (and any recorded
audio) to S3/MinIO, saves the manifest as the draft, and publishes it.

  docker compose run --rm api python -m scripts.seed_temple1            # /sites/temple1 in the container
  uv run python -m scripts.seed_temple1 ../Assets/StreamingAssets/Sites/temple1   # from backend/, local
"""
from __future__ import annotations

import hashlib
import sys
from pathlib import Path

import redis

from app.config import get_settings
from app.models import SiteManifest
from app.publish import publish_site
from app.storage import Storage, site_prefix
from app.store import Store
from app.tts import make_tts

CONTENT_TYPES = {".glb": "model/gltf-binary", ".mp3": "audio/mpeg", ".png": "image/png", ".jpg": "image/jpeg"}


def seed(folder: Path, store: Store, storage: Storage, tts, voice: str) -> int:
    manifest = SiteManifest.model_validate_json((folder / "manifest.json").read_text(encoding="utf-8"))
    prefix = site_prefix(manifest.id)
    storage.ensure_bucket()
    paths = {c.path for era in manifest.model.eras for c in era.chunks if c.path}
    paths |= {p for poi in manifest.pois for p in (poi.audio or {}).values()}
    for rel in sorted(paths):
        data = (folder / rel).read_bytes()
        chunk = next((c for era in manifest.model.eras for c in era.chunks if c.path == rel), None)
        if chunk and chunk.sha256 and hashlib.sha256(data).hexdigest() != chunk.sha256:
            raise SystemExit(f"{rel}: sha256 doesn't match the manifest")
        storage.put(prefix + rel, data, CONTENT_TYPES.get(Path(rel).suffix.lower(), "application/octet-stream"))
        print(f"uploaded {prefix + rel} ({len(data)} bytes)")
    store.save_draft(manifest)
    result = publish_site(manifest.id, store, storage, tts, voice)
    print(f"published {manifest.id} v{result.manifest.version}: "
          f"{result.narration_generated} narrations generated, {result.narration_reused} reused")
    return result.manifest.version


def main() -> None:
    folder = Path(sys.argv[1] if len(sys.argv) > 1 else "/sites/temple1")
    settings = get_settings()
    store = Store(redis.Redis.from_url(settings.redis_url, decode_responses=True))
    seed(folder, store, Storage(settings), make_tts(settings), settings.polly_voice)


if __name__ == "__main__":
    main()
