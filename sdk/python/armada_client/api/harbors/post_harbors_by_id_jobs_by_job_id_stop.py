from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor_job_stop_result import HarborJobStopResult


def _get_kwargs(
    id: str,
    job_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors/{id}/jobs/{job_id}/stop".format(
            id=quote(str(id), safe=""),
            job_id=quote(str(job_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> HarborJobStopResult:
    if response.status_code == 200:
        response_200 = HarborJobStopResult.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = HarborJobStopResult.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    job_id: str,
    *,
    client: ArmadaClient,
) -> HarborJobStopResult:
    """[Experimental] Stop a Harbor job

     Asks a connected Harbor to stop one job by ID, for an agent no mission or captain still points at.
    202 when the stop was sent (the Harbor reports the exit), 200 when the job had already ended, 409
    when the Harbor is not connected.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        job_id (str): Job ID as listed by GET /api/v1/harbors/{id}/jobs

    """

    return client.call(
        _get_kwargs(
            id=id,
            job_id=job_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    job_id: str,
    *,
    client: ArmadaClient,
) -> HarborJobStopResult:
    """[Experimental] Stop a Harbor job

     Asks a connected Harbor to stop one job by ID, for an agent no mission or captain still points at.
    202 when the stop was sent (the Harbor reports the exit), 200 when the job had already ended, 409
    when the Harbor is not connected.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        job_id (str): Job ID as listed by GET /api/v1/harbors/{id}/jobs

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            job_id=job_id,
        ),
        _parse_response,
    )
