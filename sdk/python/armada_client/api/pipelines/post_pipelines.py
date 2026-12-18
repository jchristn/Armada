from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.pipeline import Pipeline
from ...models.pipeline_input import PipelineInput
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: PipelineInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/pipelines",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Pipeline:
    if response.status_code == 201:
        response_201 = Pipeline.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PipelineInput,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Pipeline:
    """Create a pipeline

     Creates a new pipeline with stages defining the employee workflow. A stage may carry a CaptainTarget
    (1.6.0: a captain, a login or a runtime with optional Model, Strategy and Strict); an invalid target
    is 400.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PipelineInput):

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
    body: PipelineInput,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Pipeline:
    """Create a pipeline

     Creates a new pipeline with stages defining the employee workflow. A stage may carry a CaptainTarget
    (1.6.0: a captain, a login or a runtime with optional Model, Strategy and Strict); an invalid target
    is 400.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PipelineInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
