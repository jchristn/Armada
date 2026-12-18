from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.delivery_preferences import DeliveryPreferences
from ...models.delivery_preferences_input import DeliveryPreferencesInput


def _get_kwargs(
    *,
    body: DeliveryPreferencesInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/inbox/preferences",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> DeliveryPreferences:
    if response.status_code == 200:
        response_200 = DeliveryPreferences.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeliveryPreferencesInput,
) -> DeliveryPreferences:
    """Set your delivery preferences

     Replaces your choices: a tier left out or marked IsDefault follows the default, a kind left out
    follows its tier, and QuietHours null removes them. Kind is a Needs You kind such as proposal,
    review, cli_permission or model_alert; TimeZone is an IANA name; Start and End are HH:mm, and a
    start after the end spans midnight.

    Args:
        body (DeliveryPreferencesInput):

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
    body: DeliveryPreferencesInput,
) -> DeliveryPreferences:
    """Set your delivery preferences

     Replaces your choices: a tier left out or marked IsDefault follows the default, a kind left out
    follows its tier, and QuietHours null removes them. Kind is a Needs You kind such as proposal,
    review, cli_permission or model_alert; TimeZone is an IANA name; Start and End are HH:mm, and a
    start after the end spans midnight.

    Args:
        body (DeliveryPreferencesInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
