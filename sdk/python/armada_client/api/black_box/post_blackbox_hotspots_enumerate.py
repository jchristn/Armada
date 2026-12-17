from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_hotspot_enumerate_request import BlackBoxHotspotEnumerateRequest
from ...models.enumeration_result_of_black_box_hotspot import EnumerationResultOfBlackBoxHotspot
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxHotspotEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/hotspots/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxHotspot:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxHotspot.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxHotspotEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxHotspot:
    """Enumerate black box hotspots

     One page of directories that recur in black box file rows (conflicted, dirty, out of scope and so
    on), most entries first: vesselId, directory, fileCount, entryCount, lastSeenUtc. Filters: vesselId,
    role (BlackBoxFileRoleEnum), createdAfter, createdBefore.

    Args:
        body (BlackBoxHotspotEnumerateRequest | Unset):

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
    body: BlackBoxHotspotEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxHotspot:
    """Enumerate black box hotspots

     One page of directories that recur in black box file rows (conflicted, dirty, out of scope and so
    on), most entries first: vesselId, directory, fileCount, entryCount, lastSeenUtc. Filters: vesselId,
    role (BlackBoxFileRoleEnum), createdAfter, createdBefore.

    Args:
        body (BlackBoxHotspotEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
