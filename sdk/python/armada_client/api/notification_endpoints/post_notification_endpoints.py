from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.notification_endpoint_request import NotificationEndpointRequest
from ...models.notification_endpoint_write_result import NotificationEndpointWriteResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: NotificationEndpointRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/notification-endpoints",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | NotificationEndpointWriteResult:
    if response.status_code == 201:
        response_201 = NotificationEndpointWriteResult.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: NotificationEndpointRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | NotificationEndpointWriteResult:
    """Create a notification endpoint

     An address Armada posts signed JSON events to. Url must be http or https and pass the outbound
    address policy: a loopback, private or link-local address is refused unless a tenant admin allowed
    its network (PUT /api/v1/outbound/allowed-networks). Events lists event names (GET
    /api/v1/notification-endpoints/events) or "*". MinSeverity (Info, Warning, Critical) drops the
    events below it. CooldownSeconds (default 300) logs the same event about the same subject as
    Suppressed within it. CredentialSecret names a secret of the vault, sent as a bearer token. Armada
    makes the signing secret and returns it here once: each request carries X-Armada-Signature: t=<unix
    seconds>,v1=<hex HMAC-SHA256 of "<t>.<body>">, X-Armada-Event and X-Armada-Delivery. Tenant admins
    only. Naming a secret, or changing the address or a command of a record that has one, takes a
    signed-in person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (NotificationEndpointRequest):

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
    body: NotificationEndpointRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | NotificationEndpointWriteResult:
    """Create a notification endpoint

     An address Armada posts signed JSON events to. Url must be http or https and pass the outbound
    address policy: a loopback, private or link-local address is refused unless a tenant admin allowed
    its network (PUT /api/v1/outbound/allowed-networks). Events lists event names (GET
    /api/v1/notification-endpoints/events) or "*". MinSeverity (Info, Warning, Critical) drops the
    events below it. CooldownSeconds (default 300) logs the same event about the same subject as
    Suppressed within it. CredentialSecret names a secret of the vault, sent as a bearer token. Armada
    makes the signing secret and returns it here once: each request carries X-Armada-Signature: t=<unix
    seconds>,v1=<hex HMAC-SHA256 of "<t>.<body>">, X-Armada-Event and X-Armada-Delivery. Tenant admins
    only. Naming a secret, or changing the address or a command of a record that has one, takes a
    signed-in person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (NotificationEndpointRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
