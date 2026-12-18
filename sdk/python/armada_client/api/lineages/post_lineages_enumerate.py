import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_lineage import EnumerationResultOfLineage
from ...models.lineage_enumerate_request import LineageEnumerateRequest
from ...models.post_lineages_enumerate_order import PostLineagesEnumerateOrder
from ...models.post_lineages_enumerate_root_kind import PostLineagesEnumerateRootKind
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: LineageEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    root_kind: PostLineagesEnumerateRootKind | Unset = UNSET,
    root_reference: str | Unset = UNSET,
    root_employee_id: str | Unset = UNSET,
    root_lineage_id: str | Unset = UNSET,
    caused_by_lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostLineagesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_root_kind: str | Unset = UNSET
    if not isinstance(root_kind, Unset):
        json_root_kind = root_kind.value

    params["rootKind"] = json_root_kind

    params["rootReference"] = root_reference

    params["rootEmployeeId"] = root_employee_id

    params["rootLineageId"] = root_lineage_id

    params["causedByLineageId"] = caused_by_lineage_id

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
        "url": "/api/v1/lineages/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfLineage:
    if response.status_code == 200:
        response_200 = EnumerationResultOfLineage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: LineageEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    root_kind: PostLineagesEnumerateRootKind | Unset = UNSET,
    root_reference: str | Unset = UNSET,
    root_employee_id: str | Unset = UNSET,
    root_lineage_id: str | Unset = UNSET,
    caused_by_lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostLineagesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfLineage:
    """Enumerate lineages

     One page of lineages, newest first. A lineage joins everything that one piece of work caused. An
    administrator sees those of the tenant; anyone else sees the ones that run for them. Filters: Status
    (Open, Frozen or Closed), RootKind, RootReference, RootEmployeeId, RootLineageId, CausedByLineageId
    and the created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        root_kind (PostLineagesEnumerateRootKind | Unset): Filter: rootKind
        root_reference (str | Unset): Filter: rootReference
        root_employee_id (str | Unset): Filter: rootEmployeeId
        root_lineage_id (str | Unset): Filter: rootLineageId
        caused_by_lineage_id (str | Unset): Filter: causedByLineageId
        status (str | Unset): Filter: status
        order (PostLineagesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (LineageEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            root_kind=root_kind,
            root_reference=root_reference,
            root_employee_id=root_employee_id,
            root_lineage_id=root_lineage_id,
            caused_by_lineage_id=caused_by_lineage_id,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: LineageEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    root_kind: PostLineagesEnumerateRootKind | Unset = UNSET,
    root_reference: str | Unset = UNSET,
    root_employee_id: str | Unset = UNSET,
    root_lineage_id: str | Unset = UNSET,
    caused_by_lineage_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostLineagesEnumerateOrder | Unset = UNSET,
    created_after: datetime.datetime | Unset = UNSET,
    created_before: datetime.datetime | Unset = UNSET,
) -> EnumerationResultOfLineage:
    """Enumerate lineages

     One page of lineages, newest first. A lineage joins everything that one piece of work caused. An
    administrator sees those of the tenant; anyone else sees the ones that run for them. Filters: Status
    (Open, Frozen or Closed), RootKind, RootReference, RootEmployeeId, RootLineageId, CausedByLineageId
    and the created-time range. Query string values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        root_kind (PostLineagesEnumerateRootKind | Unset): Filter: rootKind
        root_reference (str | Unset): Filter: rootReference
        root_employee_id (str | Unset): Filter: rootEmployeeId
        root_lineage_id (str | Unset): Filter: rootLineageId
        caused_by_lineage_id (str | Unset): Filter: causedByLineageId
        status (str | Unset): Filter: status
        order (PostLineagesEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        created_after (datetime.datetime | Unset): Only records created after this time (ISO 8601)
        created_before (datetime.datetime | Unset): Only records created before this time (ISO
            8601)
        body (LineageEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            root_kind=root_kind,
            root_reference=root_reference,
            root_employee_id=root_employee_id,
            root_lineage_id=root_lineage_id,
            caused_by_lineage_id=caused_by_lineage_id,
            status=status,
            order=order,
            created_after=created_after,
            created_before=created_before,
        ),
        _parse_response,
    )
