from fastapi import APIRouter, Depends
from fastapi.responses import JSONResponse

from .. import deps
from ..store import Store

router = APIRouter()


@router.get("/v1/health")
def health(store: Store = Depends(deps.store)):
    ok = store.ping()
    return JSONResponse({"status": "ok" if ok else "degraded", "redis": ok}, status_code=200 if ok else 503)
