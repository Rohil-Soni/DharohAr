from fastapi import APIRouter, Depends, HTTPException

from .. import deps
from ..config import Settings
from ..models import SiteManifest
from ..publish import PublishError, publish_site
from ..storage import Storage
from ..store import Store
from ..tts import TextToSpeech

router = APIRouter(prefix="/v1/admin/sites", dependencies=[Depends(deps.require_admin)])


@router.put("/{site_id}")
def put_draft(site_id: str, draft: SiteManifest, store: Store = Depends(deps.store)):
    if draft.id != site_id:
        raise HTTPException(status_code=400, detail="Body id doesn't match the URL.")
    store.save_draft(draft)
    return {"siteId": site_id, "draft": True, "publishedVersion": store.current_version(site_id)}


@router.post("/{site_id}/publish")
def publish(site_id: str, store: Store = Depends(deps.store), storage: Storage = Depends(deps.storage),
            tts: TextToSpeech = Depends(deps.tts), settings: Settings = Depends(deps.settings)):
    try:
        result = publish_site(site_id, store, storage, tts, settings.polly_voice)
    except PublishError as e:
        raise HTTPException(status_code=422, detail=str(e))
    return {"siteId": site_id, "version": result.manifest.version,
            "narrationGenerated": result.narration_generated, "narrationReused": result.narration_reused}
