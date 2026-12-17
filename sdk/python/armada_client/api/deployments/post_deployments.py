from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment import Deployment
from ...models.deployment_upsert_request import DeploymentUpsertRequest


def _get_kwargs(
    *,
    body: DeploymentUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/deployments",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Deployment:
    if response.status_code == 201:
        response_201 = Deployment.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeploymentUpsertRequest,
) -> Deployment:
    """Create a deployment

     Creates a deployment record and executes it immediately when approval is not required.

    Args:
        body (DeploymentUpsertRequest):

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
    body: DeploymentUpsertRequest,
) -> Deployment:
    """Create a deployment

     Creates a deployment record and executes it immediately when approval is not required.

    Args:
        body (DeploymentUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
