from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment import Deployment


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/deployments/{id}/verify".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Deployment:
    if response.status_code == 200:
        response_200 = Deployment.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Deployment:
    """Run post-deploy verification

     Re-runs smoke, health, and deployment-verification steps for an existing deployment.

    Args:
        id (str): Deployment ID (dpl_ prefix)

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
) -> Deployment:
    """Run post-deploy verification

     Re-runs smoke, health, and deployment-verification steps for an existing deployment.

    Args:
        id (str): Deployment ID (dpl_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
