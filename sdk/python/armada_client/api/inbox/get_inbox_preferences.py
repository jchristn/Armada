from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.delivery_preferences import DeliveryPreferences


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/inbox/preferences",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> DeliveryPreferences:
    if response.status_code == 200:
        response_200 = DeliveryPreferences.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> DeliveryPreferences:
    """Get your delivery preferences

     How each tier and kind of Needs You item reaches you: PushNow, HeldForBrief or InAppOnly. Every tier
    is listed; IsDefault marks one you did not choose (a push for the first two tiers, the brief for
    notices). A kind's choice wins over its tier's. QuietHours, in your own time zone, hold pushes; only
    the first tier breaks them, and only when FirstTierBreaks is true. A phone's own category switches
    still apply after these.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> DeliveryPreferences:
    """Get your delivery preferences

     How each tier and kind of Needs You item reaches you: PushNow, HeldForBrief or InAppOnly. Every tier
    is listed; IsDefault marks one you did not choose (a push for the first two tiers, the brief for
    notices). A kind's choice wins over its tier's. QuietHours, in your own time zone, hold pushes; only
    the first tier breaks them, and only when FirstTierBreaks is true. A phone's own category switches
    still apply after these.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
