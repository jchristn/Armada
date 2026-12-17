from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mission_delete_result import MissionDeleteResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    cascade: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["cascade"] = cascade

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/missions/{id}/purge".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MissionDeleteResult:
    if response.status_code == 200:
        response_200 = MissionDeleteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    cascade: bool | Unset = UNSET,
) -> MissionDeleteResult:
    """Permanently delete a mission

     Permanently deletes a mission from the database. This cannot be undone. A hierarchy parent with
    unfinished descendants returns 409 unless cascade=true, which also deletes its subtree.

    Args:
        id (str): Mission ID (msn_ prefix)
        cascade (bool | Unset): true also deletes the mission's descendants

    """

    return client.call(
        _get_kwargs(
            id=id,
            cascade=cascade,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    cascade: bool | Unset = UNSET,
) -> MissionDeleteResult:
    """Permanently delete a mission

     Permanently deletes a mission from the database. This cannot be undone. A hierarchy parent with
    unfinished descendants returns 409 unless cascade=true, which also deletes its subtree.

    Args:
        id (str): Mission ID (msn_ prefix)
        cascade (bool | Unset): true also deletes the mission's descendants

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            cascade=cascade,
        ),
        _parse_response,
    )
