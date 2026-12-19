"""Upload a file as an artifact. Written by hand: the generated call takes JSON, and a file is better sent as a form."""

from typing import IO, Any

import httpx2

from .client import ArmadaClient
from .models import Artifact


def upload_artifact(
    client: ArmadaClient,
    name: str,
    content: bytes | IO[bytes],
    *,
    media_type: str | None = None,
    mission_id: str | None = None,
    retention_days: int | None = None,
) -> Artifact:
    """
    Store a file as an artifact.

    :param name: The file name the artifact gets.
    :param content: The bytes, or a file opened for reading in binary mode.
    :param media_type: The media type. Without it the Admiral takes it from the name.
    :param mission_id: The mission it belongs to and is attached to.
    :param retention_days: Delete it after this many days. Without it, it is kept.
    :raises ArmadaApiError: SecretInContent (400) when it holds a credential, StorageLimitExceeded (409) past a limit.
    """
    return client.call(_upload(name, content, media_type, mission_id, retention_days), _read)


async def upload_artifact_async(
    client: ArmadaClient,
    name: str,
    content: bytes | IO[bytes],
    *,
    media_type: str | None = None,
    mission_id: str | None = None,
    retention_days: int | None = None,
) -> Artifact:
    """The asynchronous form of upload_artifact."""
    body = content if isinstance(content, bytes) else content.read()
    return await client.call_async(_upload(name, body, media_type, mission_id, retention_days), _read)


def _upload(
    name: str, content: bytes | IO[bytes], media_type: str | None, mission_id: str | None, retention_days: int | None
) -> dict[str, Any]:
    fields = {"Name": name}
    if media_type is not None:
        fields["MediaType"] = media_type
    if mission_id is not None:
        fields["MissionId"] = mission_id
    if retention_days is not None:
        fields["RetentionDays"] = str(retention_days)
    return {"method": "post", "url": "/api/v1/artifacts", "data": fields, "files": {"file": (name, content)}}


def _read(response: httpx2.Response) -> Artifact:
    return Artifact.from_dict(response.json())
