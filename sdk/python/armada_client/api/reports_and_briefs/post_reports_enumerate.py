import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_report import EnumerationResultOfReport
from ...models.post_reports_enumerate_health import PostReportsEnumerateHealth
from ...models.post_reports_enumerate_kind import PostReportsEnumerateKind
from ...models.post_reports_enumerate_order import PostReportsEnumerateOrder
from ...models.report_enumerate_request import ReportEnumerateRequest
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: ReportEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostReportsEnumerateKind | Unset = UNSET,
    health: PostReportsEnumerateHealth | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    below_employee_id: str | Unset = UNSET,
    order: PostReportsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_kind: str | Unset = UNSET
    if not isinstance(kind, Unset):
        json_kind = kind.value

    params["kind"] = json_kind

    json_health: str | Unset = UNSET
    if not isinstance(health, Unset):
        json_health = health.value

    params["health"] = json_health

    params["employeeId"] = employee_id

    params["belowEmployeeId"] = below_employee_id

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    json_created_after: str | Unset = UNSET
    if not isinstance(created_after, Unset):
        json_created_after = utc_text(created_after)
    params["createdAfter"] = json_created_after

    json_created_before: str | Unset = UNSET
    if not isinstance(created_before, Unset):
        json_created_before = utc_text(created_before)
    params["createdBefore"] = json_created_before

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/reports/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfReport:
    if response.status_code == 200:
        response_200 = EnumerationResultOfReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ReportEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostReportsEnumerateKind | Unset = UNSET,
    health: PostReportsEnumerateHealth | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    below_employee_id: str | Unset = UNSET,
    order: PostReportsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfReport:
    """Enumerate reports

     One page of the reports the caller may read, newest first. A report is filed by an employee's run
    and never changes: its kind (Status, Incident, Decision, Handoff, Brief), its health (Healthy,
    AtRisk, Unhealthy, Unknown), its audience (Manager, Chain, Owner), a title, a body, metrics, issues
    and decisions. A metric whose Counted is true was counted by Armada and links to its source; the
    others are the employee's own. Tenant admins read every report of the tenant; a person reads the
    reports of the organizations whose executive they may talk to, and a report for the owner only when
    it is theirs. Filters: Kind, Health, EmployeeId, BelowEmployeeId (the employee's subtree, without
    it) and the created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (PostReportsEnumerateKind | Unset): Filter: kind
        health (PostReportsEnumerateHealth | Unset): Filter: health
        employee_id (str | Unset): Filter: employeeId
        below_employee_id (str | Unset): Filter: belowEmployeeId
        order (PostReportsEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ReportEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            kind=kind,
            health=health,
            employee_id=employee_id,
            below_employee_id=below_employee_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ReportEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostReportsEnumerateKind | Unset = UNSET,
    health: PostReportsEnumerateHealth | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    below_employee_id: str | Unset = UNSET,
    order: PostReportsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfReport:
    """Enumerate reports

     One page of the reports the caller may read, newest first. A report is filed by an employee's run
    and never changes: its kind (Status, Incident, Decision, Handoff, Brief), its health (Healthy,
    AtRisk, Unhealthy, Unknown), its audience (Manager, Chain, Owner), a title, a body, metrics, issues
    and decisions. A metric whose Counted is true was counted by Armada and links to its source; the
    others are the employee's own. Tenant admins read every report of the tenant; a person reads the
    reports of the organizations whose executive they may talk to, and a report for the owner only when
    it is theirs. Filters: Kind, Health, EmployeeId, BelowEmployeeId (the employee's subtree, without
    it) and the created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (PostReportsEnumerateKind | Unset): Filter: kind
        health (PostReportsEnumerateHealth | Unset): Filter: health
        employee_id (str | Unset): Filter: employeeId
        below_employee_id (str | Unset): Filter: belowEmployeeId
        order (PostReportsEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ReportEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            kind=kind,
            health=health,
            employee_id=employee_id,
            below_employee_id=below_employee_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
