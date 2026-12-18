from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.pipeline_compose_request import PipelineComposeRequest
from ...models.pipeline_composition import PipelineComposition
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: PipelineComposeRequest,
    preview: str | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    params: dict[str, Any] = {}

    params["preview"] = preview

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/pipelines/compose",
        "params": params,
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | PipelineComposition:
    if response.status_code == 200:
        response_200 = PipelineComposition.from_dict(response.json())

        return response_200

    if response.status_code == 201:
        response_201 = PipelineComposition.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PipelineComposeRequest,
    preview: str | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | PipelineComposition:
    """Compose a pipeline for one voyage

     Checks a stage list against the composition policy and stores it as a composed pipeline: at most 12
    stages, a verifying duty held by an independent employee after the last work stage, no duty twice
    without a work stage between, and every stage an employee or duty that can be reached. A composed
    pipeline is not listed in the catalog; dispatch one voyage with its id. The policy runs again when
    the voyage is created. A person saves it into the catalog by updating it. With preview=true nothing
    is stored and the objections are returned. An employee's run needs the ChoosePipeline authority for
    any pipeline.

    Args:
        preview (str | Unset): true to check without storing
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PipelineComposeRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            preview=preview,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: PipelineComposeRequest,
    preview: str | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | PipelineComposition:
    """Compose a pipeline for one voyage

     Checks a stage list against the composition policy and stores it as a composed pipeline: at most 12
    stages, a verifying duty held by an independent employee after the last work stage, no duty twice
    without a work stage between, and every stage an employee or duty that can be reached. A composed
    pipeline is not listed in the catalog; dispatch one voyage with its id. The policy runs again when
    the voyage is created. A person saves it into the catalog by updating it. With preview=true nothing
    is stored and the objections are returned. An employee's run needs the ChoosePipeline authority for
    any pipeline.

    Args:
        preview (str | Unset): true to check without storing
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (PipelineComposeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            preview=preview,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
