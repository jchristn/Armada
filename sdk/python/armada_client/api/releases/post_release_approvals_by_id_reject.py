from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_answer_request import ReleaseAnswerRequest
from ...models.release_approval import ReleaseApproval
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ReleaseAnswerRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/release-approvals/{id}/reject".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseApproval:
    if response.status_code == 200:
        response_200 = ReleaseApproval.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ReleaseAnswerRequest | Unset = UNSET,
) -> ReleaseApproval:
    """Reject a release

     Says no in the person's own session. The release of a rejected version ends and nothing was
    published; a rejected withdrawal changes nothing.

    Args:
        id (str): Release approval ID (rap_ prefix)
        body (ReleaseAnswerRequest | Unset):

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
    body: ReleaseAnswerRequest | Unset = UNSET,
) -> ReleaseApproval:
    """Reject a release

     Says no in the person's own session. The release of a rejected version ends and nothing was
    published; a rejected withdrawal changes nothing.

    Args:
        id (str): Release approval ID (rap_ prefix)
        body (ReleaseAnswerRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
