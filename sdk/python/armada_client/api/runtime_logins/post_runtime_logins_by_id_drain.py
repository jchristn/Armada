from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.runtime_login_drain_result import RuntimeLoginDrainResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins/{id}/drain".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | RuntimeLoginDrainResult:
    if response.status_code == 200:
        response_200 = RuntimeLoginDrainResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RuntimeLoginDrainResult:
    """Drain a runtime login

     Stop new missions on this login (it becomes inactive; admission holds new missions whose captains
    are all on it with the blocker LoginInactive) and report the missions still running:
    RunningMissionIds (at most 1000), RunningMissionCount (the full count), Idle, Changed (false when it
    was already inactive), HoldReasonCode and CheckedUtc. Idempotent: poll it until Idle is true, then
    sign-in, import, key rotation and delete can proceed. Reactivate with PUT and Active true, which
    wakes dispatch.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RuntimeLoginDrainResult:
    """Drain a runtime login

     Stop new missions on this login (it becomes inactive; admission holds new missions whose captains
    are all on it with the blocker LoginInactive) and report the missions still running:
    RunningMissionIds (at most 1000), RunningMissionCount (the full count), Idle, Changed (false when it
    was already inactive), HoldReasonCode and CheckedUtc. Idempotent: poll it until Idle is true, then
    sign-in, import, key rotation and delete can proceed. Reactivate with PUT and Active true, which
    wakes dispatch.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
