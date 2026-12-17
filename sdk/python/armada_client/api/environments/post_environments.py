from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment_environment import DeploymentEnvironment
from ...models.deployment_environment_upsert_request import DeploymentEnvironmentUpsertRequest


def _get_kwargs(
    *,
    body: DeploymentEnvironmentUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/environments",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> DeploymentEnvironment:
    if response.status_code == 201:
        response_201 = DeploymentEnvironment.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeploymentEnvironmentUpsertRequest,
) -> DeploymentEnvironment:
    """Create an environment

     Creates a first-class deployment environment for a vessel.

    Args:
        body (DeploymentEnvironmentUpsertRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: DeploymentEnvironmentUpsertRequest,
) -> DeploymentEnvironment:
    """Create an environment

     Creates a first-class deployment environment for a vessel.

    Args:
        body (DeploymentEnvironmentUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
