"""Site manifest schema (same shape as the app's bundled manifest.json).

Offline, chunk `path` and POI `audio` values are paths relative to the site folder. In storage they are
S3 keys relative to `sites/<siteId>/`; the API replaces them with presigned URLs (`url` / audio URLs).
"""
from __future__ import annotations

import re

from pydantic import BaseModel, ConfigDict, Field, field_validator, model_validator

LocalizedText = dict[str, str]
SITE_ID = re.compile(r"^[a-z0-9][a-z0-9_-]{0,63}$")


class _Model(BaseModel):
    model_config = ConfigDict(extra="ignore", populate_by_name=True)


class SiteLocation(_Model):
    lat: float = Field(ge=-90, le=90)
    lng: float = Field(ge=-180, le=180)
    radius_m: float = Field(default=150, gt=0)


class GeoPoint(_Model):
    lat: float = Field(ge=-90, le=90)
    lng: float = Field(ge=-180, le=180)


class Chunk(_Model):
    id: str
    path: str | None = None
    url: str | None = None
    sha256: str | None = None
    bytes: int | None = Field(default=None, ge=0)
    priority: int = 0
    loadDistance: float = -1
    center: list[float] | None = None

    @model_validator(mode="after")
    def _needs_location(self):
        if not self.path and not self.url:
            raise ValueError(f"chunk {self.id} needs a path or url")
        if self.path and (self.path.startswith("/") or ".." in self.path.split("/")):
            raise ValueError(f"chunk {self.id} path must be relative and stay inside the site")
        return self


class Era(_Model):
    id: str
    label: LocalizedText = {}
    yearLabel: LocalizedText | None = None
    source: LocalizedText | None = None
    tint: list[float] | None = None
    chunks: list[Chunk] = []


class Model3D(_Model):
    scale: float = Field(default=1.0, gt=0)
    defaultEra: str | None = None
    eras: list[Era] = Field(min_length=1)


class QuizQuestion(_Model):
    q: LocalizedText
    options: dict[str, list[str]]
    answerIndex: int = Field(ge=0)
    explanation: LocalizedText | None = None


class Poi(_Model):
    id: str
    title: LocalizedText = {}
    text: LocalizedText = {}
    audio: LocalizedText | None = None
    modelPosition: list[float] | None = None
    geo: GeoPoint | None = None
    arriveRadius_m: float = 15
    quiz: list[QuizQuestion] | None = None

    @field_validator("modelPosition")
    @classmethod
    def _three(cls, v):
        if v is not None and len(v) != 3:
            raise ValueError("modelPosition needs 3 numbers")
        return v


class Trail(_Model):
    id: str
    title: LocalizedText = {}
    poiIds: list[str] = []
    badge: str | None = None


class SiteManifest(_Model):
    id: str
    version: int = 0
    name: LocalizedText
    description: LocalizedText = {}
    location: SiteLocation
    model: Model3D
    pois: list[Poi] = []
    trails: list[Trail] = []

    @field_validator("id")
    @classmethod
    def _site_id(cls, v: str) -> str:
        if not SITE_ID.match(v):
            raise ValueError("site id must be lower-case letters, digits, - or _")
        return v

    @model_validator(mode="after")
    def _consistent(self):
        era_ids = [e.id for e in self.model.eras]
        if len(set(era_ids)) != len(era_ids):
            raise ValueError("era ids must be unique")
        if not self.model.defaultEra:
            self.model.defaultEra = era_ids[0]
        if self.model.defaultEra not in era_ids:
            raise ValueError(f"default era {self.model.defaultEra} not found")
        for era in self.model.eras:
            ids = [c.id for c in era.chunks]
            if len(set(ids)) != len(ids):
                raise ValueError(f"era {era.id}: chunk ids must be unique")
        poi_ids = [p.id for p in self.pois]
        if len(set(poi_ids)) != len(poi_ids):
            raise ValueError("POI ids must be unique")
        for poi in self.pois:
            for q in poi.quiz or []:
                if q.answerIndex >= len(q.options.get("en") or next(iter(q.options.values()), [])):
                    raise ValueError(f"{poi.id}: quiz answerIndex out of range")
        for trail in self.trails:
            missing = [p for p in trail.poiIds if p not in poi_ids]
            if missing:
                raise ValueError(f"trail {trail.id} references unknown POIs {missing}")
        return self

    def languages(self) -> list[str]:
        langs = set(self.name)
        for poi in self.pois:
            langs |= set(poi.text)
        return sorted(langs)


class SiteSummary(_Model):
    id: str
    version: int
    name: LocalizedText
    description: LocalizedText = {}
    location: SiteLocation
    languages: list[str] = []
    thumbnailUrl: str | None = None
    distance_m: float | None = None
