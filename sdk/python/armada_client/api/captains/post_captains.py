from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain import Captain
from ...models.captain_input import CaptainInput


def _get_kwargs(
    *,
    body: CaptainInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Captain:
    if response.status_code == 201:
        response_201 = Captain.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CaptainInput,
) -> Captain:
    """Create a captain

     Registers a new captain (AI agent).

    Args:
        body (CaptainInput):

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
    body: CaptainInput,
) -> Captain:
    """Create a captain

     Registers a new captain (AI agent).

    Args:
        body (CaptainInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
