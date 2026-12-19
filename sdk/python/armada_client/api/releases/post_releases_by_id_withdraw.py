from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_approval import ReleaseApproval
from ...models.release_withdraw_request import ReleaseWithdrawRequest


def _get_kwargs(
    id: str,
    *,
    body: ReleaseWithdrawRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/{id}/withdraw".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseApproval:
    if response.status_code == 201:
        response_201 = ReleaseApproval.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ReleaseWithdrawRequest,
) -> ReleaseApproval:
    """Propose to withdraw a release

     Opens a release approval with the reason. Only after a person approves it does Armada withdraw the
    version the way each registry does: unlist, deprecate, yank, or delete the tag. Copies that were
    installed stay. The number is never used again.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseWithdrawRequest):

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
    body: ReleaseWithdrawRequest,
) -> ReleaseApproval:
    """Propose to withdraw a release

     Opens a release approval with the reason. Only after a person approves it does Armada withdraw the
    version the way each registry does: unlist, deprecate, yank, or delete the tag. Copies that were
    installed stay. The number is never used again.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseWithdrawRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
