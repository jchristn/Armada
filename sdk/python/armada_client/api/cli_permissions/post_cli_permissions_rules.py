from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.cli_permission_rule import CliPermissionRule
from ...models.cli_permission_rule_input import CliPermissionRuleInput
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: CliPermissionRuleInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/cli-permissions/rules",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CliPermissionRule | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = CliPermissionRule.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CliPermissionRuleInput,
    idempotency_key: str | Unset = UNSET,
) -> CliPermissionRule | IdempotentReplayNotice:
    """Create a CLI permission rule

     Creates an allow or deny rule (admins). Pattern, Action, Scope (Global, Vessel, Captain, Employee),
    VesselId, CaptainId or EmployeeId, Description; a global admin may set TenantId (omit for every
    tenant), a tenant admin's rules belong to their tenant. 400 for an invalid pattern.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CliPermissionRuleInput):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: CliPermissionRuleInput,
    idempotency_key: str | Unset = UNSET,
) -> CliPermissionRule | IdempotentReplayNotice:
    """Create a CLI permission rule

     Creates an allow or deny rule (admins). Pattern, Action, Scope (Global, Vessel, Captain, Employee),
    VesselId, CaptainId or EmployeeId, Description; a global admin may set TenantId (omit for every
    tenant), a tenant admin's rules belong to their tenant. 400 for an invalid pattern.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CliPermissionRuleInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
