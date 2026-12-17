from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_push_device import EnumerationResultOfPushDevice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/push/devices/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfPushDevice:
    if response.status_code == 200:
        response_200 = EnumerationResultOfPushDevice.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfPushDevice:
    """Enumerate push devices

     One page of the caller's devices (oldest first). A tenant admin may filter by userId within their
    tenant; a global admin may filter by userId and tenantId. Paging and filters come from the JSON body
    (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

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
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfPushDevice:
    """Enumerate push devices

     One page of the caller's devices (oldest first). A tenant admin may filter by userId within their
    tenant; a global admin may filter by userId and tenantId. Paging and filters come from the JSON body
    (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
