from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_search_request import BlackBoxSearchRequest
from ...models.enumeration_result_of_black_box_entry_summary import EnumerationResultOfBlackBoxEntrySummary


def _get_kwargs(
    *,
    body: BlackBoxSearchRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/search",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxEntrySummary:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxEntrySummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxSearchRequest,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """Search black box entries

     Full-text search over the reason, summary and notes of the entries visible to the caller, with the
    same filters and paging as POST /api/v1/blackbox/enumerate. query is required (1 to 200 characters);
    400 InvalidArgument otherwise.

    Args:
        body (BlackBoxSearchRequest):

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
    body: BlackBoxSearchRequest,
) -> EnumerationResultOfBlackBoxEntrySummary:
    """Search black box entries

     Full-text search over the reason, summary and notes of the entries visible to the caller, with the
    same filters and paging as POST /api/v1/blackbox/enumerate. query is required (1 to 200 characters);
    400 InvalidArgument otherwise.

    Args:
        body (BlackBoxSearchRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
