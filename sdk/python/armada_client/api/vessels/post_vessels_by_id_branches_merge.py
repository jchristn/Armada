from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.branch_merge_request import BranchMergeRequest
from ...models.branch_merge_response import BranchMergeResponse


def _get_kwargs(
    id: str,
    *,
    body: BranchMergeRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/branches/merge".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BranchMergeResponse:
    if response.status_code == 200:
        response_200 = BranchMergeResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: BranchMergeRequest,
) -> BranchMergeResponse:
    """Merge a vessel branch into another

     Merges the source branch into the target branch, optionally pushing the target.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (BranchMergeRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: BranchMergeRequest,
) -> BranchMergeResponse:
    """Merge a vessel branch into another

     Merges the source branch into the target branch, optionally pushing the target.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (BranchMergeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
