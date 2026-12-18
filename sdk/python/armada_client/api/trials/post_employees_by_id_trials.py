from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.retune_trial import RetuneTrial
from ...models.trial_start_request import TrialStartRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: TrialStartRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/trials".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | RetuneTrial:
    if response.status_code == 201:
        response_201 = RetuneTrial.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: TrialStartRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RetuneTrial:
    """Start a trial

     Tries a draft revision of the employee: a trial on a share of its real missions (20% by default; a
    person may set up to 100) for a window of missions and a time limit, or a shadow run that replays
    its finished missions read only. Refused: TrialRunning, ShadowUnsupported, GuardTripped
    (ShadowReplays), TenantLimitExceeded (MaxShadowReplaysPerDay).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TrialStartRequest):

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
    body: TrialStartRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RetuneTrial:
    """Start a trial

     Tries a draft revision of the employee: a trial on a share of its real missions (20% by default; a
    person may set up to 100) for a window of missions and a time limit, or a shadow run that replays
    its finished missions read only. Refused: TrialRunning, ShadowUnsupported, GuardTripped
    (ShadowReplays), TenantLimitExceeded (MaxShadowReplaysPerDay).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TrialStartRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
