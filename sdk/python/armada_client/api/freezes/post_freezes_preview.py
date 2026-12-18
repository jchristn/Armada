from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.freeze_preview import FreezePreview
from ...models.freeze_request import FreezeRequest


def _get_kwargs(
    *,
    body: FreezeRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/freezes/preview",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FreezePreview:
    if response.status_code == 200:
        response_200 = FreezePreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FreezeRequest,
) -> FreezePreview:
    """Preview a freeze

     The work that the freeze would hold and the work that runs now, which Cancel would stop. Writes
    nothing.

    Args:
        body (FreezeRequest):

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
    body: FreezeRequest,
) -> FreezePreview:
    """Preview a freeze

     The work that the freeze would hold and the work that runs now, which Cancel would stop. Writes
    nothing.

    Args:
        body (FreezeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
