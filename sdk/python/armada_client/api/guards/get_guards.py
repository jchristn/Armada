from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.guard_table import GuardTable


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/guards",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> GuardTable:
    if response.status_code == 200:
        response_200 = GuardTable.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> GuardTable:
    """Get the guards

     Every guard with what it counts, what it does when it trips, and the server's limits (Server), and
    the limits that people set over them for the tenant, for the team of an executive or for one lineage
    (Set). StricterOnly is true on a hosted server, where a tenant may be stricter than the server and
    never looser.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> GuardTable:
    """Get the guards

     Every guard with what it counts, what it does when it trips, and the server's limits (Server), and
    the limits that people set over them for the tenant, for the team of an executive or for one lineage
    (Set). StricterOnly is true on a hosted server, where a tenant may be stricter than the server and
    never looser.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
