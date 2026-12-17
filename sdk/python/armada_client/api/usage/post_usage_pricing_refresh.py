from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.usage_pricing_status import UsagePricingStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/usage/pricing/refresh",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> UsagePricingStatus:
    if response.status_code == 200:
        response_200 = UsagePricingStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> UsagePricingStatus:
    """Refresh Weathertop rate cards now

     Administrators only. When Weathertop pricing is enabled, fetches the rate cards now (GET requests
    only) and returns the pricing status; a failure is reported in LastError and State, and the last
    good rates are kept. When disabled, makes no request and returns the Disabled status.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> UsagePricingStatus:
    """Refresh Weathertop rate cards now

     Administrators only. When Weathertop pricing is enabled, fetches the rate cards now (GET requests
    only) and returns the pricing status; a failure is reported in LastError and State, and the last
    good rates are kept. When disabled, makes no request and returns the Disabled status.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
