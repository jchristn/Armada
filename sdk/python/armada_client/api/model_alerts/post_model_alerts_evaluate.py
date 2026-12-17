from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_alert_evaluation import ModelAlertEvaluation


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-alerts/evaluate",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelAlertEvaluation:
    if response.status_code == 200:
        response_200 = ModelAlertEvaluation.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ModelAlertEvaluation:
    """Evaluate model alerts now

     Runs one alert evaluation pass now (the periodic pass runs every ModelAlerts.IntervalMinutes,
    default 60): the scorecard of every (model profile, employee) with production attempts in the last
    30 days is checked against the thresholds; crossed conditions raise or keep one alert each,
    conditions that no longer hold are resolved. Targets lists every rule result, including inactive
    (Unavailable) rules and rules whose minimum count is not met, with the reason. Reads scorecard data
    only; never changes captains, employees, templates or routing. Tenant admins evaluate their tenant,
    global admins every tenant (403 otherwise).

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ModelAlertEvaluation:
    """Evaluate model alerts now

     Runs one alert evaluation pass now (the periodic pass runs every ModelAlerts.IntervalMinutes,
    default 60): the scorecard of every (model profile, employee) with production attempts in the last
    30 days is checked against the thresholds; crossed conditions raise or keep one alert each,
    conditions that no longer hold are resolved. Targets lists every rule result, including inactive
    (Unavailable) rules and rules whose minimum count is not met, with the reason. Reads scorecard data
    only; never changes captains, employees, templates or routing. Tenant admins evaluate their tenant,
    global admins every tenant (403 otherwise).

    """

    return await client.call_async(_get_kwargs(), _parse_response)
