from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.plan_fit_report import PlanFitReport
from ...models.slice_target_request import SliceTargetRequest


def _get_kwargs(
    id: str,
    n: str,
    *,
    body: SliceTargetRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/plans/{id}/slices/{n}/target".format(
            id=quote(str(id), safe=""),
            n=quote(str(n), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PlanFitReport:
    if response.status_code == 200:
        response_200 = PlanFitReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    n: str,
    *,
    client: ArmadaClient,
    body: SliceTargetRequest,
) -> PlanFitReport:
    """Change who does a slice

     Changes the employee, captain target or tier of one slice of a plan that waits to be dispatched, for
    example one held for review, and answers the plan's fit with the change. The plan is named by its
    Plan stage mission. The choice wins over the plan's when the plan is dispatched. 409 once the plan
    is dispatched, failed or has no plan yet. An executive's run uses set_slice_target, which needs
    ChooseCaptain.

    Args:
        id (str): Plan: its Plan stage mission id (msn_ prefix)
        n (str): Slice number, from 1
        body (SliceTargetRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            n=n,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    n: str,
    *,
    client: ArmadaClient,
    body: SliceTargetRequest,
) -> PlanFitReport:
    """Change who does a slice

     Changes the employee, captain target or tier of one slice of a plan that waits to be dispatched, for
    example one held for review, and answers the plan's fit with the change. The plan is named by its
    Plan stage mission. The choice wins over the plan's when the plan is dispatched. 409 once the plan
    is dispatched, failed or has no plan yet. An executive's run uses set_slice_target, which needs
    ChooseCaptain.

    Args:
        id (str): Plan: its Plan stage mission id (msn_ prefix)
        n (str): Slice number, from 1
        body (SliceTargetRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            n=n,
            body=body,
        ),
        _parse_response,
    )
