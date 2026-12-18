from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.artifact import Artifact
from ...models.artifact_attach_request import ArtifactAttachRequest


def _get_kwargs(
    id: str,
    *,
    body: ArtifactAttachRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/artifacts/{id}/attachments".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Artifact:
    if response.status_code == 200:
        response_200 = Artifact.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ArtifactAttachRequest,
) -> Artifact:
    """Attach an artifact

     Attaches the artifact to a Mission, Turn, Report, Finding or A2AFilePart. Attaching it again changes
    nothing. A mission receives its artifacts by reference in its instructions.

    Args:
        id (str): Artifact ID (atf_ prefix)
        body (ArtifactAttachRequest):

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
    body: ArtifactAttachRequest,
) -> Artifact:
    """Attach an artifact

     Attaches the artifact to a Mission, Turn, Report, Finding or A2AFilePart. Attaching it again changes
    nothing. A mission receives its artifacts by reference in its instructions.

    Args:
        id (str): Artifact ID (atf_ prefix)
        body (ArtifactAttachRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
