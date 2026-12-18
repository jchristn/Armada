import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_template_enumerate_request import EmployeeTemplateEnumerateRequest
from ...models.enumeration_result_of_employee_template import EnumerationResultOfEmployeeTemplate
from ...models.post_employee_templates_enumerate_duty import PostEmployeeTemplatesEnumerateDuty
from ...models.post_employee_templates_enumerate_order import PostEmployeeTemplatesEnumerateOrder
from ...models.post_employee_templates_enumerate_source import PostEmployeeTemplatesEnumerateSource
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: EmployeeTemplateEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source: PostEmployeeTemplatesEnumerateSource | Unset = UNSET,
    duty: PostEmployeeTemplatesEnumerateDuty | Unset = UNSET,
    order: PostEmployeeTemplatesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_source: str | Unset = UNSET
    if not isinstance(source, Unset):
        json_source = source.value

    params["source"] = json_source

    json_duty: str | Unset = UNSET
    if not isinstance(duty, Unset):
        json_duty = duty.value

    params["duty"] = json_duty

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
        "url": "/api/v1/employee-templates/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfEmployeeTemplate:
    if response.status_code == 200:
        response_200 = EnumerationResultOfEmployeeTemplate.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EmployeeTemplateEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source: PostEmployeeTemplatesEnumerateSource | Unset = UNSET,
    duty: PostEmployeeTemplatesEnumerateDuty | Unset = UNSET,
    order: PostEmployeeTemplatesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfEmployeeTemplate:
    """Enumerate employee templates

     One page of the tenant's templates: the built-in ones (one for each built-in employee, Source
    BuiltIn) first, then the tenant's own. Filters: Source, Duty and the created-time range. Query
    string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        source (PostEmployeeTemplatesEnumerateSource | Unset): Filter: source
        duty (PostEmployeeTemplatesEnumerateDuty | Unset): Filter: duty
        order (PostEmployeeTemplatesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EmployeeTemplateEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            source=source,
            duty=duty,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EmployeeTemplateEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    source: PostEmployeeTemplatesEnumerateSource | Unset = UNSET,
    duty: PostEmployeeTemplatesEnumerateDuty | Unset = UNSET,
    order: PostEmployeeTemplatesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfEmployeeTemplate:
    """Enumerate employee templates

     One page of the tenant's templates: the built-in ones (one for each built-in employee, Source
    BuiltIn) first, then the tenant's own. Filters: Source, Duty and the created-time range. Query
    string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        source (PostEmployeeTemplatesEnumerateSource | Unset): Filter: source
        duty (PostEmployeeTemplatesEnumerateDuty | Unset): Filter: duty
        order (PostEmployeeTemplatesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (EmployeeTemplateEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            source=source,
            duty=duty,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
