"""Per-IP rate limit: ratelimit:<ip>:<minute> counter with a 60 s TTL."""
from __future__ import annotations

import redis
from fastapi import Request
from fastapi.responses import JSONResponse
from starlette.middleware.base import BaseHTTPMiddleware

EXEMPT = {"/v1/health"}


def client_ip(request: Request, trust_proxy: bool) -> str:
    if trust_proxy:
        forwarded = request.headers.get("x-forwarded-for")
        if forwarded:
            return forwarded.split(",")[0].strip()
    return request.client.host if request.client else "unknown"


class RateLimitMiddleware(BaseHTTPMiddleware):
    async def dispatch(self, request: Request, call_next):
        if request.url.path in EXEMPT:
            return await call_next(request)
        state = request.app.state
        try:
            count = state.store.hit(client_ip(request, state.settings.trust_proxy))
        except redis.RedisError:
            return await call_next(request)  # fail open: Redis trouble shouldn't take the API down
        if count > state.settings.rate_limit_per_minute:
            return JSONResponse({"detail": "Too many requests. Try again in a minute."}, status_code=429,
                                headers={"Retry-After": "60"})
        return await call_next(request)
