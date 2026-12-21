from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.turn_readiness import TurnReadiness
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    captain_id: str | Unset = UNSET,
    include_captains: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["captainId"] = captain_id

    params["includeCaptains"] = include_captains

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/executives/{id}/readiness".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TurnReadiness:
    if response.status_code == 200:
        response_200 = TurnReadiness.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    captain_id: str | Unset = UNSET,
    include_captains: str | Unset = UNSET,
) -> TurnReadiness:
    """Read whether an employee can answer now

     Says before a message is sent whether a captain can answer the caller. State is Ready, Busy (every
    captain that may answer is at its limit; a message is answered when one is free), Paused (held until
    UntilUtc), SignedOut (the login of its captains is signed out or turned off) or NoCaptain (no
    captain may answer this person). For the last two a message waits until somebody acts: CanChange
    says that the caller can, People names the administrators who can. Works for every employee the
    caller may talk to. With includeCaptains=true, Captains lists the captains the caller may choose for
    a conversation (active, visible to the caller, and able to hold approvals), each Ready, Busy, Paused
    or SignedOut, the soonest answer first.

    Args:
        id (str): Executive ID (emp_ prefix)
        captain_id (str | Unset): The captain a conversation names; any captain the employee may
            use otherwise
        include_captains (str | Unset): true lists the captains the caller may choose and whether
            each can answer now

    """

    return client.call(
        _get_kwargs(
            id=id,
            captain_id=captain_id,
            include_captains=include_captains,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    captain_id: str | Unset = UNSET,
    include_captains: str | Unset = UNSET,
) -> TurnReadiness:
    """Read whether an employee can answer now

     Says before a message is sent whether a captain can answer the caller. State is Ready, Busy (every
    captain that may answer is at its limit; a message is answered when one is free), Paused (held until
    UntilUtc), SignedOut (the login of its captains is signed out or turned off) or NoCaptain (no
    captain may answer this person). For the last two a message waits until somebody acts: CanChange
    says that the caller can, People names the administrators who can. Works for every employee the
    caller may talk to. With includeCaptains=true, Captains lists the captains the caller may choose for
    a conversation (active, visible to the caller, and able to hold approvals), each Ready, Busy, Paused
    or SignedOut, the soonest answer first.

    Args:
        id (str): Executive ID (emp_ prefix)
        captain_id (str | Unset): The captain a conversation names; any captain the employee may
            use otherwise
        include_captains (str | Unset): true lists the captains the caller may choose and whether
            each can answer now

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            captain_id=captain_id,
            include_captains=include_captains,
        ),
        _parse_response,
    )
