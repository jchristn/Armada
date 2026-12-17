from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_endpoint import ModelEndpoint


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-endpoints/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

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
) -> ModelEndpoint:
    """Get a model endpoint

     Returns one model endpoint by ID. The API key is never returned.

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
) -> ModelEndpoint:
    """Get a model endpoint

     Returns one model endpoint by ID. The API key is never returned.

    Args:
        id (str): Model endpoint ID (mep_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
