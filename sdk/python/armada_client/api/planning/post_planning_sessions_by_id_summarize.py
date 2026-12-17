from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.planning_session_summary_request import PlanningSessionSummaryRequest
from ...models.planning_session_summary_response import PlanningSessionSummaryResponse
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: PlanningSessionSummaryRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/planning-sessions/{id}/summarize".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PlanningSessionSummaryResponse:
    if response.status_code == 200:
        response_200 = PlanningSessionSummaryResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: PlanningSessionSummaryRequest | Unset = UNSET,
) -> PlanningSessionSummaryResponse:
    """Summarize planning output into a dispatch draft

     Generates a server-owned dispatch draft from selected or inferred planning output without launching
    the voyage yet.

    Args:
        id (str): Planning session ID (psn_ prefix)
        body (PlanningSessionSummaryRequest | Unset):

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
    body: PlanningSessionSummaryRequest | Unset = UNSET,
) -> PlanningSessionSummaryResponse:
    """Summarize planning output into a dispatch draft

     Generates a server-owned dispatch draft from selected or inferred planning output without launching
    the voyage yet.

    Args:
        id (str): Planning session ID (psn_ prefix)
        body (PlanningSessionSummaryRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
