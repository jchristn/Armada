from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.cli_permission_decision_request import CliPermissionDecisionRequest
from ...models.cli_permission_request import CliPermissionRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: CliPermissionDecisionRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/cli-permissions/requests/{id}/decide".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CliPermissionRequest | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = CliPermissionRequest.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: CliPermissionDecisionRequest,
    idempotency_key: str | Unset = UNSET,
) -> CliPermissionRequest | IdempotentReplayNotice:
    """Decide a CLI permission request

     Allow once, allow and remember (also stores an allow rule; admins only), or deny a pending request;
    the waiting captain continues with the answer. Deciding requires a global admin or a tenant admin of
    the request's tenant, or the owner when Permissions.AllowOwnerApproval is on (403 otherwise). 409
    when the request is no longer pending.

    Args:
        id (str): Request ID (cpr_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CliPermissionDecisionRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: CliPermissionDecisionRequest,
    idempotency_key: str | Unset = UNSET,
) -> CliPermissionRequest | IdempotentReplayNotice:
    """Decide a CLI permission request

     Allow once, allow and remember (also stores an allow rule; admins only), or deny a pending request;
    the waiting captain continues with the answer. Deciding requires a global admin or a tenant admin of
    the request's tenant, or the owner when Permissions.AllowOwnerApproval is on (403 otherwise). 409
    when the request is no longer pending.

    Args:
        id (str): Request ID (cpr_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CliPermissionDecisionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
