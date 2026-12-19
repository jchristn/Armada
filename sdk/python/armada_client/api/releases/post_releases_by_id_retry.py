from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_resume_request import ReleaseResumeRequest
from ...models.release_run import ReleaseRun
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ReleaseResumeRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/{id}/retry".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseRun:
    if response.status_code == 200:
        response_200 = ReleaseRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ReleaseResumeRequest | Unset = UNSET,
) -> ReleaseRun:
    """Retry a release

     Goes on with a release that stopped, from the stage where it stopped; after a failed Verify it
    builds again. In Publish the registries are asked first and only what they do not hold is pushed.
    Accept says that a person looked and that the release may go on although a registry holds other
    content under a tag that can move, reports no digest, or the install check failed.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseResumeRequest | Unset):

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
    body: ReleaseResumeRequest | Unset = UNSET,
) -> ReleaseRun:
    """Retry a release

     Goes on with a release that stopped, from the stage where it stopped; after a failed Verify it
    builds again. In Publish the registries are asked first and only what they do not hold is pushed.
    Accept says that a person looked and that the release may go on although a registry holds other
    content under a tag that can move, reports no digest, or the install check failed.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseResumeRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
