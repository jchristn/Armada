from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.retire_preview import RetirePreview
from ...models.retire_request import RetireRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RetireRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/retire/preview".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RetirePreview:
    if response.status_code == 200:
        response_200 = RetirePreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RetireRequest | Unset = UNSET,
) -> RetirePreview:
    """Preview a retirement

     What retiring the employee would do, without doing it: who takes its direct reports, the missions
    and inbox items it still holds, and the authority that stops with it.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RetireRequest | Unset):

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
    body: RetireRequest | Unset = UNSET,
) -> RetirePreview:
    """Preview a retirement

     What retiring the employee would do, without doing it: who takes its direct reports, the missions
    and inbox items it still holds, and the authority that stops with it.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RetireRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
