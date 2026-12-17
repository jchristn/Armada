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
        "method": "post",
        "url": "/api/v1/model-endpoints/{id}/duplicate".format(
            id=quote(str(id), safe=""),
        ),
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
    id: str,
    *,
    client: ArmadaClient,
    body: ModelEndpointInput,
) -> ModelEndpoint:
    """Duplicate a model endpoint

     Create an edited copy with a new ID and fresh health state. Requires edit permission on the source.
    Omitted apiKey and null extra-header values inherit stored secrets server-side; reads never expose
    them. No inference request is made.

    Args:
        id (str): Source model endpoint ID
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
    """Duplicate a model endpoint

     Create an edited copy with a new ID and fresh health state. Requires edit permission on the source.
    Omitted apiKey and null extra-header values inherit stored secrets server-side; reads never expose
    them. No inference request is made.

    Args:
        id (str): Source model endpoint ID
        body (ModelEndpointInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
