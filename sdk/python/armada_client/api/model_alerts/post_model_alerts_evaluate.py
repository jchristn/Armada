from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.model_alert_evaluation import ModelAlertEvaluation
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
        "url": "/api/v1/model-alerts/evaluate",
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ModelAlertEvaluation:
    if response.status_code == 200:
        response_200 = ModelAlertEvaluation.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelAlertEvaluation:
    """Evaluate model alerts now

     Runs one alert evaluation pass now (the periodic pass runs every ModelAlerts.IntervalMinutes,
    default 60): the scorecard of every (model profile, employee) with production attempts in the last
    30 days is checked against the thresholds; crossed conditions raise or keep one alert each,
    conditions that no longer hold are resolved. Targets lists every rule result, including inactive
    (Unavailable) rules and rules whose minimum count is not met, with the reason. Reads scorecard data
    only; never changes captains, employees, templates or routing. Tenant admins evaluate their tenant,
    global admins every tenant (403 otherwise).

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
) -> IdempotentReplayNotice | ModelAlertEvaluation:
    """Evaluate model alerts now

     Runs one alert evaluation pass now (the periodic pass runs every ModelAlerts.IntervalMinutes,
    default 60): the scorecard of every (model profile, employee) with production attempts in the last
    30 days is checked against the thresholds; crossed conditions raise or keep one alert each,
    conditions that no longer hold are resolved. Targets lists every rule result, including inactive
    (Unavailable) rules and rules whose minimum count is not met, with the reason. Reads scorecard data
    only; never changes captains, employees, templates or routing. Tenant admins evaluate their tenant,
    global admins every tenant (403 otherwise).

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
