from __future__ import annotations

import redis
from fastapi import FastAPI

from .config import Settings, get_settings
from .ratelimit import RateLimitMiddleware
from .routes import admin, health, sites
from .storage import Storage
from .store import Store
from .tts import TextToSpeech, make_tts


def create_app(settings: Settings | None = None, store: Store | None = None, storage: Storage | None = None,
               tts: TextToSpeech | None = None) -> FastAPI:
    settings = settings or get_settings()
    app = FastAPI(title="DharohAR API", version="0.1.0")
    app.state.settings = settings
    app.state.store = store or Store(redis.Redis.from_url(settings.redis_url, decode_responses=True))
    app.state.storage = storage or Storage(settings)
    app.state.tts = tts or make_tts(settings)
    app.add_middleware(RateLimitMiddleware)
    app.include_router(health.router)
    app.include_router(sites.router)
    app.include_router(admin.router)
    return app

