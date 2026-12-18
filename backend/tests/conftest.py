import json
from pathlib import Path

import boto3
import fakeredis
import pytest
from fastapi.testclient import TestClient
from moto import mock_aws

from app.config import Settings
from app.main import create_app
from app.storage import Storage
from app.store import Store

SITES = Path(__file__).resolve().parents[2] / "Assets" / "StreamingAssets" / "Sites"
ADMIN_KEY = "test-admin-key"


class FakeTts:
    def __init__(self):
        self.calls = []

    def synthesize(self, text, lang):
        self.calls.append((text, lang))
        return f"MP3:{lang}:{text}".encode()


@pytest.fixture
def settings():
    return Settings(s3_bucket="test-bucket", aws_region="ap-south-1", admin_api_key=ADMIN_KEY,
                    rate_limit_per_minute=1000, presign_ttl_seconds=900, tts_provider="none",
                    s3_endpoint_url=None, s3_public_endpoint_url=None)


@pytest.fixture
def aws(monkeypatch):
    for k, v in {"AWS_ACCESS_KEY_ID": "testing", "AWS_SECRET_ACCESS_KEY": "testing",
                 "AWS_SESSION_TOKEN": "testing", "AWS_DEFAULT_REGION": "ap-south-1"}.items():
        monkeypatch.setenv(k, v)
    with mock_aws():
        yield


@pytest.fixture
def storage(aws, settings):
    s = Storage(settings, client=boto3.client("s3", region_name="ap-south-1"))
    s.ensure_bucket()
    return s


@pytest.fixture
def store():
    return Store(fakeredis.FakeRedis(decode_responses=True))


@pytest.fixture
def tts():
    return FakeTts()


@pytest.fixture
def client(settings, store, storage, tts):
    return TestClient(create_app(settings=settings, store=store, storage=storage, tts=tts))


@pytest.fixture
def temple1():
    return json.loads((SITES / "temple1" / "manifest.json").read_text(encoding="utf-8"))


def admin():
    return {"X-Admin-Key": ADMIN_KEY}


def upload_chunks(storage, manifest):
    for era in manifest["model"]["eras"]:
        for c in era["chunks"]:
            data = (SITES / manifest["id"] / c["path"]).read_bytes()
            storage.put(f"sites/{manifest['id']}/{c['path']}", data, "model/gltf-binary")
