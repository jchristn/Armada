from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    successor_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["successorId"] = successor_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/executives/{id}".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee:
    if response.status_code == 200:
        response_200 = Employee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    successor_id: str | Unset = UNSET,
) -> Employee:
    """Retire an executive

     Retires the executive. Its record and its conversations stay, and take no more messages. Its direct
    reports move to the successor. The built-in executive cannot be retired.

    Args:
        id (str): Executive ID (emp_ prefix)
        successor_id (str | Unset): Employee that takes over the direct reports

    """

    return client.call(
        _get_kwargs(
            id=id,
            successor_id=successor_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    successor_id: str | Unset = UNSET,
) -> Employee:
    """Retire an executive

     Retires the executive. Its record and its conversations stay, and take no more messages. Its direct
    reports move to the successor. The built-in executive cannot be retired.

    Args:
        id (str): Executive ID (emp_ prefix)
        successor_id (str | Unset): Employee that takes over the direct reports

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            successor_id=successor_id,
        ),
        _parse_response,
    )
