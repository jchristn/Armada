from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.trigger_test_request import TriggerTestRequest
from ...models.trigger_test_result import TriggerTestResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: TriggerTestRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/triggers/{id}/test".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | TriggerTestResult:
    if response.status_code == 200:
        response_200 = TriggerTestResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: TriggerTestRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TriggerTestResult:
    """Test a trigger

     Reads a sample payload as the trigger would (EventName is the X-GitHub-Event of a GitHub sample, or
    the event type of an Event sample) and says what it would start, for which employee and with which
    authority, and the objective an intake rule would write. Nothing fires unless Fire is true; then it
    skips the signature, rate and replay checks, starts at once, and the fire is marked IsTest. A
    person's act.

    Args:
        id (str): Trigger ID (trg_ prefix) or name
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TriggerTestRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: TriggerTestRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TriggerTestResult:
    """Test a trigger

     Reads a sample payload as the trigger would (EventName is the X-GitHub-Event of a GitHub sample, or
    the event type of an Event sample) and says what it would start, for which employee and with which
    authority, and the objective an intake rule would write. Nothing fires unless Fire is true; then it
    skips the signature, rate and replay checks, starts at once, and the fire is marked IsTest. A
    person's act.

    Args:
        id (str): Trigger ID (trg_ prefix) or name
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TriggerTestRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
