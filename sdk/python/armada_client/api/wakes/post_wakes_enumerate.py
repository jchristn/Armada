import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_wake import EnumerationResultOfWake
from ...models.post_wakes_enumerate_order import PostWakesEnumerateOrder
from ...models.post_wakes_enumerate_outcome import PostWakesEnumerateOutcome
from ...models.post_wakes_enumerate_source import PostWakesEnumerateSource
from ...models.wake_enumerate_request import WakeEnumerateRequest
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: WakeEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    outcome: PostWakesEnumerateOutcome | Unset = UNSET,
    source: PostWakesEnumerateSource | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    standing_order_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    order: PostWakesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_outcome: str | Unset = UNSET
    if not isinstance(outcome, Unset):
        json_outcome = outcome.value

    params["outcome"] = json_outcome

    json_source: str | Unset = UNSET
    if not isinstance(source, Unset):
        json_source = source.value

    params["source"] = json_source

    params["employeeId"] = employee_id

    params["standingOrderId"] = standing_order_id

    params["status"] = status

    params["lineageId"] = lineage_id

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
        "url": "/api/v1/wakes/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfWake:
    if response.status_code == 200:
        response_200 = EnumerationResultOfWake.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: WakeEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    outcome: PostWakesEnumerateOutcome | Unset = UNSET,
    source: PostWakesEnumerateSource | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    standing_order_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    order: PostWakesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfWake:
    """Enumerate wakes

     One page of the wakes of the employees the caller can see, newest first. A wake is one row per
    standing order and due instant: Claimed, Running, then Ended with Quiet, Acted, Attention,
    Escalated, Failed, Skipped or Unreported. A one-time wake has no order, its source is Once, and it
    is Waiting until it is due. The note and the outcome text of one that was asked for in another
    person's conversation are left out (IsPrivate). Filters: Status (the state), Outcome, Source,
    EmployeeId, StandingOrderId, LineageId and the created-time range. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        outcome (PostWakesEnumerateOutcome | Unset): Filter: outcome
        source (PostWakesEnumerateSource | Unset): Filter: source
        employee_id (str | Unset): Filter: employeeId
        standing_order_id (str | Unset): Filter: standingOrderId
        status (str | Unset): Filter: status
        lineage_id (str | Unset): Filter: lineageId
        order (PostWakesEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (WakeEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            outcome=outcome,
            source=source,
            employee_id=employee_id,
            standing_order_id=standing_order_id,
            status=status,
            lineage_id=lineage_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: WakeEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    outcome: PostWakesEnumerateOutcome | Unset = UNSET,
    source: PostWakesEnumerateSource | Unset = UNSET,
    employee_id: str | Unset = UNSET,
    standing_order_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    lineage_id: str | Unset = UNSET,
    order: PostWakesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfWake:
    """Enumerate wakes

     One page of the wakes of the employees the caller can see, newest first. A wake is one row per
    standing order and due instant: Claimed, Running, then Ended with Quiet, Acted, Attention,
    Escalated, Failed, Skipped or Unreported. A one-time wake has no order, its source is Once, and it
    is Waiting until it is due. The note and the outcome text of one that was asked for in another
    person's conversation are left out (IsPrivate). Filters: Status (the state), Outcome, Source,
    EmployeeId, StandingOrderId, LineageId and the created-time range. Query string values override the
    body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        outcome (PostWakesEnumerateOutcome | Unset): Filter: outcome
        source (PostWakesEnumerateSource | Unset): Filter: source
        employee_id (str | Unset): Filter: employeeId
        standing_order_id (str | Unset): Filter: standingOrderId
        status (str | Unset): Filter: status
        lineage_id (str | Unset): Filter: lineageId
        order (PostWakesEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (WakeEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            outcome=outcome,
            source=source,
            employee_id=employee_id,
            standing_order_id=standing_order_id,
            status=status,
            lineage_id=lineage_id,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
