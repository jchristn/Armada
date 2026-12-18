from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_organization_advice import EnumerationResultOfOrganizationAdvice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["kind"] = kind

    params["employeeId"] = employee_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/organization/advice",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfOrganizationAdvice:
    if response.status_code == 200:
        response_200 = EnumerationResultOfOrganizationAdvice.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
) -> EnumerationResultOfOrganizationAdvice:
    """List organization advice

     Advice about the employees the caller may see: no work in 30 days (Idle), managers at their span
    limit (AtSpanLimit), two employees with the same definition (DuplicateDefinition), employees no
    captain may serve (NoCaptain) and Agent Cards that fail the lint (CardLint), each with a suggestion.
    Ordered by kind, then employee name. Changes nothing. A run of an employee sees its own subtree.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (str | Unset): Idle, AtSpanLimit, DuplicateDefinition, NoCaptain or CardLint
        employee_id (str | Unset): Only the subtree below this employee

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            kind=kind,
            employee_id=employee_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: str | Unset = UNSET,
    employee_id: str | Unset = UNSET,
) -> EnumerationResultOfOrganizationAdvice:
    """List organization advice

     Advice about the employees the caller may see: no work in 30 days (Idle), managers at their span
    limit (AtSpanLimit), two employees with the same definition (DuplicateDefinition), employees no
    captain may serve (NoCaptain) and Agent Cards that fail the lint (CardLint), each with a suggestion.
    Ordered by kind, then employee name. Changes nothing. A run of an employee sees its own subtree.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (str | Unset): Idle, AtSpanLimit, DuplicateDefinition, NoCaptain or CardLint
        employee_id (str | Unset): Only the subtree below this employee

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            kind=kind,
            employee_id=employee_id,
        ),
        _parse_response,
    )
