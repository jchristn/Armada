import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_secret_use import EnumerationResultOfSecretUse
from ...models.post_secret_uses_enumerate_order import PostSecretUsesEnumerateOrder
from ...models.secret_use_query import SecretUseQuery
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: SecretUseQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    secret_id: str | Unset = UNSET,
    grant_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    run_id: str | Unset = UNSET,
    order: PostSecretUsesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["secretId"] = secret_id

    params["grantId"] = grant_id

    params["employeeId"] = employee_id

    params["runId"] = run_id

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
        "url": "/api/v1/secret-uses/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfSecretUse:
    if response.status_code == 200:
        response_200 = EnumerationResultOfSecretUse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SecretUseQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    secret_id: str | Unset = UNSET,
    grant_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    run_id: str | Unset = UNSET,
    order: PostSecretUsesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfSecretUse:
    """Enumerate secret uses

     One page of deliveries, as GET /api/v1/secret-uses with the filters in the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        secret_id (str | Unset): Filter: secretId
        grant_id (str | Unset): Filter: grantId
        employee_id (str | Unset): Filter: employeeId
        run_id (str | Unset): Filter: runId
        order (PostSecretUsesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (SecretUseQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            secret_id=secret_id,
            grant_id=grant_id,
            employee_id=employee_id,
            run_id=run_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: SecretUseQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    secret_id: str | Unset = UNSET,
    grant_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    run_id: str | Unset = UNSET,
    order: PostSecretUsesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfSecretUse:
    """Enumerate secret uses

     One page of deliveries, as GET /api/v1/secret-uses with the filters in the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        secret_id (str | Unset): Filter: secretId
        grant_id (str | Unset): Filter: grantId
        employee_id (str | Unset): Filter: employeeId
        run_id (str | Unset): Filter: runId
        order (PostSecretUsesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (SecretUseQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            secret_id=secret_id,
            grant_id=grant_id,
            employee_id=employee_id,
            run_id=run_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
