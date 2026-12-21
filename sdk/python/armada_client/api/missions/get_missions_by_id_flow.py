from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_flow import MissionFlow


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/flow".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionFlow:
    if response.status_code == 200:
        response_200 = MissionFlow.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> MissionFlow:
    """Get a mission's journey

     The journey of the logical mission, the same for every one of its stages: who asked for it, each
    stage (a mission of its own) with its employee, status, commit, size of the change, verdict and
    submission summary, each run of a stage with its captain, model, times, tokens and cost, the reworks
    and rescues, and the parent missions, child missions and other slices of its plan. At most 100
    stages (Truncated says when there are more), 50 runs per stage and 50 links. Summaries only: briefs,
    instructions, diffs, logs and submissions have routes of their own. What was not recorded is null.
    Cost is null unless Weathertop pricing is on or the runtime reported one. A global admin sees every
    tenant, a tenant admin the tenant, a user their own missions, as in GET /api/v1/missions/{id};
    missions the caller may not read are left out.

    Args:
        id (str): Mission ID (msn_ prefix), any stage of the journey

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
) -> MissionFlow:
    """Get a mission's journey

     The journey of the logical mission, the same for every one of its stages: who asked for it, each
    stage (a mission of its own) with its employee, status, commit, size of the change, verdict and
    submission summary, each run of a stage with its captain, model, times, tokens and cost, the reworks
    and rescues, and the parent missions, child missions and other slices of its plan. At most 100
    stages (Truncated says when there are more), 50 runs per stage and 50 links. Summaries only: briefs,
    instructions, diffs, logs and submissions have routes of their own. What was not recorded is null.
    Cost is null unless Weathertop pricing is on or the runtime reported one. A global admin sees every
    tenant, a tenant admin the tenant, a user their own missions, as in GET /api/v1/missions/{id};
    missions the caller may not read are left out.

    Args:
        id (str): Mission ID (msn_ prefix), any stage of the journey

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
