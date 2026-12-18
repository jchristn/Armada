from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.tenant_create_request import TenantCreateRequest
from ...models.tenant_create_result import TenantCreateResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: TenantCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/tenants",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | TenantCreateResult:
    if response.status_code == 201:
        response_201 = TenantCreateResult.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TenantCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TenantCreateResult:
    """Create tenant (admin only)

     Creates a tenant and seeds its tenant admin admin@armada. Pass AdminPassword to set that account's
    password; otherwise a random password is generated and returned once as AdminPassword in the
    response. With Owner (2.0.0: Email, FirstName, LastName, Password) the owner is created as tenant
    admin instead of admin@armada, with CreateCredential also the owner's first credential (bearer token
    returned once in Credential); tenant, owner and credential are created as one unit. An Idempotency-
    Key header (1 to 128 characters) makes a repeat within 24 hours return the first 201 response and
    create nothing; the same key with a different body is 409. 409 when the owner's email is taken.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TenantCreateRequest):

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
    body: TenantCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TenantCreateResult:
    """Create tenant (admin only)

     Creates a tenant and seeds its tenant admin admin@armada. Pass AdminPassword to set that account's
    password; otherwise a random password is generated and returned once as AdminPassword in the
    response. With Owner (2.0.0: Email, FirstName, LastName, Password) the owner is created as tenant
    admin instead of admin@armada, with CreateCredential also the owner's first credential (bearer token
    returned once in Credential); tenant, owner and credential are created as one unit. An Idempotency-
    Key header (1 to 128 characters) makes a repeat within 24 hours return the first 201 response and
    create nothing; the same key with a different body is 409. 409 when the owner's email is taken.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TenantCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
