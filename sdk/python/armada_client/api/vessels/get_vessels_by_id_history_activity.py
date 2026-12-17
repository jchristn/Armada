from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_commit_activity import VesselCommitActivity
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    branch: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    utc_offset_minutes: int | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["branch"] = branch

    params["from"] = from_

    params["to"] = to

    params["utcOffsetMinutes"] = utc_offset_minutes

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/history/activity".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselCommitActivity:
    if response.status_code == 200:
        response_200 = VesselCommitActivity.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    branch: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    utc_offset_minutes: int | Unset = UNSET,
) -> VesselCommitActivity:
    """Get vessel commit activity

     Returns per-day commit counts on a vessel branch for the history heatmap: one zero-filled entry per
    day from 'from' to 'to' inclusive, bucketed by committer date shifted by utcOffsetMinutes, plus the
    range total, the largest day count, and the committer dates of the first and last commits on the
    branch. Repository problems (no local clone yet, unknown branch, git failure) return 200 with Error
    set.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        branch (str | Unset): Branch to read (default: the vessel's default branch, else main)
        from_ (str | Unset): First day, yyyy-MM-dd (default: 364 days before 'to')
        to (str | Unset): Last day, yyyy-MM-dd, inclusive (default: today in the offset); at most
            1830 days after 'from'
        utc_offset_minutes (int | Unset): UTC offset in minutes to bucket days in, -840 to 840
            (default 0)

    """

    return client.call(
        _get_kwargs(
            id=id,
            branch=branch,
            from_=from_,
            to=to,
            utc_offset_minutes=utc_offset_minutes,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    branch: str | Unset = UNSET,
    from_: str | Unset = UNSET,
    to: str | Unset = UNSET,
    utc_offset_minutes: int | Unset = UNSET,
) -> VesselCommitActivity:
    """Get vessel commit activity

     Returns per-day commit counts on a vessel branch for the history heatmap: one zero-filled entry per
    day from 'from' to 'to' inclusive, bucketed by committer date shifted by utcOffsetMinutes, plus the
    range total, the largest day count, and the committer dates of the first and last commits on the
    branch. Repository problems (no local clone yet, unknown branch, git failure) return 200 with Error
    set.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        branch (str | Unset): Branch to read (default: the vessel's default branch, else main)
        from_ (str | Unset): First day, yyyy-MM-dd (default: 364 days before 'to')
        to (str | Unset): Last day, yyyy-MM-dd, inclusive (default: today in the offset); at most
            1830 days after 'from'
        utc_offset_minutes (int | Unset): UTC offset in minutes to bucket days in, -840 to 840
            (default 0)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            branch=branch,
            from_=from_,
            to=to,
            utc_offset_minutes=utc_offset_minutes,
        ),
        _parse_response,
    )
