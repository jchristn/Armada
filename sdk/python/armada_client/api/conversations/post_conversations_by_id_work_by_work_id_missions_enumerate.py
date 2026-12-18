from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_tracked_work_mission_snapshot import EnumerationResultOfTrackedWorkMissionSnapshot
from ...models.post_conversations_by_id_work_by_work_id_missions_enumerate_order import (
    PostConversationsByIdWorkByWorkIdMissionsEnumerateOrder,
)
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    work_id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostConversationsByIdWorkByWorkIdMissionsEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/work/{work_id}/missions/enumerate".format(
            id=quote(str(id), safe=""),
            work_id=quote(str(work_id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTrackedWorkMissionSnapshot:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTrackedWorkMissionSnapshot.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostConversationsByIdWorkByWorkIdMissionsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfTrackedWorkMissionSnapshot:
    """Enumerate a tracked work item's missions

     One page of the mission rows of tracked work (a voyage's missions, or the one mission of mission
    work), paged in the database: newest first (CreatedDescending, the default) or creation order
    (CreatedAscending). A fleet action run has targets instead (400 here). Paging comes from the JSON
    body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken, order).

    Args:
        id (str): Conversation ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostConversationsByIdWorkByWorkIdMissionsEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            work_id=work_id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostConversationsByIdWorkByWorkIdMissionsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfTrackedWorkMissionSnapshot:
    """Enumerate a tracked work item's missions

     One page of the mission rows of tracked work (a voyage's missions, or the one mission of mission
    work), paged in the database: newest first (CreatedDescending, the default) or creation order
    (CreatedAscending). A fleet action run has targets instead (400 here). Paging comes from the JSON
    body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken, order).

    Args:
        id (str): Conversation ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostConversationsByIdWorkByWorkIdMissionsEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            work_id=work_id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )
