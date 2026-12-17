from io import BytesIO
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...types import File


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/backup",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> File:
    if response.status_code == 200:
        response_200 = File(payload=BytesIO(response.content))

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> File:
    """Download backup

    Creates and streams a ZIP backup of the database and settings.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> File:
    """Download backup

    Creates and streams a ZIP backup of the database and settings.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
