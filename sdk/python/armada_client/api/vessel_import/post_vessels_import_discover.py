from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.vessel_discovery_request import VesselDiscoveryRequest
from ...models.vessel_import_discover_response import VesselImportDiscoverResponse
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: VesselDiscoveryRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/import/discover",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | VesselImportDiscoverResponse:
    if response.status_code == 200:
        response_200 = VesselImportDiscoverResponse.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = VesselImportDiscoverResponse.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VesselDiscoveryRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselImportDiscoverResponse:
    """Discover vessel import candidates

     Scans the given directories and roots on the Admiral host for git repositories and persists the
    result as an import batch in status Discovered. Creates no vessels. With runInBackground=true the
    request is validated, the batch is created in status Discovering, and the scan runs as a
    VesselDiscovery job (202 with jobId); poll the batch until it is Discovered or Failed. Requires
    TenantAdmin.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselDiscoveryRequest):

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
    body: VesselDiscoveryRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselImportDiscoverResponse:
    """Discover vessel import candidates

     Scans the given directories and roots on the Admiral host for git repositories and persists the
    result as an import batch in status Discovered. Creates no vessels. With runInBackground=true the
    request is validated, the batch is created in status Discovering, and the scan runs as a
    VesselDiscovery job (202 with jobId); poll the batch until it is Discovered or Failed. Requires
    TenantAdmin.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselDiscoveryRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
