from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_drain_result import RuntimeLoginDrainResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins/{id}/drain".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginDrainResult:
    if response.status_code == 200:
        response_200 = RuntimeLoginDrainResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RuntimeLoginDrainResult:
    """Drain a runtime login

     Stop new missions on this login (it becomes inactive; admission holds new missions whose captains
    are all on it with the blocker LoginInactive) and report the missions still running:
    RunningMissionIds (at most 1000), RunningMissionCount (the full count), Idle, Changed (false when it
    was already inactive), HoldReasonCode and CheckedUtc. Idempotent: poll it until Idle is true, then
    sign-in, import, key rotation and delete can proceed. Reactivate with PUT and Active true, which
    wakes dispatch.

    Args:
        id (str): Runtime login ID (rlg_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> RuntimeLoginDrainResult:
    """Drain a runtime login

     Stop new missions on this login (it becomes inactive; admission holds new missions whose captains
    are all on it with the blocker LoginInactive) and report the missions still running:
    RunningMissionIds (at most 1000), RunningMissionCount (the full count), Idle, Changed (false when it
    was already inactive), HoldReasonCode and CheckedUtc. Idempotent: poll it until Idle is true, then
    sign-in, import, key rotation and delete can proceed. Reactivate with PUT and Active true, which
    wakes dispatch.

    Args:
        id (str): Runtime login ID (rlg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
