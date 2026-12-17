from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.synthetic_activity_request import SyntheticActivityRequest
from ...models.synthetic_activity_result import SyntheticActivityResult


def _get_kwargs(
    *,
    body: SyntheticActivityRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/activity/synthetic",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> SyntheticActivityResult:
    if response.status_code == 200:
        response_200 = SyntheticActivityResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SyntheticActivityRequest,
) -> SyntheticActivityResult:
    """Generate historical synthetic activity for screenshots

     Global admin only. Generates terminal missions, requests, events, read signals, and disabled
    screenshot Harbor metrics without executing work. Fixed profiles replay without overwriting existing
    records.

    Args:
        body (SyntheticActivityRequest):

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
    body: SyntheticActivityRequest,
) -> SyntheticActivityResult:
    """Generate historical synthetic activity for screenshots

     Global admin only. Generates terminal missions, requests, events, read signals, and disabled
    screenshot Harbor metrics without executing work. Fixed profiles replay without overwriting existing
    records.

    Args:
        body (SyntheticActivityRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
