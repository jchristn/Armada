from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_commit_page import VesselCommitPage
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    branch: str | Unset = UNSET,
    before: str | Unset = UNSET,
    cursor: str | Unset = UNSET,
    limit: int | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["branch"] = branch

    params["before"] = before

    params["cursor"] = cursor

    params["limit"] = limit

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/history/commits".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselCommitPage:
    if response.status_code == 200:
        response_200 = VesselCommitPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    branch: str | Unset = UNSET,
    before: str | Unset = UNSET,
    cursor: str | Unset = UNSET,
    limit: int | Unset = UNSET,
) -> VesselCommitPage:
    """List vessel commits

     Returns one page of a vessel branch's commit history, newest commit date first (git log --date-
    order), each commit with its author, committer, dates, message, and changed files with added and
    deleted lines (merge commits against their first parent; at most 200 files listed per commit,
    FilesTruncated set beyond that). Follow NextCursor for older pages: the cursor pins the branch tip
    the first page resolved, so commits that land later do not shift paging; pass it alone (branch and
    before are then ignored). NextCursor is null on the last page. Repository problems return 200 with
    Error set.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        branch (str | Unset): Branch to read (default: the vessel's default branch, else main);
            ignored with cursor
        before (str | Unset): Only commits with a commit date strictly before this instant (ISO
            8601; a bare yyyy-MM-dd means the start of that day in UTC); ignored with cursor
        cursor (str | Unset): Opaque cursor from the previous page's NextCursor
        limit (int | Unset): Page size, 1-200 (default 50)

    """

    return client.call(
        _get_kwargs(
            id=id,
            branch=branch,
            before=before,
            cursor=cursor,
            limit=limit,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    branch: str | Unset = UNSET,
    before: str | Unset = UNSET,
    cursor: str | Unset = UNSET,
    limit: int | Unset = UNSET,
) -> VesselCommitPage:
    """List vessel commits

     Returns one page of a vessel branch's commit history, newest commit date first (git log --date-
    order), each commit with its author, committer, dates, message, and changed files with added and
    deleted lines (merge commits against their first parent; at most 200 files listed per commit,
    FilesTruncated set beyond that). Follow NextCursor for older pages: the cursor pins the branch tip
    the first page resolved, so commits that land later do not shift paging; pass it alone (branch and
    before are then ignored). NextCursor is null on the last page. Repository problems return 200 with
    Error set.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        branch (str | Unset): Branch to read (default: the vessel's default branch, else main);
            ignored with cursor
        before (str | Unset): Only commits with a commit date strictly before this instant (ISO
            8601; a bare yyyy-MM-dd means the start of that day in UTC); ignored with cursor
        cursor (str | Unset): Opaque cursor from the previous page's NextCursor
        limit (int | Unset): Page size, 1-200 (default 50)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            branch=branch,
            before=before,
            cursor=cursor,
            limit=limit,
        ),
        _parse_response,
    )
