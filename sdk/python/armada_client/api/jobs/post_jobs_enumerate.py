from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_job import EnumerationResultOfJob
from ...models.job_query import JobQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: JobQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/jobs/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfJob:
    if response.status_code == 200:
        response_200 = EnumerationResultOfJob.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: JobQuery | Unset = UNSET,
) -> EnumerationResultOfJob:
    """Enumerate background jobs

     One page of background jobs newest first, scoped to the caller. The JSON body (JobQuery) carries
    Statuses, Kind, MaxResults (1-1000, default 100), Skip and ContinuationToken; maxResults, skip and
    continuationToken querystring values override it.

    Args:
        body (JobQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: JobQuery | Unset = UNSET,
) -> EnumerationResultOfJob:
    """Enumerate background jobs

     One page of background jobs newest first, scoped to the caller. The JSON body (JobQuery) carries
    Statuses, Kind, MaxResults (1-1000, default 100), Skip and ContinuationToken; maxResults, skip and
    continuationToken querystring values override it.

    Args:
        body (JobQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
