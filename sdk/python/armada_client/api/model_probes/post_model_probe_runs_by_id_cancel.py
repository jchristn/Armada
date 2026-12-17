from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_probe_run import ModelProbeRun


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-probe-runs/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelProbeRun:
    if response.status_code == 200:
        response_200 = ModelProbeRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ModelProbeRun:
    """Cancel an Evaluate run

     Stops a Quick or Full Evaluate: no further probe, battery task or grading starts, the open battery
    mission is cancelled (releasing its dock and captain), and the run ends Cancelled with what finished
    kept; a Full run keeps a partial report marked incomplete. A run that already finished is returned
    unchanged. Global admins and tenant admins of the run's tenant only (403 otherwise); 404 when the
    run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> ModelProbeRun:
    """Cancel an Evaluate run

     Stops a Quick or Full Evaluate: no further probe, battery task or grading starts, the open battery
    mission is cancelled (releasing its dock and captain), and the run ends Cancelled with what finished
    kept; a Full run keeps a partial report marked incomplete. A run that already finished is returned
    unchanged. Global admins and tenant admins of the run's tenant only (403 otherwise); 404 when the
    run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
