from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_endpoint import ModelEndpoint
from ...models.model_endpoint_input import ModelEndpointInput


def _get_kwargs(
    id: str,
    *,
    body: ModelEndpointInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/model-endpoints/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelEndpoint:
    if response.status_code == 200:
        response_200 = ModelEndpoint.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ModelEndpointInput,
) -> ModelEndpoint:
    """Update a model endpoint

     Updates a model endpoint. Omit apiKey to keep the stored key; send apiKey to replace it.

    Args:
        id (str): Model endpoint ID (mep_ prefix)
        body (ModelEndpointInput):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ModelEndpointInput,
) -> ModelEndpoint:
    """Update a model endpoint

     Updates a model endpoint. Omit apiKey to keep the stored key; send apiKey to replace it.

    Args:
        id (str): Model endpoint ID (mep_ prefix)
        body (ModelEndpointInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
