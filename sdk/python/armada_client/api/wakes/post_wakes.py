from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.schedule_wake_request import ScheduleWakeRequest
from ...models.wake import Wake
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ScheduleWakeRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/wakes",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Wake:
    if response.status_code == 201:
        response_201 = Wake.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ScheduleWakeRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Wake:
    """Ask for a one-time wake

     Wakes an employee once, at AtUtc or after AfterMinutes, with a note that says what to look at. The
    wake waits (state Waiting, source Once) across restarts and runs once; if the Admiral is off at that
    time, it runs when the Admiral is back, and a freeze holds it until the freeze ends. It needs no
    standing order. It is due 1 minute to 30 days from now (Data.Code WakeTimeOutOfBounds), and an
    employee has at most wakes.maxWaitingPerEmployee waiting (409, Data.Code WakeLimitReached). A person
    asks for the employees they can see; an employee asks for itself with the MCP tool schedule_wake,
    and then the turn runs in the conversation it asked in.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ScheduleWakeRequest):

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
    body: ScheduleWakeRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Wake:
    """Ask for a one-time wake

     Wakes an employee once, at AtUtc or after AfterMinutes, with a note that says what to look at. The
    wake waits (state Waiting, source Once) across restarts and runs once; if the Admiral is off at that
    time, it runs when the Admiral is back, and a freeze holds it until the freeze ends. It needs no
    standing order. It is due 1 minute to 30 days from now (Data.Code WakeTimeOutOfBounds), and an
    employee has at most wakes.maxWaitingPerEmployee waiting (409, Data.Code WakeLimitReached). A person
    asks for the employees they can see; an employee asks for itself with the MCP tool schedule_wake,
    and then the turn runs in the conversation it asked in.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ScheduleWakeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
