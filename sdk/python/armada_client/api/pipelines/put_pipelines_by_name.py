from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.pipeline import Pipeline
from ...models.pipeline_input import PipelineInput


def _get_kwargs(
    name: str,
    *,
    body: PipelineInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/pipelines/{name}".format(
            name=quote(str(name), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Pipeline:
    if response.status_code == 200:
        response_200 = Pipeline.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
    body: PipelineInput,
) -> Pipeline:
    """Update a pipeline

     Updates an existing pipeline by name. Updating a composed pipeline as a person saves it into the
    catalog, renamed when Name is sent. MaxArchitectSlices (R17-5.2) is changed only when sent: null
    clears it so the size probe decides, 0 is unlimited, 1 to 50 caps the Architect. MaxParallelSlices
    (R17-5.14) is the same: null uses the server's MaxParallelSlices, 0 is no slice limit, 1 to 20
    limits how many disjoint slices run at once. Replaces stages if provided, keeping each stage member
    the caller omitted (Duty, Description, CaptainTarget, IsOptional, RequiresReview, ReviewDenyAction)
    from the stored stage matched by Id, Order or position with the same employee; an explicit null
    CaptainTarget clears it. Each stage may carry a CaptainTarget, and an invalid target is 400.

    Args:
        name (str): Pipeline name (e.g. WorkerOnly, FullPipeline)
        body (PipelineInput):

    """

    return client.call(
        _get_kwargs(
            name=name,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    name: str,
    *,
    client: ArmadaClient,
    body: PipelineInput,
) -> Pipeline:
    """Update a pipeline

     Updates an existing pipeline by name. Updating a composed pipeline as a person saves it into the
    catalog, renamed when Name is sent. MaxArchitectSlices (R17-5.2) is changed only when sent: null
    clears it so the size probe decides, 0 is unlimited, 1 to 50 caps the Architect. MaxParallelSlices
    (R17-5.14) is the same: null uses the server's MaxParallelSlices, 0 is no slice limit, 1 to 20
    limits how many disjoint slices run at once. Replaces stages if provided, keeping each stage member
    the caller omitted (Duty, Description, CaptainTarget, IsOptional, RequiresReview, ReviewDenyAction)
    from the stored stage matched by Id, Order or position with the same employee; an explicit null
    CaptainTarget clears it. Each stage may carry a CaptainTarget, and an invalid target is 400.

    Args:
        name (str): Pipeline name (e.g. WorkerOnly, FullPipeline)
        body (PipelineInput):

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
            body=body,
        ),
        _parse_response,
    )
