from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_attempt_history import MissionAttemptHistory


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/attempts".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionAttemptHistory:
    if response.status_code == 200:
        response_200 = MissionAttemptHistory.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MissionAttemptHistory:
    """Get a mission's attempt history

     The mission's recovery counters (redispatches, output repairs, no-op redispatches, stall
    recoveries), tier-up state (tierUpCount, tieredUpFromCaptainId, tieredUpFromModel, tier,
    reworkTieredUp), employee and mode, and every recorded attempt oldest first: captain, model,
    runtime, disposition (Completed, Relaunched, OutputRepair, TieredUp, Failed, Interrupted, Cancelled,
    Pending), failure kind, runtime failure kind, contract repair kind, isRepair, tiered up,
    nextCaptainId, Judge verdict and timing. A global admin sees every tenant, a tenant admin the
    tenant, a user their own missions. 404 when the mission does not exist or is out of scope.

    Args:
        id (str): Mission ID (msn_ prefix)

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
) -> MissionAttemptHistory:
    """Get a mission's attempt history

     The mission's recovery counters (redispatches, output repairs, no-op redispatches, stall
    recoveries), tier-up state (tierUpCount, tieredUpFromCaptainId, tieredUpFromModel, tier,
    reworkTieredUp), employee and mode, and every recorded attempt oldest first: captain, model,
    runtime, disposition (Completed, Relaunched, OutputRepair, TieredUp, Failed, Interrupted, Cancelled,
    Pending), failure kind, runtime failure kind, contract repair kind, isRepair, tiered up,
    nextCaptainId, Judge verdict and timing. A global admin sees every tenant, a tenant admin the
    tenant, a user their own missions. 404 when the mission does not exist or is out of scope.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
