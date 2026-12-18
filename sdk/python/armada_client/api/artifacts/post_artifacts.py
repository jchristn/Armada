from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.artifact import Artifact
from ...models.artifact_put_request import ArtifactPutRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ArtifactPutRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/artifacts",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Artifact | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = Artifact.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ArtifactPutRequest,
    idempotency_key: str | Unset = UNSET,
) -> Artifact | IdempotentReplayNotice:
    """Upload an artifact

     Stores a file. Send multipart/form-data with the part file (its file name and content type are used)
    and the optional fields Name, MediaType, MissionId, AttachTo, AttachToId and RetentionDays, or the
    same fields as JSON with Text or ContentBase64. The content is scanned by the redactor: a hit is 400
    SecretInContent with the rule. A size limit (artifact, lineage, or the tenant's storage entitlement)
    is 409 StorageLimitExceeded. A run uploads with its run token, for its own mission.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ArtifactPutRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ArtifactPutRequest,
    idempotency_key: str | Unset = UNSET,
) -> Artifact | IdempotentReplayNotice:
    """Upload an artifact

     Stores a file. Send multipart/form-data with the part file (its file name and content type are used)
    and the optional fields Name, MediaType, MissionId, AttachTo, AttachToId and RetentionDays, or the
    same fields as JSON with Text or ContentBase64. The content is scanned by the redactor: a hit is 400
    SecretInContent with the rule. A size limit (artifact, lineage, or the tenant's storage entitlement)
    is 409 StorageLimitExceeded. A run uploads with its run token, for its own mission.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ArtifactPutRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
