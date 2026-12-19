from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.secret_grant import SecretGrant
from ...models.secret_grant_request import SecretGrantRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: SecretGrantRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/secret-grants",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | SecretGrant:
    if response.status_code == 201:
        response_201 = SecretGrant.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SecretGrantRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | SecretGrant:
    """Grant a secret

     A tenant admin's act from an elevated session: no token grants a secret. The grantee is an employee,
    a tool server the employee holds, or a workflow profile (for checks people start). Scopes name at
    least one vessel, or * for every vessel; a registry key also names a registry. DeliveryMode
    EnvironmentVariable or File sets VariableName for the run alone; Brokered keeps the value with
    Armada. HarborId lets a value that the Admiral stores be sent to that Harbor. A remote employee is
    refused. Every grant ends with the one it was passed down from. Refused through the remote-access
    Proxy.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (SecretGrantRequest):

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
    body: SecretGrantRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | SecretGrant:
    """Grant a secret

     A tenant admin's act from an elevated session: no token grants a secret. The grantee is an employee,
    a tool server the employee holds, or a workflow profile (for checks people start). Scopes name at
    least one vessel, or * for every vessel; a registry key also names a registry. DeliveryMode
    EnvironmentVariable or File sets VariableName for the run alone; Brokered keeps the value with
    Armada. HarborId lets a value that the Admiral stores be sent to that Harbor. A remote employee is
    refused. Every grant ends with the one it was passed down from. Refused through the remote-access
    Proxy.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (SecretGrantRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
