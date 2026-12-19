from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.remote_protection import RemoteProtection


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/remote-protection".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RemoteProtection:
    if response.status_code == 200:
        response_200 = RemoteProtection.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RemoteProtection:
    """Read a vessel's remote protection

     Asks GitHub whether anyone with push access can move the release branch, or move, delete or create a
    release tag. Findings says what is open and what to set. What cannot be read is Unknown, which is
    never ready to publish. Changes nothing on GitHub.

    Args:
        id (str): Vessel ID (vsl_ prefix)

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
) -> RemoteProtection:
    """Read a vessel's remote protection

     Asks GitHub whether anyone with push access can move the release branch, or move, delete or create a
    release tag. Findings says what is open and what to set. What cannot be read is Unknown, which is
    never ready to publish. Changes nothing on GitHub.

    Args:
        id (str): Vessel ID (vsl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
