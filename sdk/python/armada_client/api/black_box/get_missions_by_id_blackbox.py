from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_entry import BlackBoxEntry
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    include_record: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["includeRecord"] = include_record

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/blackbox".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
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
    include_record: bool | Unset = UNSET,
) -> BlackBoxEntry:
    """Get a mission's current black box entry

     The mission's current black box entry with its versioned record (set includeRecord=false for the
    index row only). 404 BlackBoxNotFound when the mission has no entry, does not exist, or belongs to
    another tenant (no existence leak). The mission read (GET /api/v1/missions/{id}) carries
    LastBlackBoxEntryId.

    Args:
        id (str): Mission ID (msn_ prefix)
        include_record (bool | Unset): Include the record (default true)

    """

    return client.call(
        _get_kwargs(
            id=id,
            include_record=include_record,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    include_record: bool | Unset = UNSET,
) -> BlackBoxEntry:
    """Get a mission's current black box entry

     The mission's current black box entry with its versioned record (set includeRecord=false for the
    index row only). 404 BlackBoxNotFound when the mission has no entry, does not exist, or belongs to
    another tenant (no existence leak). The mission read (GET /api/v1/missions/{id}) carries
    LastBlackBoxEntryId.

    Args:
        id (str): Mission ID (msn_ prefix)
        include_record (bool | Unset): Include the record (default true)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            include_record=include_record,
        ),
        _parse_response,
    )
