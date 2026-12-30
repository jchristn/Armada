from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.voyage_flow import VoyageFlow


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/voyages/{id}/flow".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VoyageFlow:
    if response.status_code == 200:
        response_200 = VoyageFlow.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VoyageFlow:
    """Get a voyage's journey

     Every logical mission of the voyage, oldest first, in one answer: who asked for the voyage, and per
    mission its parent, branch strategy and stages, each stage as in GET /api/v1/missions/{id}/flow with
    its employee, status, runs, tokens, cost, reworks and verdict. A rescue stands with the mission it
    rescues. At most 300 stages, in whole missions (Truncated says when stages were left out,
    MissionCount counts every mission), and 50 runs per stage. Summaries only: briefs, instructions,
    diffs, logs and submissions have routes of their own. What was not recorded is null. Cost is null
    unless Weathertop pricing is on or the runtime reported one. A global admin sees every tenant, a
    tenant admin the tenant, a user their own voyages, as in GET /api/v1/voyages/{id}; missions the
    caller may not read are left out.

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
) -> VoyageFlow:
    """Get a voyage's journey

     Every logical mission of the voyage, oldest first, in one answer: who asked for the voyage, and per
    mission its parent, branch strategy and stages, each stage as in GET /api/v1/missions/{id}/flow with
    its employee, status, runs, tokens, cost, reworks and verdict. A rescue stands with the mission it
    rescues. At most 300 stages, in whole missions (Truncated says when stages were left out,
    MissionCount counts every mission), and 50 runs per stage. Summaries only: briefs, instructions,
    diffs, logs and submissions have routes of their own. What was not recorded is null. Cost is null
    unless Weathertop pricing is on or the runtime reported one. A global admin sees every tenant, a
    tenant admin the tenant, a user their own voyages, as in GET /api/v1/voyages/{id}; missions the
    caller may not read are left out.

    Args:
        id (str): Voyage ID (vyg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
