from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.usage_pricing_status import UsagePricingStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/usage/pricing",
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
    """Read Weathertop pricing status

     Status of the optional Weathertop rate catalog (ArmadaSettings.Weathertop): Enabled, BaseUrl, State
    (Disabled, Pending, Ready, Stale, Error), LastAttemptUtc, LastSuccessUtc, LastError, AsOf,
    ProviderCount, ModelCount, HistoryModelCount. While enabled the series, missions and token-usage
    summary reads carry API-equivalent cost computed locally from these rates; usage is never sent to
    Weathertop.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> UsagePricingStatus:
    """Read Weathertop pricing status

     Status of the optional Weathertop rate catalog (ArmadaSettings.Weathertop): Enabled, BaseUrl, State
    (Disabled, Pending, Ready, Stale, Error), LastAttemptUtc, LastSuccessUtc, LastError, AsOf,
    ProviderCount, ModelCount, HistoryModelCount. While enabled the series, missions and token-usage
    summary reads carry API-equivalent cost computed locally from these rates; usage is never sent to
    Weathertop.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
