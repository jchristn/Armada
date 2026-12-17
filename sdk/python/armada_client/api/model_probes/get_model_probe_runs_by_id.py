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
        "method": "get",
        "url": "/api/v1/model-probe-runs/{id}".format(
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
    """Get an Evaluate run

     The run with its per-probe results (one per probe; Pass, Fail or CouldNotRun with the reason). 404
    when the run does not exist or belongs to another tenant.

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
    """Get an Evaluate run

     The run with its per-probe results (one per probe; Pass, Fail or CouldNotRun with the reason). 404
    when the run does not exist or belongs to another tenant.

    Args:
        id (str): Run ID

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
