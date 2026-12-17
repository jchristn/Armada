from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_release import EnumerationResultOfRelease
from ...models.release_query import ReleaseQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ReleaseQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRelease:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRelease.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ReleaseQuery | Unset = UNSET,
) -> EnumerationResultOfRelease:
    """Enumerate releases

     Paginated release enumeration using a JSON body and optional querystring overrides.

    Args:
        body (ReleaseQuery | Unset):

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
    body: ReleaseQuery | Unset = UNSET,
) -> EnumerationResultOfRelease:
    """Enumerate releases

     Paginated release enumeration using a JSON body and optional querystring overrides.

    Args:
        body (ReleaseQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
