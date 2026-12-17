from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_usage import RuntimeLoginUsage


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtime-logins/{id}/usage".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginUsage:
    if response.status_code == 200:
        response_200 = RuntimeLoginUsage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RuntimeLoginUsage:
    """Get usage for a runtime login

     Latest usage snapshot for each account the login's bound captains report (five-hour, weekly and
    model windows, band, freshness). Empty when nothing was captured yet.

    Args:
        id (str): Runtime login ID (rlg_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> RuntimeLoginUsage:
    """Get usage for a runtime login

     Latest usage snapshot for each account the login's bound captains report (five-hour, weekly and
    model windows, band, freshness). Empty when nothing was captured yet.

    Args:
        id (str): Runtime login ID (rlg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
