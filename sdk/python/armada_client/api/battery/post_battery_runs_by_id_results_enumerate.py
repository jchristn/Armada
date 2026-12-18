from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_battery_task_result import EnumerationResultOfBatteryTaskResult
from ...models.post_battery_runs_by_id_results_enumerate_order import PostBatteryRunsByIdResultsEnumerateOrder
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostBatteryRunsByIdResultsEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["status"] = status

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/runs/{id}/results/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBatteryTaskResult:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBatteryTaskResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostBatteryRunsByIdResultsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfBatteryTaskResult:
    """Enumerate a battery run's results

     One page of the run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation, with the
    grader's evidence and the captain's raw output), paged in the database. status filters by outcome;
    order is CreatedDescending (default) or CreatedAscending, with the id as the tie-break. maxResults
    1-1000 (default 10). 404 when the run does not exist or belongs to another tenant. The JSON body is
    an EnumerationQuery; querystring values override it.

    Args:
        id (str): Run ID (bat_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        order (PostBatteryRunsByIdResultsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: PostBatteryRunsByIdResultsEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfBatteryTaskResult:
    """Enumerate a battery run's results

     One page of the run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation, with the
    grader's evidence and the captain's raw output), paged in the database. status filters by outcome;
    order is CreatedDescending (default) or CreatedAscending, with the id as the tie-break. maxResults
    1-1000 (default 10). 404 when the run does not exist or belongs to another tenant. The JSON body is
    an EnumerationQuery; querystring values override it.

    Args:
        id (str): Run ID (bat_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        order (PostBatteryRunsByIdResultsEnumerateOrder | Unset): CreatedDescending (default) or
            CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            order=order,
        ),
        _parse_response,
    )
