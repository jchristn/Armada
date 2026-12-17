from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.branch_action_request import BranchActionRequest
from ...models.branch_push_response import BranchPushResponse


def _get_kwargs(
    id: str,
    *,
    body: BranchActionRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/branches/push".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BranchPushResponse:
    if response.status_code == 200:
        response_200 = BranchPushResponse.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: BranchActionRequest,
) -> BranchPushResponse:
    """Push a vessel branch

     Pushes the named local branch to the vessel's remote.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (BranchActionRequest):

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
    body: BranchActionRequest,
) -> BranchPushResponse:
    """Push a vessel branch

     Pushes the named local branch to the vessel's remote.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (BranchActionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
