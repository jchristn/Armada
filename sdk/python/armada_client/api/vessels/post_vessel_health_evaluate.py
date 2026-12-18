from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.vessel_health_evaluate_request import VesselHealthEvaluateRequest
from ...models.vessel_health_evaluation_start import VesselHealthEvaluationStart
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: VesselHealthEvaluateRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessel-health/evaluate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | VesselHealthEvaluationStart:
    if response.status_code == 202:
        response_202 = VesselHealthEvaluationStart.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VesselHealthEvaluateRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselHealthEvaluationStart:
    """Evaluate vessel health

     Starts a background evaluation job (kind Report) for the given vessels, a fleet, or every active
    vessel. Returns 202 with the job id, or 409 with the running job's id when an evaluation is already
    running for the tenant. Manual evaluations force dependency checks unless force is false. Poll GET
    /api/v1/jobs/{jobId}; cancel with POST /api/v1/jobs/{jobId}/cancel.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselHealthEvaluateRequest | Unset):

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
    body: VesselHealthEvaluateRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselHealthEvaluationStart:
    """Evaluate vessel health

     Starts a background evaluation job (kind Report) for the given vessels, a fleet, or every active
    vessel. Returns 202 with the job id, or 409 with the running job's id when an evaluation is already
    running for the tenant. Manual evaluations force dependency checks unless force is false. Poll GET
    /api/v1/jobs/{jobId}; cancel with POST /api/v1/jobs/{jobId}/cancel.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselHealthEvaluateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
