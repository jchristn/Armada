from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_planning_session import EnumerationResultOfPlanningSession
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/planning-sessions/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfPlanningSession:
    if response.status_code == 200:
        response_200 = EnumerationResultOfPlanningSession.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfPlanningSession:
    """Enumerate planning sessions

     One page of the planning sessions visible to the caller, paged in the database: most recently
    updated first (CreatedDescending, the default) or least recently updated first (CreatedAscending),
    id as the tie-break. Filters: status, captainId, vesselId, fleetId, createdAfter, createdBefore; a
    global admin may narrow with tenantId and userId, a tenant admin with userId. Paging and filters
    come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10,
    skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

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
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfPlanningSession:
    """Enumerate planning sessions

     One page of the planning sessions visible to the caller, paged in the database: most recently
    updated first (CreatedDescending, the default) or least recently updated first (CreatedAscending),
    id as the tie-break. Filters: status, captainId, vesselId, fleetId, createdAfter, createdBefore; a
    global admin may narrow with tenantId and userId, a tenant admin with userId. Paging and filters
    come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10,
    skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
