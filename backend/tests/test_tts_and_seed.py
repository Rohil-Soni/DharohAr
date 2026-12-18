import io

import boto3
from botocore.stub import Stubber

from app.config import Settings
from app.tts import PollyTts, speakable
from scripts.seed_temple1 import seed

from .conftest import SITES


def test_polly_uses_neural_kajal_with_indian_language_codes():
    client = boto3.client("polly", region_name="ap-south-1", aws_access_key_id="x", aws_secret_access_key="y")
    stub = Stubber(client)
    stub.add_response("synthesize_speech", {"AudioStream": io.BytesIO(b"mp3"), "ContentType": "audio/mpeg"},
                      {"Engine": "neural", "VoiceId": "Kajal", "LanguageCode": "hi-IN", "OutputFormat": "mp3",
                       "Text": "नमस्ते"})
    with stub:
        assert PollyTts(Settings(), client=client).synthesize("[placeholder] नमस्ते", "hi") == b"mp3"
    stub.assert_no_pending_responses()


def test_polly_skips_unsupported_languages():
    assert PollyTts(Settings(), client=object()).synthesize("x", "ta") is None


def test_speakable_drops_markers():
    assert speakable("[placeholder] The gate faces east.") == "The gate faces east."


def test_seed_uploads_and_publishes_bundled_site(store, storage, tts):
    version = seed(SITES / "temple1", store, storage, tts, "Kajal")
    assert version == 1
    assert storage.size("sites/temple1/chunks/RamMandir_main.glb") > 1_000_000
    assert store.get_manifest("temple1").version == 1
    assert store.site_ids() == ["temple1"]
