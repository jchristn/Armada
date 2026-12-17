from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_endpoint_health_sweep_response import ModelEndpointHealthSweepResponse


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-endpoints/health-check",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelEndpointHealthSweepResponse:
    if response.status_code == 200:
        response_200 = ModelEndpointHealthSweepResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ModelEndpointHealthSweepResponse:
    """Run a health sweep

     Probes all enabled endpoints, deduplicated by base URL, and refreshes their health status. Returns
    the number of distinct base URLs probed.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ModelEndpointHealthSweepResponse:
    """Run a health sweep

     Probes all enabled endpoints, deduplicated by base URL, and refreshes their health status. Returns
    the number of distinct base URLs probed.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
