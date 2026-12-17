from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_endpoint import ModelEndpoint
from ...models.model_endpoint_input import ModelEndpointInput


def _get_kwargs(
    *,
    body: ModelEndpointInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-endpoints",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelEndpoint:
    if response.status_code == 201:
        response_201 = ModelEndpoint.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ModelEndpointInput,
) -> ModelEndpoint:
    """Create a model endpoint

     Creates an embedding or inference endpoint. Supply the API key via the write-only apiKey field; it
    is stored but never returned.

    Args:
        body (ModelEndpointInput):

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
    body: ModelEndpointInput,
) -> ModelEndpoint:
    """Create a model endpoint

     Creates an embedding or inference endpoint. Supply the API key via the write-only apiKey field; it
    is stored but never returned.

    Args:
        body (ModelEndpointInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
