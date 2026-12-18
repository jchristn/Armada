import datetime
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_trigger_fire import EnumerationResultOfTriggerFire
from ...models.post_triggers_by_id_fires_enumerate_order import PostTriggersByIdFiresEnumerateOrder
from ...models.post_triggers_by_id_fires_enumerate_outcome import PostTriggersByIdFiresEnumerateOutcome
from ...models.trigger_enumerate_request import TriggerEnumerateRequest
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    id: str,
    *,
    body: TriggerEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    outcome: PostTriggersByIdFiresEnumerateOutcome | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostTriggersByIdFiresEnumerateOrder | Unset = UNSET,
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
        "url": "/api/v1/triggers/{id}/fires/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTriggerFire:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTriggerFire.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: TriggerEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    outcome: PostTriggersByIdFiresEnumerateOutcome | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostTriggersByIdFiresEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfTriggerFire:
    """Enumerate the fires of a trigger

     Every delivery the trigger received, newest first, without payloads: how it was received (Outcome:
    Accepted, BadSignature, Replayed, TooLarge, RateLimited, Disabled, Ignored), what it started
    (Result, StartedKind, StartedId, BatchFireId when several started one thing) and its lineage.
    Outcome (or Status) filters.

    Args:
        id (str): Trigger ID (trg_ prefix) or name
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        outcome (PostTriggersByIdFiresEnumerateOutcome | Unset): Filter: outcome
        status (str | Unset): Filter: status
        order (PostTriggersByIdFiresEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (TriggerEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            outcome=outcome,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: TriggerEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    outcome: PostTriggersByIdFiresEnumerateOutcome | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostTriggersByIdFiresEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfTriggerFire:
    """Enumerate the fires of a trigger

     Every delivery the trigger received, newest first, without payloads: how it was received (Outcome:
    Accepted, BadSignature, Replayed, TooLarge, RateLimited, Disabled, Ignored), what it started
    (Result, StartedKind, StartedId, BatchFireId when several started one thing) and its lineage.
    Outcome (or Status) filters.

    Args:
        id (str): Trigger ID (trg_ prefix) or name
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        outcome (PostTriggersByIdFiresEnumerateOutcome | Unset): Filter: outcome
        status (str | Unset): Filter: status
        order (PostTriggersByIdFiresEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (TriggerEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            outcome=outcome,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
