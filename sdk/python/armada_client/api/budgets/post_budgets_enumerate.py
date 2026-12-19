import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.budget_enumerate_request import BudgetEnumerateRequest
from ...models.enumeration_result_of_budget import EnumerationResultOfBudget
from ...models.post_budgets_enumerate_measure import PostBudgetsEnumerateMeasure
from ...models.post_budgets_enumerate_order import PostBudgetsEnumerateOrder
from ...models.post_budgets_enumerate_scope import PostBudgetsEnumerateScope
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: BudgetEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    scope: PostBudgetsEnumerateScope | Unset = UNSET,
    scope_id: str | Unset = UNSET,
    measure: PostBudgetsEnumerateMeasure | Unset = UNSET,
    order: PostBudgetsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_scope: str | Unset = UNSET
    if not isinstance(scope, Unset):
        json_scope = scope.value

    params["scope"] = json_scope

    params["scopeId"] = scope_id

    json_measure: str | Unset = UNSET
    if not isinstance(measure, Unset):
        json_measure = measure.value

    params["measure"] = json_measure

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
        "url": "/api/v1/budgets/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBudget:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBudget.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BudgetEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    scope: PostBudgetsEnumerateScope | Unset = UNSET,
    scope_id: str | Unset = UNSET,
    measure: PostBudgetsEnumerateMeasure | Unset = UNSET,
    order: PostBudgetsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfBudget:
    """Enumerate budgets

     One page of the budgets the caller may see, newest first, each with how much of it is used. Empty
    until a person sets one. Filters: Scope, ScopeId, Measure and the created-time range. Query string
    values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        scope (PostBudgetsEnumerateScope | Unset): Filter: scope
        scope_id (str | Unset): Filter: scopeId
        measure (PostBudgetsEnumerateMeasure | Unset): Filter: measure
        order (PostBudgetsEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (BudgetEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            scope=scope,
            scope_id=scope_id,
            measure=measure,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: BudgetEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    scope: PostBudgetsEnumerateScope | Unset = UNSET,
    scope_id: str | Unset = UNSET,
    measure: PostBudgetsEnumerateMeasure | Unset = UNSET,
    order: PostBudgetsEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfBudget:
    """Enumerate budgets

     One page of the budgets the caller may see, newest first, each with how much of it is used. Empty
    until a person sets one. Filters: Scope, ScopeId, Measure and the created-time range. Query string
    values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        scope (PostBudgetsEnumerateScope | Unset): Filter: scope
        scope_id (str | Unset): Filter: scopeId
        measure (PostBudgetsEnumerateMeasure | Unset): Filter: measure
        order (PostBudgetsEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (BudgetEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            scope=scope,
            scope_id=scope_id,
            measure=measure,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
