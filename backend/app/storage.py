"""S3 (or MinIO) access. The bucket is private; clients only ever get short-lived presigned URLs."""
from __future__ import annotations

import boto3
from botocore.config import Config
from botocore.exceptions import ClientError

from .config import Settings


def site_prefix(site_id: str) -> str:
    return f"sites/{site_id}/"


class Storage:
    def __init__(self, settings: Settings, client=None, presign_client=None):
        self.bucket = settings.s3_bucket
        self.ttl = settings.presign_ttl_seconds
        cfg = Config(signature_version="s3v4", s3={"addressing_style": "path"})
        self.client = client or boto3.client(
            "s3", region_name=settings.aws_region, endpoint_url=settings.s3_endpoint_url or None, config=cfg)
        # Presigned URLs must use the address the phone can reach (MinIO's public URL locally).
        self.presign_client = presign_client or (
            boto3.client("s3", region_name=settings.aws_region,
                         endpoint_url=settings.s3_public_endpoint_url or settings.s3_endpoint_url or None, config=cfg)
            if settings.s3_public_endpoint_url else self.client)

    def ensure_bucket(self) -> None:
        try:
            self.client.head_bucket(Bucket=self.bucket)
        except ClientError:
            self.client.create_bucket(Bucket=self.bucket, **(
                {"CreateBucketConfiguration": {"LocationConstraint": self.client.meta.region_name}}
                if self.client.meta.region_name not in (None, "us-east-1") else {}))

    def put(self, key: str, data: bytes, content_type: str) -> None:
        self.client.put_object(Bucket=self.bucket, Key=key, Body=data, ContentType=content_type)

    def size(self, key: str) -> int | None:
        try:
            return int(self.client.head_object(Bucket=self.bucket, Key=key)["ContentLength"])
        except ClientError:
            return None

    def presign(self, key: str) -> str:
        return self.presign_client.generate_presigned_url(
            "get_object", Params={"Bucket": self.bucket, "Key": key}, ExpiresIn=self.ttl)
