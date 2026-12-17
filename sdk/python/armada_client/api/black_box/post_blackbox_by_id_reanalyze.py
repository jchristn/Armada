from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_entry import BlackBoxEntry


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/reanalyze".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxEntry:
    if response.status_code == 200:
        response_200 = BlackBoxEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxEntry:
    """Re-run enrichment and analysis of a black box entry

     Re-runs the enrichers and the advisor on the entry with the current rules and rewrites record.json
    and the briefs. Tenant admins and global admins only.

    Args:
        id (str): Black box entry ID (bbx_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxEntry:
    """Re-run enrichment and analysis of a black box entry

     Re-runs the enrichers and the advisor on the entry with the current rules and rewrites record.json
    and the briefs. Tenant admins and global admins only.

    Args:
        id (str): Black box entry ID (bbx_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
