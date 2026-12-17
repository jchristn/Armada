from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment_environment import DeploymentEnvironment
from ...models.deployment_environment_upsert_request import DeploymentEnvironmentUpsertRequest


def _get_kwargs(
    id: str,
    *,
    body: DeploymentEnvironmentUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/environments/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> DeploymentEnvironment:
    if response.status_code == 200:
        response_200 = DeploymentEnvironment.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: DeploymentEnvironmentUpsertRequest,
) -> DeploymentEnvironment:
    """Update an environment

     Updates environment metadata for a vessel deployment target.

    Args:
        id (str): Environment ID (env_ prefix)
        body (DeploymentEnvironmentUpsertRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: DeploymentEnvironmentUpsertRequest,
) -> DeploymentEnvironment:
    """Update an environment

     Updates environment metadata for a vessel deployment target.

    Args:
        id (str): Environment ID (env_ prefix)
        body (DeploymentEnvironmentUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
