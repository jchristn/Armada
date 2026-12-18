from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.move_preview import MovePreview
from ...models.move_request import MoveRequest


def _get_kwargs(
    id: str,
    *,
    body: MoveRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/move/preview".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> MovePreview:
    if response.status_code == 200:
        response_200 = MovePreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: MoveRequest,
) -> MovePreview:
    """Preview a move

     What moving the employee would do, without doing it: where it goes, how many move with it, the
    authority they would lose and why it would be refused.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (MoveRequest):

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
    body: MoveRequest,
) -> MovePreview:
    """Preview a move

     What moving the employee would do, without doing it: where it goes, how many move with it, the
    authority they would lose and why it would be refused.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (MoveRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
