from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_alert_thresholds import ModelAlertThresholds
from ...models.model_alert_thresholds_input import ModelAlertThresholdsInput


def _get_kwargs(
    *,
    body: ModelAlertThresholdsInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/model-alerts/thresholds",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelAlertThresholds:
    if response.status_code == 200:
        response_200 = ModelAlertThresholds.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ModelAlertThresholdsInput,
) -> ModelAlertThresholds:
    """Update model alert thresholds

     Replaces the alert thresholds (Defaults and per-employee Overrides) in the server settings; the next
    evaluation pass uses them. Rates are 0 to 1, minimum counts 1 to 1000, the cost multiplier 1 to 100;
    each employee may have one override. Global admins only (403 otherwise).

    Args:
        body (ModelAlertThresholdsInput):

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
    body: ModelAlertThresholdsInput,
) -> ModelAlertThresholds:
    """Update model alert thresholds

     Replaces the alert thresholds (Defaults and per-employee Overrides) in the server settings; the next
    evaluation pass uses them. Rates are 0 to 1, minimum counts 1 to 1000, the cost multiplier 1 to 100;
    each employee may have one override. Global admins only (403 otherwise).

    Args:
        body (ModelAlertThresholdsInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
