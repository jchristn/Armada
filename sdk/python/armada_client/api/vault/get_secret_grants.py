import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_secret_grant import EnumerationResultOfSecretGrant
from ...models.get_secret_grants_order import GetSecretGrantsOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    secret_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    granted_by_employee_id: str | Unset = UNSET,
    include_revoked: bool | Unset = UNSET,
    order: GetSecretGrantsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["secretId"] = secret_id

    params["employeeId"] = employee_id

    params["workflowProfileId"] = workflow_profile_id

    params["grantedByEmployeeId"] = granted_by_employee_id

    params["includeRevoked"] = include_revoked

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
        "method": "get",
        "url": "/api/v1/secret-grants",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfSecretGrant:
    if response.status_code == 200:
        response_200 = EnumerationResultOfSecretGrant.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    secret_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    granted_by_employee_id: str | Unset = UNSET,
    include_revoked: bool | Unset = UNSET,
    order: GetSecretGrantsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfSecretGrant:
    """List secret grants

     One page of grants: the secret, who receives it, where, how, and the containment level in a
    sentence. Filters: secretId, employeeId, workflowProfileId, grantedByEmployeeId, includeRevoked.
    Never a value.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        secret_id (str | Unset): Filter: secretId
        employee_id (str | Unset): Filter: employeeId
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        granted_by_employee_id (str | Unset): Filter: grantedByEmployeeId
        include_revoked (bool | Unset): Filter: includeRevoked
        order (GetSecretGrantsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            secret_id=secret_id,
            employee_id=employee_id,
            workflow_profile_id=workflow_profile_id,
            granted_by_employee_id=granted_by_employee_id,
            include_revoked=include_revoked,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    secret_id: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    granted_by_employee_id: str | Unset = UNSET,
    include_revoked: bool | Unset = UNSET,
    order: GetSecretGrantsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfSecretGrant:
    """List secret grants

     One page of grants: the secret, who receives it, where, how, and the containment level in a
    sentence. Filters: secretId, employeeId, workflowProfileId, grantedByEmployeeId, includeRevoked.
    Never a value.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        secret_id (str | Unset): Filter: secretId
        employee_id (str | Unset): Filter: employeeId
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        granted_by_employee_id (str | Unset): Filter: grantedByEmployeeId
        include_revoked (bool | Unset): Filter: includeRevoked
        order (GetSecretGrantsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            secret_id=secret_id,
            employee_id=employee_id,
            workflow_profile_id=workflow_profile_id,
            granted_by_employee_id=granted_by_employee_id,
            include_revoked=include_revoked,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
