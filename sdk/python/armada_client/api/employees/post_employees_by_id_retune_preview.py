from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.retune_preview import RetunePreview
from ...models.retune_request import RetuneRequest


def _get_kwargs(
    id: str,
    *,
    body: RetuneRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/retune/preview".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RetunePreview:
    if response.status_code == 200:
        response_200 = RetunePreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RetuneRequest,
) -> RetunePreview:
    """Preview a retune

     What a retune would do, without doing it: its classes, the diff, the origin the server derives, the
    evidence found, locked fields, an earlier revision it would bring back, its effect and the refusals.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RetuneRequest):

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
    body: RetuneRequest,
) -> RetunePreview:
    """Preview a retune

     What a retune would do, without doing it: its classes, the diff, the origin the server derives, the
    evidence found, locked fields, an earlier revision it would bring back, its effect and the refusals.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RetuneRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
