from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.voyage_blocker_report import VoyageBlockerReport


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/voyages/{id}/blockers".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VoyageBlockerReport:
    if response.status_code == 200:
        response_200 = VoyageBlockerReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VoyageBlockerReport:
    """Why a voyage is not finished

     Every blocker of the voyage (VoyageBlockerReport, R17-6.3), computed from current state: one per
    unfinished stage that is not simply running, with its reason (WaitingForCapacity,
    WaitingOnDependency, HeldForReview, AwaitingLanding, LandingInProgress, LandingFailed, BackingOff,
    OverBudget, PausedForPerson, RecoveryPending, NoEligibleCaptain, Unknown), since when, an estimate
    when computable, a sentence, and suggested actions (each an existing mission endpoint). The stage
    holding the voyage longest comes first; stages that only wait on another stage come after. A
    finished voyage has none. Read only.

    Args:
        id (str): Voyage ID (vyg_ prefix)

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
) -> VoyageBlockerReport:
    """Why a voyage is not finished

     Every blocker of the voyage (VoyageBlockerReport, R17-6.3), computed from current state: one per
    unfinished stage that is not simply running, with its reason (WaitingForCapacity,
    WaitingOnDependency, HeldForReview, AwaitingLanding, LandingInProgress, LandingFailed, BackingOff,
    OverBudget, PausedForPerson, RecoveryPending, NoEligibleCaptain, Unknown), since when, an estimate
    when computable, a sentence, and suggested actions (each an existing mission endpoint). The stage
    holding the voyage longest comes first; stages that only wait on another stage come after. A
    finished voyage has none. Read only.

    Args:
        id (str): Voyage ID (vyg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
