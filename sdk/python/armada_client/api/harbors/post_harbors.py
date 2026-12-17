from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor import Harbor
from ...models.harbor_input import HarborInput


def _get_kwargs(
    *,
    body: HarborInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Harbor:
    if response.status_code == 201:
        response_201 = Harbor.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: HarborInput,
) -> Harbor:
    """[Experimental] Register a Harbor

     Pre-registers a Harbor. A Harbor also self-registers on first handshake. Capabilities may hold at
    most 256 entries (400 with Data.Code CollectionLimitExceeded otherwise).

    Args:
        body (HarborInput):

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
    body: HarborInput,
) -> Harbor:
    """[Experimental] Register a Harbor

     Pre-registers a Harbor. A Harbor also self-registers on first handshake. Capabilities may hold at
    most 256 entries (400 with Data.Code CollectionLimitExceeded otherwise).

    Args:
        body (HarborInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
