from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError


def _get_kwargs(
    id: str,
    version: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/objectives/{id}/versions/{version}".format(
            id=quote(str(id), safe=""),
            version=quote(str(version), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> None:
    if response.status_code == 204:
        return None

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    version: str,
    *,
    client: ArmadaClient,
) -> None:
    """Take back a version of an objective

     The missions of the objective may no longer write this version. What landed stays.

    Args:
        id (str): Objective ID (obj_ prefix)
        version (str): The version

    """

    return client.call(
        _get_kwargs(
            id=id,
            version=version,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    version: str,
    *,
    client: ArmadaClient,
) -> None:
    """Take back a version of an objective

     The missions of the objective may no longer write this version. What landed stays.

    Args:
        id (str): Objective ID (obj_ prefix)
        version (str): The version

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            version=version,
        ),
        _parse_response,
    )
