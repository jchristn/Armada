from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_run import ReleaseRun


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseRun:
    if response.status_code == 200:
        response_200 = ReleaseRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ReleaseRun:
    """Cancel a release

     Ends a release and frees the versions it never pushed. What is published stays: see withdraw. 409
    while a push began and its registry has not answered.

    Args:
        id (str): Release ID (rel_ prefix)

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
) -> ReleaseRun:
    """Cancel a release

     Ends a release and frees the versions it never pushed. What is published stays: see withdraw. 409
    while a push began and its registry has not answered.

    Args:
        id (str): Release ID (rel_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
