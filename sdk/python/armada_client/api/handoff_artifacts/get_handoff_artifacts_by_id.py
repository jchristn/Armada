from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.handoff_artifact import HandoffArtifact


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/handoff-artifacts/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> HandoffArtifact:
    if response.status_code == 200:
        response_200 = HandoffArtifact.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> HandoffArtifact:
    """Get a handoff artifact

     The complete artifact: numbered findings, acceptance criteria, required actions, check results,
    commit references, protocol lines, the full stage output and the full diff (or a pointer to
    regenerate it). 404 when it does not exist or is out of scope.

    Args:
        id (str): Artifact ID (hoa_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> HandoffArtifact:
    """Get a handoff artifact

     The complete artifact: numbered findings, acceptance criteria, required actions, check results,
    commit references, protocol lines, the full stage output and the full diff (or a pointer to
    regenerate it). 404 when it does not exist or is out of scope.

    Args:
        id (str): Artifact ID (hoa_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
