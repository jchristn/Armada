import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_outward_post import EnumerationResultOfOutwardPost
from ...models.get_outward_posts_order import GetOutwardPostsOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    order: GetOutwardPostsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["releaseId"] = release_id

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    json_created_after: str | Unset = UNSET
    if not isinstance(created_after, Unset):
        json_created_after = utc_text(created_after)
    params["createdAfter"] = json_created_after

    json_created_before: str | Unset = UNSET
    if not isinstance(created_before, Unset):
        json_created_before = utc_text(created_before)
    params["createdBefore"] = json_created_before

    params["status"] = status

    params["vesselId"] = vessel_id

    params["missionId"] = mission_id

    params["employee"] = employee

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/outward-posts",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfOutwardPost:
    if response.status_code == 200:
        response_200 = EnumerationResultOfOutwardPost.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    order: GetOutwardPostsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
) -> EnumerationResultOfOutwardPost:
    """List outward posts

     Posts made where outsiders read, newest first: where, the text as it was sent, its hash, the link
    and who wrote it. status is a state.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        release_id (str | Unset): Only those of one release (rel_ prefix)
        order (GetOutwardPostsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        vessel_id (str | Unset): Filter: vesselId
        mission_id (str | Unset): Filter: missionId
        employee (str | Unset): Filter: employee

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            release_id=release_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
            vessel_id=vessel_id,
            mission_id=mission_id,
            employee=employee,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    release_id: str | Unset = UNSET,
    order: GetOutwardPostsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    employee: str | Unset = UNSET,
) -> EnumerationResultOfOutwardPost:
    """List outward posts

     Posts made where outsiders read, newest first: where, the text as it was sent, its hash, the link
    and who wrote it. status is a state.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        release_id (str | Unset): Only those of one release (rel_ prefix)
        order (GetOutwardPostsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        vessel_id (str | Unset): Filter: vesselId
        mission_id (str | Unset): Filter: missionId
        employee (str | Unset): Filter: employee

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            release_id=release_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
            vessel_id=vessel_id,
            mission_id=mission_id,
            employee=employee,
        ),
        _parse_response,
    )
