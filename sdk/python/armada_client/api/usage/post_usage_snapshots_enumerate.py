from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_usage_snapshot_view import EnumerationResultOfUsageSnapshotView
from ...models.usage_query_input import UsageQueryInput
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: UsageQueryInput | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/usage/snapshots/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfUsageSnapshotView:
    if response.status_code == 200:
        response_200 = EnumerationResultOfUsageSnapshotView.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: UsageQueryInput | Unset = UNSET,
) -> EnumerationResultOfUsageSnapshotView:
    """Enumerate usage snapshots

    Args:
        body (UsageQueryInput | Unset):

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
    body: UsageQueryInput | Unset = UNSET,
) -> EnumerationResultOfUsageSnapshotView:
    """Enumerate usage snapshots

    Args:
        body (UsageQueryInput | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
