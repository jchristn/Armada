from io import BytesIO
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...types import UNSET, File, Unset


def _get_kwargs(
    view: str,
    *,
    format_: str | Unset = UNSET,
    range_: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    bucket: str | Unset = UNSET,
    executive_id: str | Unset = UNSET,
    subtree_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    login_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    table: str | Unset = UNSET,
    viewer_time_zone: str | Unset = UNSET,
    limit: int | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["format"] = format_

    params["range"] = range_

    params["from"] = from_

    params["to"] = to

    params["bucket"] = bucket

    params["executiveId"] = executive_id

    params["subtreeId"] = subtree_id

    params["employeeId"] = employee_id

    params["duty"] = duty

    params["captainId"] = captain_id

    params["loginId"] = login_id

    params["vesselId"] = vessel_id

    params["table"] = table

    params["viewerTimeZone"] = viewer_time_zone

    params["limit"] = limit

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/insights/{view}/export".format(
            view=quote(str(view), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> File:
    if response.status_code == 200:
        response_200 = File(payload=BytesIO(response.content))

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    view: str,
    *,
    client: ArmadaClient,
    format_: str | Unset = UNSET,
    range_: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    bucket: str | Unset = UNSET,
    executive_id: str | Unset = UNSET,
    subtree_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    login_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    table: str | Unset = UNSET,
    viewer_time_zone: str | Unset = UNSET,
    limit: int | Unset = UNSET,
) -> File:
    """Export a view of Insights

     The tables of a view with every row, as CSV with a header row or as the JSON of the view. The CSV
    has one line per row and measure, with the value, its numerator and denominator, its interval and
    its flags. Name a table to export only that one.

    Args:
        view (str): View: attention, organization, people, feedback, escalations, guards, wakes,
            a2a, publishing, capacity, cost
        format_ (str | Unset): csv (default) or json
        range_ (str | Unset): Days or weeks up to today, such as 7d, 30d or 12w (default 7d)
        from_ (str | Unset): First day, yyyy-MM-dd in the tenant time zone; wins over range
        to (str | Unset): Last day, included (default today)
        bucket (str | Unset): How trends are cut: Day, Week or Month (default by the length of the
            range)
        executive_id (str | Unset): Only the organization of this root executive; direct is the
            work with no executive
        subtree_id (str | Unset): Only this employee and everyone below it, as the tree stood on
            each day
        employee_id (str | Unset): Only this employee
        duty (str | Unset): Only this duty
        captain_id (str | Unset): Only this captain
        login_id (str | Unset): Only this runtime login
        vessel_id (str | Unset): Only this vessel
        table (str | Unset): Only this table of the view
        viewer_time_zone (str | Unset): IANA time zone for the attention heatmap (default the
            tenant's)
        limit (int | Unset): Rows per table, 1 to 500 (default 50); Dropped says how many more
            there are

    """

    return client.call(
        _get_kwargs(
            view=view,
            format_=format_,
            range_=range_,
            from_=from_,
            to=to,
            bucket=bucket,
            executive_id=executive_id,
            subtree_id=subtree_id,
            employee_id=employee_id,
            duty=duty,
            captain_id=captain_id,
            login_id=login_id,
            vessel_id=vessel_id,
            table=table,
            viewer_time_zone=viewer_time_zone,
            limit=limit,
        ),
        _parse_response,
    )


async def asyncio(
    view: str,
    *,
    client: ArmadaClient,
    format_: str | Unset = UNSET,
    range_: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    bucket: str | Unset = UNSET,
    executive_id: str | Unset = UNSET,
    subtree_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    login_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    table: str | Unset = UNSET,
    viewer_time_zone: str | Unset = UNSET,
    limit: int | Unset = UNSET,
) -> File:
    """Export a view of Insights

     The tables of a view with every row, as CSV with a header row or as the JSON of the view. The CSV
    has one line per row and measure, with the value, its numerator and denominator, its interval and
    its flags. Name a table to export only that one.

    Args:
        view (str): View: attention, organization, people, feedback, escalations, guards, wakes,
            a2a, publishing, capacity, cost
        format_ (str | Unset): csv (default) or json
        range_ (str | Unset): Days or weeks up to today, such as 7d, 30d or 12w (default 7d)
        from_ (str | Unset): First day, yyyy-MM-dd in the tenant time zone; wins over range
        to (str | Unset): Last day, included (default today)
        bucket (str | Unset): How trends are cut: Day, Week or Month (default by the length of the
            range)
        executive_id (str | Unset): Only the organization of this root executive; direct is the
            work with no executive
        subtree_id (str | Unset): Only this employee and everyone below it, as the tree stood on
            each day
        employee_id (str | Unset): Only this employee
        duty (str | Unset): Only this duty
        captain_id (str | Unset): Only this captain
        login_id (str | Unset): Only this runtime login
        vessel_id (str | Unset): Only this vessel
        table (str | Unset): Only this table of the view
        viewer_time_zone (str | Unset): IANA time zone for the attention heatmap (default the
            tenant's)
        limit (int | Unset): Rows per table, 1 to 500 (default 50); Dropped says how many more
            there are

    """

    return await client.call_async(
        _get_kwargs(
            view=view,
            format_=format_,
            range_=range_,
            from_=from_,
            to=to,
            bucket=bucket,
            executive_id=executive_id,
            subtree_id=subtree_id,
            employee_id=employee_id,
            duty=duty,
            captain_id=captain_id,
            login_id=login_id,
            vessel_id=vessel_id,
            table=table,
            viewer_time_zone=viewer_time_zone,
            limit=limit,
        ),
        _parse_response,
    )
