from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_hire_request_record import EnumerationResultOfHireRequestRecord
from ...models.hire_request_enumerate_request import HireRequestEnumerateRequest
from ...models.post_hire_requests_enumerate_order import PostHireRequestsEnumerateOrder
from ...models.post_hire_requests_enumerate_status import PostHireRequestsEnumerateStatus
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: HireRequestEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    status: PostHireRequestsEnumerateStatus | Unset = UNSET,
    order: PostHireRequestsEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["employeeId"] = employee_id

    json_status: str | Unset = UNSET
    if not isinstance(status, Unset):
        json_status = status.value

    params["status"] = json_status

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/hire-requests/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfHireRequestRecord:
    if response.status_code == 200:
        response_200 = EnumerationResultOfHireRequestRecord.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: HireRequestEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    status: PostHireRequestsEnumerateStatus | Unset = UNSET,
    order: PostHireRequestsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfHireRequestRecord:
    """Enumerate hire requests

     One page of the hire requests the caller may decide on (all of them for a tenant admin), newest
    first. A hire request is a proposal of tool hire_employee: an employee's hire past the headcount or
    hire rate guard, or a hire asked for without Hire authority. Filters: EmployeeId (who asked) and
    Status. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        status (PostHireRequestsEnumerateStatus | Unset): Filter: status
        order (PostHireRequestsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        body (HireRequestEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            status=status,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: HireRequestEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    status: PostHireRequestsEnumerateStatus | Unset = UNSET,
    order: PostHireRequestsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfHireRequestRecord:
    """Enumerate hire requests

     One page of the hire requests the caller may decide on (all of them for a tenant admin), newest
    first. A hire request is a proposal of tool hire_employee: an employee's hire past the headcount or
    hire rate guard, or a hire asked for without Hire authority. Filters: EmployeeId (who asked) and
    Status. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        employee_id (str | Unset): Filter: employeeId
        status (PostHireRequestsEnumerateStatus | Unset): Filter: status
        order (PostHireRequestsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        body (HireRequestEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            employee_id=employee_id,
            status=status,
            order=order,
        ),
        _parse_response,
    )
