from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.success_result import SuccessResult


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/account/session",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> SuccessResult:
    if response.status_code == 200:
        response_200 = SuccessResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Sign out

    Ends the session of the request, and its elevation.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Sign out

    Ends the session of the request, and its elevation.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
