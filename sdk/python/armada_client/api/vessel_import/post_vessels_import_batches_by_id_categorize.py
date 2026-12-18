from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.vessel_import_batch import VesselImportBatch
from ...models.vessel_import_categorization_request import VesselImportCategorizationRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: VesselImportCategorizationRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/import/batches/{id}/categorize".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | VesselImportBatch:
    if response.status_code == 202:
        response_202 = VesselImportBatch.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: VesselImportCategorizationRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselImportBatch:
    """Run or retry fleet categorization

     Starts a FleetCategorization job for a batch whose import finished: a captain analyzes the batch's
    selected vessels and recommends fleets. Omitted fields (captainId, prompt, applyAutomatically) reuse
    the batch's previous run, so an empty body retries it. Returns 202 with the batch
    (categorizationStatus Pending, categorizationJobId set). Requires TenantAdmin.

    Args:
        id (str): Batch ID (vib_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselImportCategorizationRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: VesselImportCategorizationRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselImportBatch:
    """Run or retry fleet categorization

     Starts a FleetCategorization job for a batch whose import finished: a captain analyzes the batch's
    selected vessels and recommends fleets. Omitted fields (captainId, prompt, applyAutomatically) reuse
    the batch's previous run, so an empty body retries it. Returns 202 with the batch
    (categorizationStatus Pending, categorizationJobId set). Requires TenantAdmin.

    Args:
        id (str): Batch ID (vib_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselImportCategorizationRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
