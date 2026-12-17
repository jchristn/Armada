from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_objective_refinement_session import EnumerationResultOfObjectiveRefinementSession
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/backlog/{id}/refinement-sessions/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfObjectiveRefinementSession:
    if response.status_code == 200:
        response_200 = EnumerationResultOfObjectiveRefinementSession.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfObjectiveRefinementSession:
    """Enumerate refinement sessions for a backlog item

     One page of the refinement sessions of one backlog item, paged in the database: most recently
    updated first (CreatedDescending, the default) or least recently updated first (CreatedAscending),
    id as the tie-break. Filters: status, captainId, vesselId, createdAfter, createdBefore; a global
    admin may narrow with tenantId and userId, a tenant admin with userId. Paging and filters come from
    the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken).

    Args:
        id (str): Objective ID (obj_ prefix)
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
) -> EnumerationResultOfObjectiveRefinementSession:
    """Enumerate refinement sessions for a backlog item

     One page of the refinement sessions of one backlog item, paged in the database: most recently
    updated first (CreatedDescending, the default) or least recently updated first (CreatedAscending),
    id as the tie-break. Filters: status, captainId, vesselId, createdAfter, createdBefore; a global
    admin may narrow with tenantId and userId, a tenant admin with userId. Paging and filters come from
    the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken).

    Args:
        id (str): Objective ID (obj_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
