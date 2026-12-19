import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_release_approval import EnumerationResultOfReleaseApproval
from ...models.get_release_approvals_order import GetReleaseApprovalsOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetReleaseApprovalsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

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

    params["status"] = status

    params["vesselId"] = vessel_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/release-approvals",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfReleaseApproval:
    if response.status_code == 200:
        response_200 = EnumerationResultOfReleaseApproval.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetReleaseApprovalsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> EnumerationResultOfReleaseApproval:
    """List release approvals

     The questions for a person: which version a release gets, whether a release is withdrawn, and
    whether a push that nobody can confirm is lost. Newest first. An administrator sees the tenant's,
    others those they were asked. status is a state: Open, Approved, Rejected, Stale or Closed.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (GetReleaseApprovalsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        vessel_id (str | Unset): Filter: vesselId

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: GetReleaseApprovalsOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
    status: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
) -> EnumerationResultOfReleaseApproval:
    """List release approvals

     The questions for a person: which version a release gets, whether a release is withdrawn, and
    whether a push that nobody can confirm is lost. Newest first. An administrator sees the tenant's,
    others those they were asked. status is a state: Open, Approved, Rejected, Stale or Closed.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (GetReleaseApprovalsOrder | Unset): CreatedDescending (default) or CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        status (str | Unset): Filter: status
        vessel_id (str | Unset): Filter: vesselId

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
            created_after=created_after,
            created_before=created_before,
            status=status,
            vessel_id=vessel_id,
        ),
        _parse_response,
    )
