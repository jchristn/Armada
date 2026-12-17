from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment import Deployment
from ...models.deployment_approval_body import DeploymentApprovalBody
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: DeploymentApprovalBody | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/deployments/{id}/approve".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: DeploymentApprovalBody | Unset = UNSET,
) -> Deployment:
    """Approve a deployment

     Approves a pending deployment and begins execution.

    Args:
        id (str): Deployment ID (dpl_ prefix)
        body (DeploymentApprovalBody | Unset):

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
    body: DeploymentApprovalBody | Unset = UNSET,
) -> Deployment:
    """Approve a deployment

     Approves a pending deployment and begins execution.

    Args:
        id (str): Deployment ID (dpl_ prefix)
        body (DeploymentApprovalBody | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
