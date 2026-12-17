from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_browse_result import VesselBrowseResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    path: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["path"] = path

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/import/browse",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselBrowseResult:
    if response.status_code == 200:
        response_200 = VesselBrowseResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    path: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> VesselBrowseResult:
    """Browse directories for import

     Lists one page of the browsable subdirectories of a directory on the Admiral host by name, flagging
    git repositories and worktrees (only the page is inspected). Without a path, lists the allowed roots
    (Import.AllowedRoots, or the user profile directory when none are configured). Excluded and dot-
    prefixed names are skipped. ContinuationToken and TotalRecords describe the directory; Truncated is
    set when it has more entries than the browse examines. Requires TenantAdmin.

    Args:
        path (str | Unset): Directory to list, base64url-encoded (UTF-8). A plain absolute path is
            also accepted. Omit to list the allowed roots.
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            path=path,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    path: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> VesselBrowseResult:
    """Browse directories for import

     Lists one page of the browsable subdirectories of a directory on the Admiral host by name, flagging
    git repositories and worktrees (only the page is inspected). Without a path, lists the allowed roots
    (Import.AllowedRoots, or the user profile directory when none are configured). Excluded and dot-
    prefixed names are skipped. ContinuationToken and TotalRecords describe the directory; Truncated is
    set when it has more entries than the browse examines. Requires TenantAdmin.

    Args:
        path (str | Unset): Directory to list, base64url-encoded (UTF-8). A plain absolute path is
            also accepted. Omit to list the allowed roots.
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            path=path,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
