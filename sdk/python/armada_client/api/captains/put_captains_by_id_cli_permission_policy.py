from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain import Captain
from ...models.cli_permission_policy_update_request import CliPermissionPolicyUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: CliPermissionPolicyUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/captains/{id}/cli-permission-policy".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Captain:
    if response.status_code == 200:
        response_200 = Captain.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: CliPermissionPolicyUpdateRequest,
) -> Captain:
    """Set a captain's CLI tool permission policy

     Sets (Refuse, ApproveInArmada, Bypass) or clears (null) the captain's CliPermissionPolicy. Requires
    a global admin or a tenant admin of the captain's tenant. Bypass runs the CLI with its permission-
    bypass flag. Captain create accepts CliPermissionPolicy; captain update keeps the stored policy.

    Args:
        id (str): Captain ID (cpt_ prefix)
        body (CliPermissionPolicyUpdateRequest):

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
    body: CliPermissionPolicyUpdateRequest,
) -> Captain:
    """Set a captain's CLI tool permission policy

     Sets (Refuse, ApproveInArmada, Bypass) or clears (null) the captain's CliPermissionPolicy. Requires
    a global admin or a tenant admin of the captain's tenant. Bypass runs the CLI with its permission-
    bypass flag. Captain create accepts CliPermissionPolicy; captain update keeps the stored policy.

    Args:
        id (str): Captain ID (cpt_ prefix)
        body (CliPermissionPolicyUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
