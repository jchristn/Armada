from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.cli_permission_rule import CliPermissionRule
from ...models.cli_permission_rule_input import CliPermissionRuleInput


def _get_kwargs(
    *,
    body: CliPermissionRuleInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/cli-permissions/rules",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CliPermissionRule:
    if response.status_code == 201:
        response_201 = CliPermissionRule.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CliPermissionRuleInput,
) -> CliPermissionRule:
    """Create a CLI permission rule

     Creates an allow or deny rule (admins). Pattern, Action, Scope (Global, Vessel, Captain), VesselId
    or CaptainId, Description; a global admin may set TenantId (omit for every tenant), a tenant admin's
    rules belong to their tenant. 400 for an invalid pattern.

    Args:
        body (CliPermissionRuleInput):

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
    body: CliPermissionRuleInput,
) -> CliPermissionRule:
    """Create a CLI permission rule

     Creates an allow or deny rule (admins). Pattern, Action, Scope (Global, Vessel, Captain), VesselId
    or CaptainId, Description; a global admin may set TenantId (omit for every tenant), a tenant admin's
    rules belong to their tenant. 400 for an invalid pattern.

    Args:
        body (CliPermissionRuleInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
