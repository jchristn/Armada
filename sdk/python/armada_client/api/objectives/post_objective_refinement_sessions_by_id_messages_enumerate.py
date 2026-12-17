from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_objective_refinement_message import EnumerationResultOfObjectiveRefinementMessage
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objective-refinement-sessions/{id}/messages/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfObjectiveRefinementMessage:
    if response.status_code == 200:
        response_200 = EnumerationResultOfObjectiveRefinementMessage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfObjectiveRefinementMessage:
    """Enumerate an objective refinement session's transcript

     One page of the session's messages, paged in the database: newest first (CreatedDescending, the
    default) or oldest first (CreatedAscending), by sequence with the id as the tie-break. TotalRecords
    is the transcript length. Paging comes from the JSON body (EnumerationQuery) or the querystring
    (maxResults 1 to 1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (EnumerationQuery | Unset):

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
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfObjectiveRefinementMessage:
    """Enumerate an objective refinement session's transcript

     One page of the session's messages, paged in the database: newest first (CreatedDescending, the
    default) or oldest first (CreatedAscending), by sequence with the id as the tie-break. TotalRecords
    is the transcript length. Paging comes from the JSON body (EnumerationQuery) or the querystring
    (maxResults 1 to 1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
