import copy
from urllib.parse import parse_qs, urlparse

from .conftest import admin, upload_chunks


def publish(client, storage, manifest):
    upload_chunks(storage, manifest)
    assert client.put(f"/v1/admin/sites/{manifest['id']}", json=manifest, headers=admin()).status_code == 200
    r = client.post(f"/v1/admin/sites/{manifest['id']}/publish", headers=admin())
    assert r.status_code == 200, r.text
    return r.json()


def test_health(client):
    assert client.get("/v1/health").json() == {"status": "ok", "redis": True}


def test_health_reports_redis_down(client, store, monkeypatch):
    monkeypatch.setattr(store, "ping", lambda: False)
    r = client.get("/v1/health")
    assert r.status_code == 503 and r.json()["redis"] is False


def test_admin_needs_the_key(client, temple1):
    assert client.put("/v1/admin/sites/temple1", json=temple1).status_code == 401
    assert client.put("/v1/admin/sites/temple1", json=temple1, headers={"X-Admin-Key": "wrong"}).status_code == 401
    assert client.post("/v1/admin/sites/temple1/publish").status_code == 401


def test_admin_disabled_without_configured_key(client, settings, temple1):
    settings.admin_api_key = ""
    assert client.put("/v1/admin/sites/temple1", json=temple1, headers=admin()).status_code == 403


def test_draft_id_must_match_url(client, temple1):
    assert client.put("/v1/admin/sites/other", json=temple1, headers=admin()).status_code == 400


def test_publish_then_read_manifest_with_presigned_urls(client, storage, temple1, tts):
    result = publish(client, storage, temple1)
    assert result["version"] == 1
    assert result["narrationGenerated"] == 8  # 4 POIs x en/hi

    m = client.get("/v1/sites/temple1/manifest").json()
    assert m["version"] == 1
    chunk = m["model"]["eras"][0]["chunks"][0]
    assert "path" not in chunk
    q = parse_qs(urlparse(chunk["url"]).query)
    assert q["X-Amz-Expires"] == ["900"] and "X-Amz-Signature" in q
    assert "sites/temple1/chunks/" in chunk["url"]
    audio = m["pois"][0]["audio"]
    assert set(audio) == {"en", "hi"} and "audio/gate_en_" in audio["en"]
    assert {lang for _, lang in tts.calls} == {"en", "hi"}


def test_catalog_and_nearby(client, storage, temple1):
    temple1 = copy.deepcopy(temple1)
    temple1["location"].update(lat=26.7956, lng=82.1943)  # Ayodhya
    publish(client, storage, temple1)
    sites = client.get("/v1/sites").json()
    assert [s["id"] for s in sites] == ["temple1"]
    assert sites[0]["name"]["hi"] == "मंदिर 1" and sites[0]["version"] == 1

    near = client.get("/v1/sites/nearby", params={"lat": 26.7960, "lng": 82.1950, "radius_m": 1000}).json()
    assert near[0]["id"] == "temple1" and 0 < near[0]["distance_m"] < 1000
    far = client.get("/v1/sites/nearby", params={"lat": 28.61, "lng": 77.21, "radius_m": 1000}).json()
    assert far == []
    assert client.get("/v1/sites/nearby", params={"lat": 100, "lng": 0}).status_code == 422


def test_republish_reuses_narration_and_only_regenerates_changed_text(client, storage, temple1, tts):
    publish(client, storage, temple1)
    tts.calls.clear()
    again = publish(client, storage, temple1)
    assert again["version"] == 2 and again["narrationGenerated"] == 0 and again["narrationReused"] == 8
    assert tts.calls == []

    changed = copy.deepcopy(temple1)
    changed["pois"][1]["text"]["en"] = "New text for the shrine."
    third = publish(client, storage, changed)
    assert third["version"] == 3 and third["narrationGenerated"] == 1 and third["narrationReused"] == 7
    assert tts.calls == [("New text for the shrine.", "en")]


def test_publish_fails_when_a_chunk_is_missing(client, storage, temple1):
    assert client.put("/v1/admin/sites/temple1", json=temple1, headers=admin()).status_code == 200
    r = client.post("/v1/admin/sites/temple1/publish", headers=admin())
    assert r.status_code == 422 and "missing" in r.json()["detail"]
    assert client.get("/v1/sites/temple1/manifest").status_code == 404


def test_publish_without_draft(client):
    assert client.post("/v1/admin/sites/nothing/publish", headers=admin()).status_code == 422


def test_unknown_site_is_404(client):
    assert client.get("/v1/sites/nope/manifest").status_code == 404


def test_rate_limit_per_ip(client, settings):
    settings.rate_limit_per_minute = 3
    codes = [client.get("/v1/sites").status_code for _ in range(4)]
    assert codes == [200, 200, 200, 429]
    assert client.get("/v1/health").status_code == 200, "health is exempt"
