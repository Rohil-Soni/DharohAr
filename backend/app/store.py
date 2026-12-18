"""Redis layer. Key names follow the plan's key table (plus site:<id>:draft and narration hashes)."""
from __future__ import annotations

import json
import time

import redis

from .models import SiteManifest, SiteSummary


def k_index() -> str:
    return "sites:index"


def k_geo() -> str:
    return "sites:geo"


def k_site(site_id: str) -> str:
    return f"site:{site_id}"


def k_manifest(site_id: str, version: int) -> str:
    return f"site:{site_id}:manifest:{version}"


def k_draft(site_id: str) -> str:
    return f"site:{site_id}:draft"


def k_narration(site_id: str) -> str:
    """Hash: "<poiId>:<lang>" → "<textHash>|<s3 key>" so unchanged text keeps its MP3."""
    return f"site:{site_id}:narration"


def k_ratelimit(ip: str, minute: int) -> str:
    return f"ratelimit:{ip}:{minute}"


class Store:
    def __init__(self, r: redis.Redis):
        self.r = r

    def ping(self) -> bool:
        try:
            return bool(self.r.ping())
        except redis.RedisError:
            return False

    # Drafts -----------------------------------------------------------------
    def save_draft(self, manifest: SiteManifest) -> None:
        self.r.set(k_draft(manifest.id), manifest.model_dump_json(exclude_none=True))

    def get_draft(self, site_id: str) -> SiteManifest | None:
        raw = self.r.get(k_draft(site_id))
        return SiteManifest.model_validate_json(raw) if raw else None

    # Published sites -----------------------------------------------------------
    def current_version(self, site_id: str) -> int:
        v = self.r.hget(k_site(site_id), "version")
        return int(v) if v else 0

    def publish(self, manifest: SiteManifest, thumbnail_key: str | None = None) -> None:
        """Stores a new manifest version and updates the catalog, index and GEO set atomically."""
        sid = manifest.id
        pipe = self.r.pipeline(transaction=True)
        pipe.set(k_manifest(sid, manifest.version), manifest.model_dump_json(exclude_none=True))
        fields = {
            "name": json.dumps(manifest.name, ensure_ascii=False),
            "description": json.dumps(manifest.description, ensure_ascii=False),
            "lat": manifest.location.lat,
            "lng": manifest.location.lng,
            "radius_m": manifest.location.radius_m,
            "version": manifest.version,
            "languages": ",".join(manifest.languages()),
            "published_at": int(time.time()),
        }
        if thumbnail_key:
            fields["thumbnail_key"] = thumbnail_key
        pipe.hset(k_site(sid), mapping=fields)
        pipe.sadd(k_index(), sid)
        pipe.geoadd(k_geo(), (manifest.location.lng, manifest.location.lat, sid))
        pipe.execute()

    def get_manifest(self, site_id: str, version: int | None = None) -> SiteManifest | None:
        version = version or self.current_version(site_id)
        if not version:
            return None
        raw = self.r.get(k_manifest(site_id, version))
        return SiteManifest.model_validate_json(raw) if raw else None

    def summary(self, site_id: str) -> tuple[SiteSummary, str | None] | None:
        h = self.r.hgetall(k_site(site_id))
        if not h or b"version" not in h and "version" not in h:
            return None
        h = {(k.decode() if isinstance(k, bytes) else k): (v.decode() if isinstance(v, bytes) else v) for k, v in h.items()}
        summary = SiteSummary(
            id=site_id,
            version=int(h["version"]),
            name=json.loads(h.get("name") or "{}"),
            description=json.loads(h.get("description") or "{}"),
            location={"lat": float(h["lat"]), "lng": float(h["lng"]), "radius_m": float(h["radius_m"])},
            languages=[x for x in h.get("languages", "").split(",") if x],
        )
        return summary, h.get("thumbnail_key")

    def site_ids(self) -> list[str]:
        return sorted(x.decode() if isinstance(x, bytes) else x for x in self.r.smembers(k_index()))

    def nearby(self, lat: float, lng: float, radius_m: float, limit: int = 20) -> list[tuple[str, float]]:
        rows = self.r.geosearch(k_geo(), longitude=lng, latitude=lat, radius=radius_m, unit="m",
                                sort="ASC", withdist=True, count=limit)
        return [((sid.decode() if isinstance(sid, bytes) else sid), float(dist)) for sid, dist in rows]

    # Narration cache --------------------------------------------------------------
    def narration(self, site_id: str, poi_id: str, lang: str) -> tuple[str, str] | None:
        raw = self.r.hget(k_narration(site_id), f"{poi_id}:{lang}")
        if not raw:
            return None
        raw = raw.decode() if isinstance(raw, bytes) else raw
        text_hash, key = raw.split("|", 1)
        return text_hash, key

    def set_narration(self, site_id: str, poi_id: str, lang: str, text_hash: str, key: str) -> None:
        self.r.hset(k_narration(site_id), f"{poi_id}:{lang}", f"{text_hash}|{key}")

    # Rate limit ---------------------------------------------------------------------
    def hit(self, ip: str, now: float | None = None) -> int:
        minute = int((now or time.time()) // 60)
        key = k_ratelimit(ip, minute)
        pipe = self.r.pipeline()
        pipe.incr(key)
        pipe.expire(key, 60)
        count, _ = pipe.execute()
        return int(count)
