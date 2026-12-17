from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_ask_message_tool_call import EnumerationResultOfAskMessageToolCall
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    message_id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/ask/threads/{id}/messages/{message_id}/tool-calls/enumerate".format(
            id=quote(str(id), safe=""),
            message_id=quote(str(message_id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfAskMessageToolCall:
    if response.status_code == 200:
        response_200 = EnumerationResultOfAskMessageToolCall.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    message_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfAskMessageToolCall:
    """Enumerate a message's tool calls

     One page of the tool calls the captain made while writing one message, paged in the database: newest
    first (CreatedDescending, the default) or the order they were made in (CreatedAscending), id as the
    tie-break. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to
    1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Thread ID (ath_ prefix)
        message_id (str): Message ID (amg_ prefix)
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            message_id=message_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    message_id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfAskMessageToolCall:
    """Enumerate a message's tool calls

     One page of the tool calls the captain made while writing one message, paged in the database: newest
    first (CreatedDescending, the default) or the order they were made in (CreatedAscending), id as the
    tie-break. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to
    1000, default 10, skip, continuationToken, order).

    Args:
        id (str): Thread ID (ath_ prefix)
        message_id (str): Message ID (amg_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            message_id=message_id,
            body=body,
        ),
        _parse_response,
    )
