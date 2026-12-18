"""Publishing a site draft: check its files, make narration, bump the version, update the catalog."""
from __future__ import annotations

import hashlib
from dataclasses import dataclass

from .models import SiteManifest
from .storage import Storage, site_prefix
from .store import Store
from .tts import TextToSpeech, speakable


class PublishError(Exception):
    pass


@dataclass
class PublishResult:
    manifest: SiteManifest
    narration_generated: int
    narration_reused: int


def narration_hash(voice: str, lang: str, text: str) -> str:
    return hashlib.sha256(f"{voice}|{lang}|{speakable(text)}".encode()).hexdigest()[:16]


def publish_site(site_id: str, store: Store, storage: Storage, tts: TextToSpeech, voice: str) -> PublishResult:
    draft = store.get_draft(site_id)
    if draft is None:
        raise PublishError(f"no draft for site {site_id}")
    manifest = draft.model_copy(deep=True)
    prefix = site_prefix(site_id)

    missing, wrong_size = [], []
    for era in manifest.model.eras:
        for chunk in era.chunks:
            if not chunk.path:
                continue
            size = storage.size(prefix + chunk.path)
            if size is None:
                missing.append(chunk.path)
            elif chunk.bytes is not None and size != chunk.bytes:
                wrong_size.append(chunk.path)
    if missing or wrong_size:
        raise PublishError(f"chunks missing in storage: {missing}; size mismatch: {wrong_size}")

    generated = reused = 0
    for poi in manifest.pois:
        audio: dict[str, str] = {}
        explicit = poi.audio or {}
        for lang, text in poi.text.items():
            if lang in explicit:  # recorded audio uploaded with the site wins
                if storage.size(prefix + explicit[lang]) is None:
                    raise PublishError(f"audio missing in storage: {explicit[lang]}")
                audio[lang] = explicit[lang]
                continue
            if not speakable(text):
                continue
            h = narration_hash(voice, lang, text)
            cached = store.narration(site_id, poi.id, lang)
            if cached and cached[0] == h and storage.size(cached[1]) is not None:
                audio[lang] = cached[1][len(prefix):]
                reused += 1
                continue
            data = tts.synthesize(text, lang)
            if not data:
                continue  # no TTS configured: captions only
            key = f"{prefix}audio/{poi.id}_{lang}_{h[:8]}.mp3"
            storage.put(key, data, "audio/mpeg")
            store.set_narration(site_id, poi.id, lang, h, key)
            audio[lang] = key[len(prefix):]
            generated += 1
        poi.audio = audio or None

    manifest.version = store.current_version(site_id) + 1
    store.publish(manifest)
    return PublishResult(manifest, generated, reused)


def presigned_manifest(manifest: SiteManifest, storage: Storage) -> dict:
    """The manifest as the app receives it: storage paths replaced by presigned URLs."""
    prefix = site_prefix(manifest.id)
    out = manifest.model_copy(deep=True)
    for era in out.model.eras:
        for chunk in era.chunks:
            if chunk.path:
                chunk.url = storage.presign(prefix + chunk.path)
                chunk.path = None
    for poi in out.pois:
        if poi.audio:
            poi.audio = {lang: storage.presign(prefix + path) for lang, path in poi.audio.items()}
    return out.model_dump(exclude_none=True)
