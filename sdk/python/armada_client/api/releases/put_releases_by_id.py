from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release import Release
from ...models.release_upsert_request import ReleaseUpsertRequest


def _get_kwargs(
    id: str,
    *,
    body: ReleaseUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/releases/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Release:
    if response.status_code == 200:
        response_200 = Release.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ReleaseUpsertRequest,
) -> Release:
    """Update a release

     Updates a release record and revalidates its linked work.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseUpsertRequest):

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
    body: ReleaseUpsertRequest,
) -> Release:
    """Update a release

     Updates a release record and revalidates its linked work.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
