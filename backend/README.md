# DharohAR backend

FastAPI + Redis + S3 (MinIO locally) + Amazon Polly. Serves the site catalog and manifests with presigned
URLs, and makes narration audio when a site is published.

## Run locally (no cloud account needed)

Needs Docker with Compose, and [uv](https://docs.astral.sh/uv/) with Python 3.12 for the tests.

```bash
cd backend
cp .env.example .env          # set ADMIN_API_KEY to a long random value
docker compose up --build     # api :8000, MinIO :9000 (console :9001), Redis
docker compose run --rm api python -m scripts.seed_temple1
curl http://localhost:8000/v1/health
curl http://localhost:8000/v1/sites/temple1/manifest
```

With `TTS_PROVIDER=none` (the default) no narration is generated and the app shows captions only.
Set `TTS_PROVIDER=polly` plus real AWS credentials to generate Kajal narration on publish.

To reach the local API from a phone on the same Wi-Fi, set `S3_PUBLIC_ENDPOINT_URL=http://<this-PC's-LAN-IP>:9000`
so presigned URLs point somewhere the phone can reach.

## Tests

```bash
cd backend
uv sync
uv run pytest
```

Tests use fakeredis and moto; Polly is stubbed. Nothing calls real AWS or Anthropic.

## API

| Method + path | Purpose |
| --- | --- |
| `GET /v1/health` | API + Redis status (503 when Redis is down) |
| `GET /v1/sites` | Catalog |
| `GET /v1/sites/nearby?lat=&lng=&radius_m=` | Sites in radius, nearest first |
| `GET /v1/sites/{id}/manifest` | Current manifest with 15-minute presigned URLs |
| `PUT /v1/admin/sites/{id}` | Save a site draft (manifest JSON; paths relative to `sites/{id}/` in the bucket) |
| `POST /v1/admin/sites/{id}/publish` | Check files, make narration (only for changed text), bump version, update catalog + GEO |

Admin endpoints need the `X-Admin-Key` header and are disabled while `ADMIN_API_KEY` is empty.
Every route except health is limited to `RATE_LIMIT_PER_MINUTE` requests per IP.

## Publishing a new site

1. Upload its files to `s3://<bucket>/sites/<siteId>/` with the same relative paths as in its manifest
   (`chunks/…glb`, optional recorded `audio/…mp3`).
2. `PUT /v1/admin/sites/<siteId>` with the manifest JSON.
3. `POST /v1/admin/sites/<siteId>/publish`.

The seed script does all three for a bundled site folder.

## Deploying (manual)

See `HANDOFF.md` in the repo root for the step-by-step Lightsail + Caddy deploy.
