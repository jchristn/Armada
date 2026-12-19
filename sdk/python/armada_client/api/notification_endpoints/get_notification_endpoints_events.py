from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.notification_event_definition import NotificationEventDefinition


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/notification-endpoints/events",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[NotificationEventDefinition]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = NotificationEventDefinition.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> list[NotificationEventDefinition]:
    """List notification events

     The events an endpoint can subscribe to, with the severity each is sent at. "*" subscribes to all of
    them.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[NotificationEventDefinition]:
    """List notification events

     The events an endpoint can subscribe to, with the severity each is sent at. "*" subscribes to all of
    them.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
