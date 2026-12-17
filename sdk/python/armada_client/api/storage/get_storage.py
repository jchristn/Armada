from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.storage_snapshot import StorageSnapshot


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/storage",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> StorageSnapshot:
    if response.status_code == 200:
        response_200 = StorageSnapshot.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> StorageSnapshot:
    """Read cached storage inventory

     Global administrators only. Returns bounded cached database, retention and process-local history
    measurements with host totals (HostCount, FreshHostCount, ObservedFileBytes). Host reports are not
    embedded: page them with GET /api/v1/storage/hosts. History breakdowns keep the 24 largest entries
    and fold the rest into one (other) entry. Does not trigger scans. Logical file bytes and database
    allocation are separate quantities.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> StorageSnapshot:
    """Read cached storage inventory

     Global administrators only. Returns bounded cached database, retention and process-local history
    measurements with host totals (HostCount, FreshHostCount, ObservedFileBytes). Host reports are not
    embedded: page them with GET /api/v1/storage/hosts. History breakdowns keep the 24 largest entries
    and fold the rest into one (other) entry. Does not trigger scans. Logical file bytes and database
    allocation are separate quantities.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
