from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_inbox_item import EnumerationResultOfInboxItem
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["status"] = status

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/inbox/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfInboxItem:
    if response.status_code == 200:
        response_200 = EnumerationResultOfInboxItem.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfInboxItem:
    """Enumerate the needs-you inbox

     One page of the items awaiting operator attention, paged at each source (missions, merge entries,
    and deployments are paged and counted in the database). Kinds are listed in a fixed urgency order
    (review, landing_failed, merge_failed, deployment_failed, deployment_approval, proposal,
    cli_permission, release_approval, key_expiry, propagation_left, wake_attention, dispute,
    guard_freeze, question, escalation, lineage_renewal, failed, stalled_captain, selection_blocked,
    turn_waiting, card_changed, background_job_failed, model_alert, budget_warning, org_alert), newest
    first within a kind; TotalRecords is the exact count. What the caller snoozed is left out; Status
    Snoozed returns only that. Paging and filters come from the JSON body (EnumerationQuery) or the
    querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfInboxItem:
    """Enumerate the needs-you inbox

     One page of the items awaiting operator attention, paged at each source (missions, merge entries,
    and deployments are paged and counted in the database). Kinds are listed in a fixed urgency order
    (review, landing_failed, merge_failed, deployment_failed, deployment_approval, proposal,
    cli_permission, release_approval, key_expiry, propagation_left, wake_attention, dispute,
    guard_freeze, question, escalation, lineage_renewal, failed, stalled_captain, selection_blocked,
    turn_waiting, card_changed, background_job_failed, model_alert, budget_warning, org_alert), newest
    first within a kind; TotalRecords is the exact count. What the caller snoozed is left out; Status
    Snoozed returns only that. Paging and filters come from the JSON body (EnumerationQuery) or the
    querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
        ),
        _parse_response,
    )
