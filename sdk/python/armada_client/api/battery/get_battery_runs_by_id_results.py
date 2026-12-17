from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_battery_task_result import EnumerationResultOfBatteryTaskResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["status"] = status

    params["order"] = order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/battery/runs/{id}/results".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: str | Unset = UNSET,
) -> EnumerationResultOfBatteryTaskResult:
    """List a battery run's results

     One page of the run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation, with the
    grader's evidence and the captain's raw output), paged in the database. status filters by outcome;
    order is CreatedDescending (default) or CreatedAscending, with the id as the tie-break. maxResults
    1-1000 (default 10). 404 when the run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID (bat_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Outcome filter: Passed, Failed, CouldNotRun or PendingEvaluation
        order (str | Unset): CreatedDescending (default) or CreatedAscending

    """

    return client.call(
        _get_kwargs(
            id=id,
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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    order: str | Unset = UNSET,
) -> EnumerationResultOfBatteryTaskResult:
    """List a battery run's results

     One page of the run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation, with the
    grader's evidence and the captain's raw output), paged in the database. status filters by outcome;
    order is CreatedDescending (default) or CreatedAscending, with the id as the tie-break. maxResults
    1-1000 (default 10). 404 when the run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID (bat_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Outcome filter: Passed, Failed, CouldNotRun or PendingEvaluation
        order (str | Unset): CreatedDescending (default) or CreatedAscending

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            order=order,
        ),
        _parse_response,
    )
