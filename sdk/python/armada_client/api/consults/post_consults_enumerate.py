import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.consult_enumerate_request import ConsultEnumerateRequest
from ...models.enumeration_result_of_consult import EnumerationResultOfConsult
from ...models.post_consults_enumerate_order import PostConsultsEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: ConsultEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    parent_consult_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostConsultsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["employeeId"] = employee_id

    params["lineageId"] = lineage_id

    params["parentConsultId"] = parent_consult_id

    params["status"] = status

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
        "url": "/api/v1/consults/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfConsult:
    if response.status_code == 200:
        response_200 = EnumerationResultOfConsult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ConsultEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    parent_consult_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostConsultsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfConsult:
    """Enumerate consults

     One page of consults, newest first. A consult is a question one employee asked another with the MCP
    tool consult_employee, answered in a read-only turn. Its states are Queued, Running, Answered,
    Unanswered (the consult time ran out), Failed and Cancelled. An administrator sees those of the
    tenant; anyone else sees the ones asked for them. Filters: Status (the state), EmployeeId (asked or
    answered), LineageId, ParentConsultId and the created-time range. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        lineage_id (str | Unset): Filter: lineageId
        parent_consult_id (str | Unset): Filter: parentConsultId
        status (str | Unset): Filter: status
        order (PostConsultsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ConsultEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            lineage_id=lineage_id,
            parent_consult_id=parent_consult_id,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ConsultEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    parent_consult_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostConsultsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfConsult:
    """Enumerate consults

     One page of consults, newest first. A consult is a question one employee asked another with the MCP
    tool consult_employee, answered in a read-only turn. Its states are Queued, Running, Answered,
    Unanswered (the consult time ran out), Failed and Cancelled. An administrator sees those of the
    tenant; anyone else sees the ones asked for them. Filters: Status (the state), EmployeeId (asked or
    answered), LineageId, ParentConsultId and the created-time range. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        lineage_id (str | Unset): Filter: lineageId
        parent_consult_id (str | Unset): Filter: parentConsultId
        status (str | Unset): Filter: status
        order (PostConsultsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (ConsultEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            lineage_id=lineage_id,
            parent_consult_id=parent_consult_id,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
