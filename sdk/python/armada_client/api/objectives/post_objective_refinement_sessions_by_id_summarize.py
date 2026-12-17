from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_refinement_summary_request import ObjectiveRefinementSummaryRequest
from ...models.objective_refinement_summary_response import ObjectiveRefinementSummaryResponse
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ObjectiveRefinementSummaryRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objective-refinement-sessions/{id}/summarize".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ObjectiveRefinementSummaryResponse:
    if response.status_code == 200:
        response_200 = ObjectiveRefinementSummaryResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveRefinementSummaryRequest | Unset = UNSET,
) -> ObjectiveRefinementSummaryResponse:
    """Summarize an objective refinement session

     Generates a structured objective summary from a selected or inferred assistant refinement message.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (ObjectiveRefinementSummaryRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveRefinementSummaryRequest | Unset = UNSET,
) -> ObjectiveRefinementSummaryResponse:
    """Summarize an objective refinement session

     Generates a structured objective summary from a selected or inferred assistant refinement message.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (ObjectiveRefinementSummaryRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
