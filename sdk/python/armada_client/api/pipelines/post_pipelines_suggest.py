from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.pipeline_suggest_request import PipelineSuggestRequest
from ...models.pipeline_suggestions import PipelineSuggestions


def _get_kwargs(
    *,
    body: PipelineSuggestRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/pipelines/suggest",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PipelineSuggestions:
    if response.status_code == 200:
        response_200 = PipelineSuggestions.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PipelineSuggestRequest,
) -> PipelineSuggestions:
    """Suggest pipelines for a piece of work

     Ranks the catalog's pipelines for a piece of work by how their voyages of the last 180 days did on
    similar work (by the words of the titles and descriptions). An employee's run is offered only the
    pipelines its ChoosePipeline authority names. Changes nothing.

    Args:
        body (PipelineSuggestRequest):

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
    body: PipelineSuggestRequest,
) -> PipelineSuggestions:
    """Suggest pipelines for a piece of work

     Ranks the catalog's pipelines for a piece of work by how their voyages of the last 180 days did on
    similar work (by the words of the titles and descriptions). An employee's run is offered only the
    pipelines its ChoosePipeline authority names. Changes nothing.

    Args:
        body (PipelineSuggestRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
