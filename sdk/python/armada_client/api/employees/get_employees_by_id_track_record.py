from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_track_record_report import EmployeeTrackRecordReport


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/track-record".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeTrackRecordReport:
    if response.status_code == 200:
        response_200 = EmployeeTrackRecordReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> EmployeeTrackRecordReport:
    """Get an employee's track record

     Returns the employee's work per duty, captain, model and revision, with exact counts and the same
    counts weighted by age; the findings it raised on real work and its precision (findings upheld over
    findings raised); and, for an employee that verifies, how well it catches seeded defects: the
    detection rate (seeded defects reported over seeded defects present) and the false positive rate
    (clean changes reported as defective over clean changes reviewed) for each duty, captain, model and
    revision. Every rate carries its counts and its 95 percent interval. Detection is empty until the
    battery has measured the employee; see POST /api/v1/battery/reviewer-runs.

    Args:
        id (str): Employee ID (emp_ prefix)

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
) -> EmployeeTrackRecordReport:
    """Get an employee's track record

     Returns the employee's work per duty, captain, model and revision, with exact counts and the same
    counts weighted by age; the findings it raised on real work and its precision (findings upheld over
    findings raised); and, for an employee that verifies, how well it catches seeded defects: the
    detection rate (seeded defects reported over seeded defects present) and the false positive rate
    (clean changes reported as defective over clean changes reviewed) for each duty, captain, model and
    revision. Every rate carries its counts and its 95 percent interval. Detection is empty until the
    battery has measured the employee; see POST /api/v1/battery/reviewer-runs.

    Args:
        id (str): Employee ID (emp_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
