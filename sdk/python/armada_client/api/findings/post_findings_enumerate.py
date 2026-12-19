import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_finding import EnumerationResultOfFinding
from ...models.finding_enumerate_request import FindingEnumerateRequest
from ...models.post_findings_enumerate_disposition import PostFindingsEnumerateDisposition
from ...models.post_findings_enumerate_order import PostFindingsEnumerateOrder
from ...models.post_findings_enumerate_severity import PostFindingsEnumerateSeverity
from ...models.post_findings_enumerate_subject_kind import PostFindingsEnumerateSubjectKind
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: FindingEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    subject_kind: PostFindingsEnumerateSubjectKind | Unset = UNSET,
    severity: PostFindingsEnumerateSeverity | Unset = UNSET,
    disposition: PostFindingsEnumerateDisposition | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    unsettled_only: bool | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    order: PostFindingsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_subject_kind: str | Unset = UNSET
    if not isinstance(subject_kind, Unset):
        json_subject_kind = subject_kind.value

    params["subjectKind"] = json_subject_kind

    json_severity: str | Unset = UNSET
    if not isinstance(severity, Unset):
        json_severity = severity.value

    params["severity"] = json_severity

    json_disposition: str | Unset = UNSET
    if not isinstance(disposition, Unset):
        json_disposition = disposition.value

    params["disposition"] = json_disposition

    params["employeeId"] = employee_id

    params["unsettledOnly"] = unsettled_only

    params["lineageId"] = lineage_id

    params["status"] = status

    params["voyageId"] = voyage_id

    params["missionId"] = mission_id

    params["vesselId"] = vessel_id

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
        "url": "/api/v1/findings/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfFinding:
    if response.status_code == 200:
        response_200 = EnumerationResultOfFinding.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FindingEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    subject_kind: PostFindingsEnumerateSubjectKind | Unset = UNSET,
    severity: PostFindingsEnumerateSeverity | Unset = UNSET,
    disposition: PostFindingsEnumerateDisposition | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    unsettled_only: bool | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    order: PostFindingsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfFinding:
    """Enumerate findings

     One page of findings, newest first. A finding says what is wrong with a change, a plan, a
    specification, an employee's instructions, a report or a release, and is addressed to whoever made
    it. Its states: Open and Reopened (the addressee must answer), Answered (the author must check the
    answer), Disputed (a manager decides) and Closed. An administrator sees those of the tenant; anyone
    else sees those of the work that runs for them. Filters: Status (the state), SubjectKind, Severity,
    Disposition, EmployeeId (author or addressee), LineageId, VoyageId, MissionId, VesselId,
    UnsettledOnly (leaves out closed ones) and the created-time range. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        subject_kind (PostFindingsEnumerateSubjectKind | Unset): Filter: subjectKind
        severity (PostFindingsEnumerateSeverity | Unset): Filter: severity
        disposition (PostFindingsEnumerateDisposition | Unset): Filter: disposition
        employee_id (str | Unset): Filter: employeeId
        unsettled_only (bool | Unset): Filter: unsettledOnly
        lineage_id (str | Unset): Filter: lineageId
        status (str | Unset): Filter: status
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        vessel_id (str | Unset): Filter: vesselId
        order (PostFindingsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (FindingEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            subject_kind=subject_kind,
            severity=severity,
            disposition=disposition,
            employee_id=employee_id,
            unsettled_only=unsettled_only,
            lineage_id=lineage_id,
            status=status,
            voyage_id=voyage_id,
            mission_id=mission_id,
            vessel_id=vessel_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: FindingEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    subject_kind: PostFindingsEnumerateSubjectKind | Unset = UNSET,
    severity: PostFindingsEnumerateSeverity | Unset = UNSET,
    disposition: PostFindingsEnumerateDisposition | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    unsettled_only: bool | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    order: PostFindingsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfFinding:
    """Enumerate findings

     One page of findings, newest first. A finding says what is wrong with a change, a plan, a
    specification, an employee's instructions, a report or a release, and is addressed to whoever made
    it. Its states: Open and Reopened (the addressee must answer), Answered (the author must check the
    answer), Disputed (a manager decides) and Closed. An administrator sees those of the tenant; anyone
    else sees those of the work that runs for them. Filters: Status (the state), SubjectKind, Severity,
    Disposition, EmployeeId (author or addressee), LineageId, VoyageId, MissionId, VesselId,
    UnsettledOnly (leaves out closed ones) and the created-time range. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        subject_kind (PostFindingsEnumerateSubjectKind | Unset): Filter: subjectKind
        severity (PostFindingsEnumerateSeverity | Unset): Filter: severity
        disposition (PostFindingsEnumerateDisposition | Unset): Filter: disposition
        employee_id (str | Unset): Filter: employeeId
        unsettled_only (bool | Unset): Filter: unsettledOnly
        lineage_id (str | Unset): Filter: lineageId
        status (str | Unset): Filter: status
        voyage_id (str | Unset): Filter: voyageId
        mission_id (str | Unset): Filter: missionId
        vessel_id (str | Unset): Filter: vesselId
        order (PostFindingsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (FindingEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            subject_kind=subject_kind,
            severity=severity,
            disposition=disposition,
            employee_id=employee_id,
            unsettled_only=unsettled_only,
            lineage_id=lineage_id,
            status=status,
            voyage_id=voyage_id,
            mission_id=mission_id,
            vessel_id=vessel_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
