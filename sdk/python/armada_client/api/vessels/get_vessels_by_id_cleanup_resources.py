from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_vessel_cleanup_resource import EnumerationResultOfVesselCleanupResource
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["status"] = status

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/cleanup/resources".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfVesselCleanupResource:
    if response.status_code == 200:
        response_200 = EnumerationResultOfVesselCleanupResource.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfVesselCleanupResource:
    """List vessel cleanup resources

     One page of the vessel's cleanup inventory: docks (oldest first), then each repository's orphaned
    worktrees and Armada-managed local branches, each classified Safe, InUse, or Unknown with a reason,
    owning mission/voyage/dock, and a measured size when available. The inventory is read from git and
    the file system on the owning host and classified as a whole on every request; the page is cut from
    it and TotalRecords is exact. Querystring: maxResults (1 to 1000, default 10), skip,
    continuationToken, status (Safe, InUse, or Unknown). Nothing is deleted.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Disposition filter: Safe, InUse, or Unknown

    """

    return client.call(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
) -> EnumerationResultOfVesselCleanupResource:
    """List vessel cleanup resources

     One page of the vessel's cleanup inventory: docks (oldest first), then each repository's orphaned
    worktrees and Armada-managed local branches, each classified Safe, InUse, or Unknown with a reason,
    owning mission/voyage/dock, and a measured size when available. The inventory is read from git and
    the file system on the owning host and classified as a whole on every request; the page is cut from
    it and TotalRecords is exact. Querystring: maxResults (1 to 1000, default 10), skip,
    continuationToken, status (Safe, InUse, or Unknown). Nothing is deleted.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Disposition filter: Safe, InUse, or Unknown

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
        ),
        _parse_response,
    )
