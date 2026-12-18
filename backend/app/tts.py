"""Narration audio. Polly neural voice (Kajal speaks Hindi and Indian English) or none (captions only)."""
from __future__ import annotations

import re
from typing import Protocol

import boto3

from .config import Settings

LANGUAGE_CODES = {"en": "en-IN", "hi": "hi-IN"}
POLLY_MAX_CHARS = 3000


class TextToSpeech(Protocol):
    def synthesize(self, text: str, lang: str) -> bytes | None: ...


class NoTts:
    def synthesize(self, text: str, lang: str) -> bytes | None:
        return None


class PollyTts:
    def __init__(self, settings: Settings, client=None):
        self.voice = settings.polly_voice
        self.client = client or boto3.client("polly", region_name=settings.polly_region)

    def synthesize(self, text: str, lang: str) -> bytes | None:
        code = LANGUAGE_CODES.get(lang)
        if not code:
            return None
        resp = self.client.synthesize_speech(
            Engine="neural", VoiceId=self.voice, LanguageCode=code, OutputFormat="mp3",
            Text=speakable(text)[:POLLY_MAX_CHARS])
        return resp["AudioStream"].read()


def speakable(text: str) -> str:
    """Drops content markers like "[placeholder]" that shouldn't be read aloud."""
    return re.sub(r"\[[^\]]*\]\s*", "", text).strip()


def make_tts(settings: Settings) -> TextToSpeech:
    return PollyTts(settings) if settings.tts_provider == "polly" else NoTts()
