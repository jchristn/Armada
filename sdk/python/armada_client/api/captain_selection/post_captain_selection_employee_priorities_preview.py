from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_priority_preview import EmployeePriorityPreview
from ...models.employee_priority_preview_request import EmployeePriorityPreviewRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EmployeePriorityPreviewRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captain-selection/employee-priorities/preview",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeePriorityPreview:
    if response.status_code == 200:
        response_200 = EmployeePriorityPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EmployeePriorityPreviewRequest | Unset = UNSET,
) -> EmployeePriorityPreview:
    """Preview employee captain priorities

     For each captain priority of the employee (id or name), or of an unsaved CaptainPriorities list: how
    many captains match, how many of those may do the work now and how many are free, by the rules
    dispatch uses. SelectedIndex is the row dispatch would draw from. Duty decides which captains may do
    the work, by default the employee's first duty. Writes nothing.

    Args:
        body (EmployeePriorityPreviewRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EmployeePriorityPreviewRequest | Unset = UNSET,
) -> EmployeePriorityPreview:
    """Preview employee captain priorities

     For each captain priority of the employee (id or name), or of an unsaved CaptainPriorities list: how
    many captains match, how many of those may do the work now and how many are free, by the rules
    dispatch uses. SelectedIndex is the row dispatch would draw from. Duty decides which captains may do
    the work, by default the employee's first duty. Writes nothing.

    Args:
        body (EmployeePriorityPreviewRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
