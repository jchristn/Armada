from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_preview import ReleasePreview
from ...models.release_start_request import ReleaseStartRequest


def _get_kwargs(
    *,
    body: ReleaseStartRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/preview",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleasePreview:
    if response.status_code == 200:
        response_200 = ReleasePreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ReleaseStartRequest,
) -> ReleasePreview:
    """Preview a release

     Says what a release of a vessel would do, and starts nothing: the proposed version and why, the
    changes since the last release, the files that would change, the packages and where they would go,
    the commands, the secrets by name, the repositories that use them, and every condition that does not
    hold yet.

    Args:
        body (ReleaseStartRequest):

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
    body: ReleaseStartRequest,
) -> ReleasePreview:
    """Preview a release

     Says what a release of a vessel would do, and starts nothing: the proposed version and why, the
    changes since the last release, the files that would change, the packages and where they would go,
    the commands, the secrets by name, the repositories that use them, and every condition that does not
    hold yet.

    Args:
        body (ReleaseStartRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
