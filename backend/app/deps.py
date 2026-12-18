from __future__ import annotations

import secrets

from fastapi import Header, HTTPException, Request

from .config import Settings
from .storage import Storage
from .store import Store
from .tts import TextToSpeech


def settings(request: Request) -> Settings:
    return request.app.state.settings


def store(request: Request) -> Store:
    return request.app.state.store


def storage(request: Request) -> Storage:
    return request.app.state.storage


def tts(request: Request) -> TextToSpeech:
    return request.app.state.tts


def require_admin(request: Request, x_admin_key: str | None = Header(default=None)) -> None:
    expected = request.app.state.settings.admin_api_key
    if not expected:
        raise HTTPException(status_code=403, detail="Admin API is disabled (no ADMIN_API_KEY set).")
    if not x_admin_key or not secrets.compare_digest(x_admin_key, expected):
        raise HTTPException(status_code=401, detail="Invalid admin key.")
