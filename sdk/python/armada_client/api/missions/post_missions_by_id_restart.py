from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.mission import Mission
from ...models.mission_restart_request import MissionRestartRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: MissionRestartRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/{id}/restart".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Mission:
    if response.status_code == 200:
        response_200 = Mission.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: MissionRestartRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Mission:
    """Restart a failed or cancelled mission, or start a pending one

     Resets a Failed, LandingFailed, or Cancelled mission back to Pending (clearing captain assignment,
    branch, PR URL, and timing fields), or keeps a Pending mission as it is, then dispatches it at once
    when a captain is available. When no captain is available the mission stays Pending and the regular
    dispatcher picks it up later. Optionally update the title and description (instructions) before
    restarting. RestoredMissionIds lists the other missions the restart returned to Pending: later
    stages and dependents cancelled because this one failed, and descendants cancelled with
    ParentFailed. Any other status returns 409.

    Args:
        id (str): Mission ID (msn_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (MissionRestartRequest | Unset):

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
    body: MissionRestartRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Mission:
    """Restart a failed or cancelled mission, or start a pending one

     Resets a Failed, LandingFailed, or Cancelled mission back to Pending (clearing captain assignment,
    branch, PR URL, and timing fields), or keeps a Pending mission as it is, then dispatches it at once
    when a captain is available. When no captain is available the mission stays Pending and the regular
    dispatcher picks it up later. Optionally update the title and description (instructions) before
    restarting. RestoredMissionIds lists the other missions the restart returned to Pending: later
    stages and dependents cancelled because this one failed, and descendants cancelled with
    ParentFailed. Any other status returns 409.

    Args:
        id (str): Mission ID (msn_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (MissionRestartRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
