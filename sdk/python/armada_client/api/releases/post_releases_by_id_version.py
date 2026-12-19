from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_run import ReleaseRun
from ...models.release_version_proposal_request import ReleaseVersionProposalRequest


def _get_kwargs(
    id: str,
    *,
    body: ReleaseVersionProposalRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/{id}/version".format(
            id=quote(str(id), safe=""),
        ),
    }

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
    body: ReleaseVersionProposalRequest,
) -> ReleaseRun:
    """Propose the version of a release

     Proposes another number with a reason while the version waits for its approval. It approves nothing.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseVersionProposalRequest):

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
    body: ReleaseVersionProposalRequest,
) -> ReleaseRun:
    """Propose the version of a release

     Proposes another number with a reason while the version waits for its approval. It approves nothing.

    Args:
        id (str): Release ID (rel_ prefix)
        body (ReleaseVersionProposalRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
