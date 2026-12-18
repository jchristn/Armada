from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.usage_pricing_status import UsagePricingStatus
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/usage/pricing/refresh",
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | UsagePricingStatus:
    if response.status_code == 200:
        response_200 = UsagePricingStatus.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | UsagePricingStatus:
    """Refresh Weathertop rate cards now

     Administrators only. When Weathertop pricing is enabled, fetches the rate cards now (GET requests
    only) and returns the pricing status; a failure is reported in LastError and State, and the last
    good rates are kept. When disabled, makes no request and returns the Disabled status.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | UsagePricingStatus:
    """Refresh Weathertop rate cards now

     Administrators only. When Weathertop pricing is enabled, fetches the rate cards now (GET requests
    only) and returns the pricing status; a failure is reported in LastError and State, and the last
    good rates are kept. When disabled, makes no request and returns the Disabled status.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
