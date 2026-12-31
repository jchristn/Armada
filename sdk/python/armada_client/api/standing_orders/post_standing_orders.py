from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.standing_order import StandingOrder
from ...models.standing_order_request import StandingOrderRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: StandingOrderRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/standing-orders",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | StandingOrder:
    if response.status_code == 201:
        response_201 = StandingOrder.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: StandingOrderRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | StandingOrder:
    """Create a standing order

     Sets a standing order on an employee: what it looks after (Objective), what healthy looks like, what
    it may do without asking, where it escalates, a schedule (Interval with backoff between
    MinIntervalMinutes and MaxIntervalMinutes, or Cron with a TimeZone), an action (Wake starts the
    employee's turn; Dispatch runs a Pipeline on VesselId, or one stage for the WorkEmployee or WorkDuty
    named instead; EmployeeId stays the employee that dispatches), and a catch-up policy for a gap (Skip
    or RunOnce). An order starts Active unless State is Draft. Intervals default to 15 minutes and 24
    hours, inside a floor of 5 minutes and a ceiling of 7 days; a schedule outside them is refused with
    Data.Code ScheduleOutOfBounds, and a cron expression that never comes due with CronNeverFires. The
    order records the person on whose request it was made, and its wakes act within that person's
    permissions. A person sets orders on the employees they can see; an employee on itself
    (SetStandingOrders) and on those below it (a StandingOrder retune).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (StandingOrderRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: StandingOrderRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | StandingOrder:
    """Create a standing order

     Sets a standing order on an employee: what it looks after (Objective), what healthy looks like, what
    it may do without asking, where it escalates, a schedule (Interval with backoff between
    MinIntervalMinutes and MaxIntervalMinutes, or Cron with a TimeZone), an action (Wake starts the
    employee's turn; Dispatch runs a Pipeline on VesselId, or one stage for the WorkEmployee or WorkDuty
    named instead; EmployeeId stays the employee that dispatches), and a catch-up policy for a gap (Skip
    or RunOnce). An order starts Active unless State is Draft. Intervals default to 15 minutes and 24
    hours, inside a floor of 5 minutes and a ceiling of 7 days; a schedule outside them is refused with
    Data.Code ScheduleOutOfBounds, and a cron expression that never comes due with CronNeverFires. The
    order records the person on whose request it was made, and its wakes act within that person's
    permissions. A person sets orders on the employees they can see; an employee on itself
    (SetStandingOrders) and on those below it (a StandingOrder retune).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (StandingOrderRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
