from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_purge_request import BlackBoxPurgeRequest
from ...models.black_box_purge_result import BlackBoxPurgeResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxPurgeRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/purge",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxPurgeResult:
    if response.status_code == 200:
        response_200 = BlackBoxPurgeResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxPurgeRequest | Unset = UNSET,
) -> BlackBoxPurgeResult:
    """Purge black box entries by filter

     Deletes every entry matching the filters (BlackBoxEnumerateRequest fields), oldest first, up to
    maxEntries (1 to 100000, default 10000). dryRun defaults to true and reports what would go (matched,
    a sample of ids, bytes) without deleting; pinned entries are skipped unless includePinned. Global
    admins only.

    Args:
        body (BlackBoxPurgeRequest | Unset):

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
    body: BlackBoxPurgeRequest | Unset = UNSET,
) -> BlackBoxPurgeResult:
    """Purge black box entries by filter

     Deletes every entry matching the filters (BlackBoxEnumerateRequest fields), oldest first, up to
    maxEntries (1 to 100000, default 10000). dryRun defaults to true and reports what would go (matched,
    a sample of ids, bytes) without deleting; pinned entries are skipped unless includePinned. Global
    admins only.

    Args:
        body (BlackBoxPurgeRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
