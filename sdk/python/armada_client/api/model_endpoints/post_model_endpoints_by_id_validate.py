from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_endpoint_probe_result import ModelEndpointProbeResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-endpoints/{id}/validate".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelEndpointProbeResult:
    if response.status_code == 200:
        response_200 = ModelEndpointProbeResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ModelEndpointProbeResult:
    """Validate a model endpoint

     Issues a real request (embedding for embedding endpoints, a short completion for inference
    endpoints) to validate connectivity to the configured model, and updates the endpoint's health
    status.

    Args:
        id (str): Model endpoint ID (mep_ prefix)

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
) -> ModelEndpointProbeResult:
    """Validate a model endpoint

     Issues a real request (embedding for embedding endpoints, a short completion for inference
    endpoints) to validate connectivity to the configured model, and updates the endpoint's health
    status.

    Args:
        id (str): Model endpoint ID (mep_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
