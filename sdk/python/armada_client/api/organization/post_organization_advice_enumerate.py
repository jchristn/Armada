from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_organization_advice import EnumerationResultOfOrganizationAdvice
from ...models.organization_advice_query import OrganizationAdviceQuery
from ...models.post_organization_advice_enumerate_kind import PostOrganizationAdviceEnumerateKind
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: OrganizationAdviceQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostOrganizationAdviceEnumerateKind | Unset = UNSET,
    employee_id: str | Unset = UNSET,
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

    params["employeeId"] = employee_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/organization/advice/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfOrganizationAdvice:
    if response.status_code == 200:
        response_200 = EnumerationResultOfOrganizationAdvice.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: OrganizationAdviceQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostOrganizationAdviceEnumerateKind | Unset = UNSET,
    employee_id: str | Unset = UNSET,
) -> EnumerationResultOfOrganizationAdvice:
    """Enumerate organization advice

     The POST form of the advice list. Advice about the employees the caller may see: no work in 30 days
    (Idle), managers at their span limit (AtSpanLimit), two employees with the same definition
    (DuplicateDefinition), employees no captain may serve (NoCaptain) and Agent Cards that fail the lint
    (CardLint), each with a suggestion. Ordered by kind, then employee name. Changes nothing. A run of
    an employee sees its own subtree. Querystring values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (PostOrganizationAdviceEnumerateKind | Unset): Filter: kind
        employee_id (str | Unset): Filter: employeeId
        body (OrganizationAdviceQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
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
    body: OrganizationAdviceQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    kind: PostOrganizationAdviceEnumerateKind | Unset = UNSET,
    employee_id: str | Unset = UNSET,
) -> EnumerationResultOfOrganizationAdvice:
    """Enumerate organization advice

     The POST form of the advice list. Advice about the employees the caller may see: no work in 30 days
    (Idle), managers at their span limit (AtSpanLimit), two employees with the same definition
    (DuplicateDefinition), employees no captain may serve (NoCaptain) and Agent Cards that fail the lint
    (CardLint), each with a suggestion. Ordered by kind, then employee name. Changes nothing. A run of
    an employee sees its own subtree. Querystring values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        kind (PostOrganizationAdviceEnumerateKind | Unset): Filter: kind
        employee_id (str | Unset): Filter: employeeId
        body (OrganizationAdviceQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            kind=kind,
            employee_id=employee_id,
        ),
        _parse_response,
    )
