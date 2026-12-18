from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_black_box_note import EnumerationResultOfBlackBoxNote
from ...models.get_blackbox_by_id_notes_order import GetBlackboxByIdNotesOrder
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetBlackboxByIdNotesOrder | Unset = UNSET,
) -> dict[str, Any]:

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
        "method": "get",
        "url": "/api/v1/blackbox/{id}/notes".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxNote:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxNote.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetBlackboxByIdNotesOrder | Unset = UNSET,
) -> EnumerationResultOfBlackBoxNote:
    """List the notes on a black box entry

     One page of the entry's notes (operator, agent, Ask Armada and system annotations, including the
    record of every recovery run), newest first. Page size 1 to 1000 (normalized), default 10.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (GetBlackboxByIdNotesOrder | Unset): CreatedDescending (default) or CreatedAscending

    """

    return client.call(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetBlackboxByIdNotesOrder | Unset = UNSET,
) -> EnumerationResultOfBlackBoxNote:
    """List the notes on a black box entry

     One page of the entry's notes (operator, agent, Ask Armada and system annotations, including the
    record of every recovery run), newest first. Page size 1 to 1000 (normalized), default 10.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (GetBlackboxByIdNotesOrder | Unset): CreatedDescending (default) or CreatedAscending

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )
