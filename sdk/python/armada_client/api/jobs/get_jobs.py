from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_job import EnumerationResultOfJob
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    kind: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["status"] = status

    params["kind"] = kind

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/jobs",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfJob:
    if response.status_code == 200:
        response_200 = EnumerationResultOfJob.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    kind: str | Unset = UNSET,
) -> EnumerationResultOfJob:
    """List one page of background jobs

     Returns one page of background jobs newest first, scoped to the caller: maxResults (1-1000, default
    100), skip, continuationToken, status (comma-separated: Queued, Running, Succeeded, Failed,
    Cancelled), and kind. Without parameters it returns the first page; it never returns every job.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Comma-separated job statuses, e.g. Queued,Running
        kind (str | Unset): Job kind, e.g. Report

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            kind=kind,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    kind: str | Unset = UNSET,
) -> EnumerationResultOfJob:
    """List one page of background jobs

     Returns one page of background jobs newest first, scoped to the caller: maxResults (1-1000, default
    100), skip, continuationToken, status (comma-separated: Queued, Running, Succeeded, Failed,
    Cancelled), and kind. Without parameters it returns the first page; it never returns every job.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Comma-separated job statuses, e.g. Queued,Running
        kind (str | Unset): Job kind, e.g. Report

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            kind=kind,
        ),
        _parse_response,
    )
