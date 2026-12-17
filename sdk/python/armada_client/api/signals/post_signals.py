from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.signal import Signal
from ...models.signal_input import SignalInput


def _get_kwargs(
    *,
    body: SignalInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/signals",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Signal:
    if response.status_code == 201:
        response_201 = Signal.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SignalInput,
) -> Signal:
    """Send a signal

     Creates a new signal (message between admiral and captains).

    Args:
        body (SignalInput):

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
    body: SignalInput,
) -> Signal:
    """Send a signal

     Creates a new signal (message between admiral and captains).

    Args:
        body (SignalInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
