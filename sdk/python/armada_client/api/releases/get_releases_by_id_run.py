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
        "method": "get",
        "url": "/api/v1/releases/{id}/run".format(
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
    """Get how a release stands

     The stage and state of a release that runs in the pipeline, what it waits for, its version, commit
    and packages with their hashes, and the missions of its stages.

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
    """Get how a release stands

     The stage and state of a release that runs in the pipeline, what it waits for, its version, commit
    and packages with their hashes, and the missions of its stages.

    Args:
        id (str): Release ID (rel_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
