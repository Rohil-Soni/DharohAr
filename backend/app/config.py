from functools import lru_cache

from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """Server settings from the environment / backend/.env. Secrets never have real defaults."""

    model_config = SettingsConfigDict(env_file=".env", extra="ignore")

    redis_url: str = "redis://localhost:6379/0"

    s3_bucket: str = "dharohar-content"
    aws_region: str = "ap-south-1"
    s3_endpoint_url: str | None = None
    s3_public_endpoint_url: str | None = None
    presign_ttl_seconds: int = 900

    tts_provider: str = "none"  # none | polly
    polly_region: str = "ap-south-1"
    polly_voice: str = "Kajal"

    admin_api_key: str = ""
    rate_limit_per_minute: int = 60
    trust_proxy: bool = False

    anthropic_api_key: str = ""


@lru_cache
def get_settings() -> Settings:
    return Settings()
