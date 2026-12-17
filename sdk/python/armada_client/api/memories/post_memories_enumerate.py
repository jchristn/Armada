from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_memory import EnumerationResultOfMemory
from ...models.memory_enumerate_request import MemoryEnumerateRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: MemoryEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/memories/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfMemory:
    if response.status_code == 200:
        response_200 = EnumerationResultOfMemory.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: MemoryEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """Enumerate memories

     Paginated enumeration of the memories visible to the caller with filtering and sorting. Accepts
    every EnumerationQuery field plus search, type, topic, topicContains, vesselName, summaryContains,
    scope, minSalience, and sortBy. Order is the sort direction. Without sortBy or order, results are
    ordered by salience, then newest first.

    Args:
        body (MemoryEnumerateRequest | Unset):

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
    body: MemoryEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfMemory:
    """Enumerate memories

     Paginated enumeration of the memories visible to the caller with filtering and sorting. Accepts
    every EnumerationQuery field plus search, type, topic, topicContains, vesselName, summaryContains,
    scope, minSalience, and sortBy. Order is the sort direction. Without sortBy or order, results are
    ordered by salience, then newest first.

    Args:
        body (MemoryEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
