from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_note import BlackBoxNote
from ...models.black_box_note_add_request import BlackBoxNoteAddRequest


def _get_kwargs(
    id: str,
    *,
    body: BlackBoxNoteAddRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/notes".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxNote:
    if response.status_code == 200:
        response_200 = BlackBoxNote.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxNoteAddRequest,
) -> BlackBoxNote:
    """Add a note to a black box entry

     Adds a note (body 1 to 8000 characters; authorKind defaults to Operator). Briefs include the ten
    newest notes. 400 InvalidArgument for an empty or oversized body.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (BlackBoxNoteAddRequest):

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
    body: BlackBoxNoteAddRequest,
) -> BlackBoxNote:
    """Add a note to a black box entry

     Adds a note (body 1 to 8000 characters; authorKind defaults to Operator). Briefs include the ten
    newest notes. 400 InvalidArgument for an empty or oversized body.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (BlackBoxNoteAddRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
