from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_alert_thresholds import ModelAlertThresholds


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-alerts/thresholds",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelAlertThresholds:
    if response.status_code == 200:
        response_200 = ModelAlertThresholds.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ModelAlertThresholds:
    """Get model alert thresholds

     The alert thresholds: Defaults (every value set; configured values, else the built-in defaults:
    first pass below 0.5 over at least 8 missions, 3 tier-ups away in a row, protocol repairs above 0.3
    over at least 8 attempts, tokens per accepted result above 2x the employee median across other
    profiles with at least 5 accepted results on each side) and per-employee Overrides (a null value
    keeps the default).

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ModelAlertThresholds:
    """Get model alert thresholds

     The alert thresholds: Defaults (every value set; configured values, else the built-in defaults:
    first pass below 0.5 over at least 8 missions, 3 tier-ups away in a row, protocol repairs above 0.3
    over at least 8 attempts, tokens per accepted result above 2x the employee median across other
    profiles with at least 5 accepted results on each side) and per-employee Overrides (a null value
    keeps the default).

    """

    return await client.call_async(_get_kwargs(), _parse_response)
