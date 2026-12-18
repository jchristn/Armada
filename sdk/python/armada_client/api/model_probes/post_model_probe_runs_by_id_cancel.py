from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.model_probe_run import ModelProbeRun
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-probe-runs/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ModelProbeRun:
    if response.status_code == 200:
        response_200 = ModelProbeRun.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelProbeRun:
    """Cancel an Evaluate run

     Stops a Quick or Full Evaluate: no further probe, battery task or grading starts, the open battery
    mission is cancelled (releasing its dock and captain), and the run ends Cancelled with what finished
    kept; a Full run keeps a partial report marked incomplete. A run that already finished is returned
    unchanged. Global admins and tenant admins of the run's tenant only (403 otherwise); 404 when the
    run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelProbeRun:
    """Cancel an Evaluate run

     Stops a Quick or Full Evaluate: no further probe, battery task or grading starts, the open battery
    mission is cancelled (releasing its dock and captain), and the run ends Cancelled with what finished
    kept; a Full run keeps a partial report marked incomplete. A run that already finished is returned
    unchanged. Global admins and tenant admins of the run's tenant only (403 otherwise); 404 when the
    run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
