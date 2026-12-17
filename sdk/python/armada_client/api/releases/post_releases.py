from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release import Release
from ...models.release_upsert_request import ReleaseUpsertRequest


def _get_kwargs(
    *,
    body: ReleaseUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Release:
    if response.status_code == 201:
        response_201 = Release.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ReleaseUpsertRequest,
) -> Release:
    """Create a release

     Creates a draft or shipped release record from linked voyages, missions, and check runs.

    Args:
        body (ReleaseUpsertRequest):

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
    body: ReleaseUpsertRequest,
) -> Release:
    """Create a release

     Creates a draft or shipped release record from linked voyages, missions, and check runs.

    Args:
        body (ReleaseUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
