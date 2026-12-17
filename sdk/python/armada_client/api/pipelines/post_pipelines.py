from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.pipeline import Pipeline
from ...models.pipeline_input import PipelineInput


def _get_kwargs(
    *,
    body: PipelineInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/pipelines",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Pipeline:
    if response.status_code == 201:
        response_201 = Pipeline.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PipelineInput,
) -> Pipeline:
    """Create a pipeline

     Creates a new pipeline with stages defining the employee workflow. A stage may carry a CaptainTarget
    (1.6.0: a captain, a login or a runtime with optional Model, Strategy and Strict); an invalid target
    is 400.

    Args:
        body (PipelineInput):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: PipelineInput,
) -> Pipeline:
    """Create a pipeline

     Creates a new pipeline with stages defining the employee workflow. A stage may carry a CaptainTarget
    (1.6.0: a captain, a login or a runtime with optional Model, Strategy and Strict); an invalid target
    is 400.

    Args:
        body (PipelineInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
