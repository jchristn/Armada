from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.mission_landing_result import MissionLandingResult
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
        "url": "/api/v1/missions/{id}/retry-landing".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | MissionLandingResult:
    if response.status_code == 200:
        response_200 = MissionLandingResult.from_dict(response.json())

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
) -> IdempotentReplayNotice | MissionLandingResult:
    """Retry landing for a mission

     Rebases the mission branch onto the current target and lands it. Only available for WorkProduced or
    LandingFailed missions. A landing that is held (LandingHeld) because the employee that asked for the
    work may not land it is allowed by this call. Work that builds on a mission whose held landing has
    not happened is refused (409) until that one has landed.

    Args:
        id (str): Mission ID (msn_ prefix)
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
) -> IdempotentReplayNotice | MissionLandingResult:
    """Retry landing for a mission

     Rebases the mission branch onto the current target and lands it. Only available for WorkProduced or
    LandingFailed missions. A landing that is held (LandingHeld) because the employee that asked for the
    work may not land it is allowed by this call. Work that builds on a mission whose held landing has
    not happened is refused (409) until that one has landed.

    Args:
        id (str): Mission ID (msn_ prefix)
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
