from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment_query import DeploymentQuery
from ...models.enumeration_result_of_deployment import EnumerationResultOfDeployment
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: DeploymentQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/deployments/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfDeployment:
    if response.status_code == 200:
        response_200 = EnumerationResultOfDeployment.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeploymentQuery | Unset = UNSET,
) -> EnumerationResultOfDeployment:
    """Enumerate deployments

     Paginated deployment enumeration using a JSON body and optional querystring overrides.

    Args:
        body (DeploymentQuery | Unset):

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
    body: DeploymentQuery | Unset = UNSET,
) -> EnumerationResultOfDeployment:
    """Enumerate deployments

     Paginated deployment enumeration using a JSON body and optional querystring overrides.

    Args:
        body (DeploymentQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
