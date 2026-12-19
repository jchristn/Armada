from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.plan_fit_report import PlanFitReport


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/plans/{id}/fit".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> PlanFitReport:
    if response.status_code == 200:
        response_200 = PlanFitReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> PlanFitReport:
    """Get a plan's slices with their fit

     Each slice of a Plan stage's plan: who does it, on what captain and tier, its estimate, its verifier
    and its fit, checked now, with the choices people and executives made for its slices. It changes
    nothing. The plan is named by its Plan stage mission. 409 when that stage has no plan yet.

    Args:
        id (str): Plan: its Plan stage mission id (msn_ prefix)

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
) -> PlanFitReport:
    """Get a plan's slices with their fit

     Each slice of a Plan stage's plan: who does it, on what captain and tier, its estimate, its verifier
    and its fit, checked now, with the choices people and executives made for its slices. It changes
    nothing. The plan is named by its Plan stage mission. 409 when that stage has no plan yet.

    Args:
        id (str): Plan: its Plan stage mission id (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
