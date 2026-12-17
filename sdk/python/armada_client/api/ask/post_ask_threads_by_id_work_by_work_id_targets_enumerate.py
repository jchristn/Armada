from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_ask_work_target_snapshot import EnumerationResultOfAskWorkTargetSnapshot
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    work_id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/work/{work_id}/targets/enumerate".format(
            id=quote(str(id), safe=""),
            work_id=quote(str(work_id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfAskWorkTargetSnapshot:
    if response.status_code == 200:
        response_200 = EnumerationResultOfAskWorkTargetSnapshot.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfAskWorkTargetSnapshot:
    """Enumerate a tracked fleet action run's targets

     One page of the target rows of a tracked fleet action run (one per vessel, by vessel name then id),
    paged in the database. Other work types are 400. Paging comes from the JSON body (EnumerationQuery)
    or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        id (str): Thread ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            work_id=work_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfAskWorkTargetSnapshot:
    """Enumerate a tracked fleet action run's targets

     One page of the target rows of a tracked fleet action run (one per vessel, by vessel name then id),
    paged in the database. Other work types are 400. Paging comes from the JSON body (EnumerationQuery)
    or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        id (str): Thread ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            work_id=work_id,
            body=body,
        ),
        _parse_response,
    )
