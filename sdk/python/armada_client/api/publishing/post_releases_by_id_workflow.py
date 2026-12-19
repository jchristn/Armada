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
        "method": "post",
        "url": "/api/v1/releases/{id}/workflow".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseWorkflow:
    if response.status_code == 201:
        response_201 = ReleaseWorkflow.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ReleaseWorkflow:
    """Start a release's workflow

     Tenant admins. Starts the workflow that publishes, or pushes the tag that starts it, for exactly the
    version and commit a person approved. Pushing a tag that publishes is offered only where GitHub
    protects the release tags. Armada follows the run. Asking again for the same approval starts nothing
    twice.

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
    """Start a release's workflow

     Tenant admins. Starts the workflow that publishes, or pushes the tag that starts it, for exactly the
    version and commit a person approved. Pushing a tag that publishes is offered only where GitHub
    protects the release tags. Armada follows the run. Asking again for the same approval starts nothing
    twice.

    Args:
        id (str): Release ID (rel_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
