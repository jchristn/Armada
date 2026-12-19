from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.notification_endpoint_request import NotificationEndpointRequest
from ...models.notification_endpoint_write_result import NotificationEndpointWriteResult


def _get_kwargs(
    id: str,
    *,
    body: NotificationEndpointRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/notification-endpoints/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> NotificationEndpointWriteResult:
    if response.status_code == 200:
        response_200 = NotificationEndpointWriteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: NotificationEndpointRequest,
) -> NotificationEndpointWriteResult:
    """Change a notification endpoint

     A field left out is kept. CredentialSecret "" removes the credential. RotateSecret true makes a new
    signing secret, returned once; the old one stops signing at once. Naming a secret, or changing the
    address or a command of a record that has one, takes a signed-in person with an elevation: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld).

    Args:
        id (str): Notification endpoint ID (nep_ prefix)
        body (NotificationEndpointRequest):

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
    body: NotificationEndpointRequest,
) -> NotificationEndpointWriteResult:
    """Change a notification endpoint

     A field left out is kept. CredentialSecret "" removes the credential. RotateSecret true makes a new
    signing secret, returned once; the old one stops signing at once. Naming a secret, or changing the
    address or a command of a record that has one, takes a signed-in person with an elevation: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld).

    Args:
        id (str): Notification endpoint ID (nep_ prefix)
        body (NotificationEndpointRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
