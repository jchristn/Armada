from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_refinement_apply_request import ObjectiveRefinementApplyRequest
from ...models.objective_refinement_apply_response import ObjectiveRefinementApplyResponse
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ObjectiveRefinementApplyRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objective-refinement-sessions/{id}/apply".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ObjectiveRefinementApplyResponse:
    if response.status_code == 200:
        response_200 = ObjectiveRefinementApplyResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveRefinementApplyRequest | Unset = UNSET,
) -> ObjectiveRefinementApplyResponse:
    """Apply an objective refinement summary

     Summarizes the refinement transcript and applies the resulting summary back to the linked objective.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (ObjectiveRefinementApplyRequest | Unset):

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
    body: ObjectiveRefinementApplyRequest | Unset = UNSET,
) -> ObjectiveRefinementApplyResponse:
    """Apply an objective refinement summary

     Summarizes the refinement transcript and applies the resulting summary back to the linked objective.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (ObjectiveRefinementApplyRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
