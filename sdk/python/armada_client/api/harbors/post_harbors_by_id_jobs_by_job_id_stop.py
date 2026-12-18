from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor_job_stop_result import HarborJobStopResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    job_id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors/{id}/jobs/{job_id}/stop".format(
            id=quote(str(id), safe=""),
            job_id=quote(str(job_id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> HarborJobStopResult | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = HarborJobStopResult.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = HarborJobStopResult.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    job_id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> HarborJobStopResult | IdempotentReplayNotice:
    """[Experimental] Stop a Harbor job

     Asks a connected Harbor to stop one job by ID, for an agent no mission or captain still points at.
    202 when the stop was sent (the Harbor reports the exit), 200 when the job had already ended, 409
    when the Harbor is not connected.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        job_id (str): Job ID as listed by GET /api/v1/harbors/{id}/jobs
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            job_id=job_id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    job_id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> HarborJobStopResult | IdempotentReplayNotice:
    """[Experimental] Stop a Harbor job

     Asks a connected Harbor to stop one job by ID, for an agent no mission or captain still points at.
    202 when the stop was sent (the Harbor reports the exit), 200 when the job had already ended, 409
    when the Harbor is not connected.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        job_id (str): Job ID as listed by GET /api/v1/harbors/{id}/jobs
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            job_id=job_id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
