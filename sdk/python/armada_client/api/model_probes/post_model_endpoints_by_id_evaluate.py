from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.evaluate_captain_request import EvaluateCaptainRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.model_probe_run import ModelProbeRun
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EvaluateCaptainRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-endpoints/{id}/evaluate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ModelProbeRun:
    if response.status_code == 201:
        response_201 = ModelProbeRun.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EvaluateCaptainRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelProbeRun:
    """Evaluate a model endpoint

     Starts an Evaluate of a model endpoint through the API endpoint runtime (a transient captain that is
    never saved). Returns the queued run at once. Quick: any caller who can read the endpoint (GET
    /api/v1/model-endpoints/{id}); 404 otherwise. Full (probes, fixture battery through a captain that
    drives the endpoint, evaluator grading; see POST /api/v1/captains/{id}/evaluate): global admins and
    tenant admins only (403 otherwise).

    Args:
        id (str): Model endpoint ID (mep_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EvaluateCaptainRequest | Unset):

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
    body: EvaluateCaptainRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelProbeRun:
    """Evaluate a model endpoint

     Starts an Evaluate of a model endpoint through the API endpoint runtime (a transient captain that is
    never saved). Returns the queued run at once. Quick: any caller who can read the endpoint (GET
    /api/v1/model-endpoints/{id}); 404 otherwise. Full (probes, fixture battery through a captain that
    drives the endpoint, evaluator grading; see POST /api/v1/captains/{id}/evaluate): global admins and
    tenant admins only (403 otherwise).

    Args:
        id (str): Model endpoint ID (mep_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EvaluateCaptainRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
