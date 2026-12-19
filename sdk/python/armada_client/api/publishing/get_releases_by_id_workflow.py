from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_workflow import ReleaseWorkflow


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/releases/{id}/workflow".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseWorkflow:
    if response.status_code == 200:
        response_200 = ReleaseWorkflow.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ReleaseWorkflow:
    """Get a release's workflow

     The workflow that publishes a release, where the vessel says a workflow does: its run, its state and
    the approval it rests on.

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
) -> ReleaseWorkflow:
    """Get a release's workflow

     The workflow that publishes a release, where the vessel says a workflow does: its run, its state and
    the approval it rests on.

    Args:
        id (str): Release ID (rel_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
