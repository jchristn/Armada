from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_rebuild_status import ServerRebuildStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/server/rollback",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerRebuildStatus:
    if response.status_code == 200:
        response_200 = ServerRebuildStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ServerRebuildStatus:
    """[Experimental] Roll back the last rebuild

     Reverts to the previous slot after a successful rebuild. When the rebuild migrated the database
    schema, the pre-rebuild backup is restored first (discarding data written since cutover); otherwise
    the previous slot is relaunched with no restore. Then this instance stops so the previous slot
    binds.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ServerRebuildStatus:
    """[Experimental] Roll back the last rebuild

     Reverts to the previous slot after a successful rebuild. When the rebuild migrated the database
    schema, the pre-rebuild backup is restored first (discarding data written since cutover); otherwise
    the previous slot is relaunched with no restore. Then this instance stops so the previous slot
    binds.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
