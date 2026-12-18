import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_enumerate_request import EmployeeEnumerateRequest
from ...models.enumeration_result_of_employee import EnumerationResultOfEmployee
from ...models.post_executives_enumerate_duty import PostExecutivesEnumerateDuty
from ...models.post_executives_enumerate_order import PostExecutivesEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: EmployeeEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    parent_employee_id: str | Unset = UNSET,
    duty: PostExecutivesEnumerateDuty | Unset = UNSET,
    exclude_retired: bool | Unset = UNSET,
    shared: bool | Unset = UNSET,
    is_built_in: bool | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostExecutivesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["parentEmployeeId"] = parent_employee_id

    json_duty: str | Unset = UNSET
    if not isinstance(duty, Unset):
        json_duty = duty.value

    params["duty"] = json_duty

    params["excludeRetired"] = exclude_retired

    params["shared"] = shared

    params["isBuiltIn"] = is_built_in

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
        "url": "/api/v1/executives/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfEmployee:
    if response.status_code == 200:
        response_200 = EnumerationResultOfEmployee.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EmployeeEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    parent_employee_id: str | Unset = UNSET,
    duty: PostExecutivesEnumerateDuty | Unset = UNSET,
    exclude_retired: bool | Unset = UNSET,
    shared: bool | Unset = UNSET,
    is_built_in: bool | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostExecutivesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfEmployee:
    """Enumerate executives

     One page of the executives the caller may see, newest first. An executive is an employee with an
    office, where people talk to it. The filters are those of POST /api/v1/employees/enumerate.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        parent_employee_id (str | Unset): Filter: parentEmployeeId
        duty (PostExecutivesEnumerateDuty | Unset): Filter: duty
        exclude_retired (bool | Unset): Filter: excludeRetired
        shared (bool | Unset): Filter: shared
        is_built_in (bool | Unset): Filter: isBuiltIn
        status (str | Unset): Filter: status
        order (PostExecutivesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EmployeeEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            parent_employee_id=parent_employee_id,
            duty=duty,
            exclude_retired=exclude_retired,
            shared=shared,
            is_built_in=is_built_in,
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
    body: EmployeeEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    parent_employee_id: str | Unset = UNSET,
    duty: PostExecutivesEnumerateDuty | Unset = UNSET,
    exclude_retired: bool | Unset = UNSET,
    shared: bool | Unset = UNSET,
    is_built_in: bool | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostExecutivesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfEmployee:
    """Enumerate executives

     One page of the executives the caller may see, newest first. An executive is an employee with an
    office, where people talk to it. The filters are those of POST /api/v1/employees/enumerate.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        parent_employee_id (str | Unset): Filter: parentEmployeeId
        duty (PostExecutivesEnumerateDuty | Unset): Filter: duty
        exclude_retired (bool | Unset): Filter: excludeRetired
        shared (bool | Unset): Filter: shared
        is_built_in (bool | Unset): Filter: isBuiltIn
        status (str | Unset): Filter: status
        order (PostExecutivesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EmployeeEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            parent_employee_id=parent_employee_id,
            duty=duty,
            exclude_retired=exclude_retired,
            shared=shared,
            is_built_in=is_built_in,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
