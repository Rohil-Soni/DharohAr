from fastapi import APIRouter, Depends, HTTPException, Query

from .. import deps
from ..models import SiteSummary
from ..publish import presigned_manifest
from ..storage import Storage
from ..store import Store

router = APIRouter(prefix="/v1/sites")


def _summary(store: Store, storage: Storage, site_id: str, distance: float | None = None) -> SiteSummary | None:
    found = store.summary(site_id)
    if not found:
        return None
    summary, thumb = found
    if thumb:
        summary.thumbnailUrl = storage.presign(thumb)
    summary.distance_m = distance
    return summary


@router.get("", response_model=list[SiteSummary], response_model_exclude_none=True)
def catalog(store: Store = Depends(deps.store), storage: Storage = Depends(deps.storage)):
    return [s for sid in store.site_ids() if (s := _summary(store, storage, sid))]


@router.get("/nearby", response_model=list[SiteSummary], response_model_exclude_none=True)
def nearby(lat: float = Query(ge=-90, le=90), lng: float = Query(ge=-180, le=180),
           radius_m: float = Query(default=5000, gt=0, le=50000),
           store: Store = Depends(deps.store), storage: Storage = Depends(deps.storage)):
    return [s for sid, dist in store.nearby(lat, lng, radius_m)
            if (s := _summary(store, storage, sid, round(dist, 1)))]


@router.get("/{site_id}/manifest")
def manifest(site_id: str, store: Store = Depends(deps.store), storage: Storage = Depends(deps.storage)):
    m = store.get_manifest(site_id)
    if m is None:
        raise HTTPException(status_code=404, detail="Site not found.")
    return presigned_manifest(m, storage)
