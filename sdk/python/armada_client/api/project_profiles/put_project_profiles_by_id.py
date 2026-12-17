from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.project_profile import ProjectProfile
from ...models.project_profile_input import ProjectProfileInput


def _get_kwargs(
    id: str,
    *,
    body: ProjectProfileInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/project-profiles/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ProjectProfile:
    if response.status_code == 200:
        response_200 = ProjectProfile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ProjectProfileInput,
) -> ProjectProfile:
    """Update a project profile

     Updates an existing project profile.

    Args:
        id (str): Project profile ID (ppf_ prefix)
        body (ProjectProfileInput):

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
    body: ProjectProfileInput,
) -> ProjectProfile:
    """Update a project profile

     Updates an existing project profile.

    Args:
        id (str): Project profile ID (ppf_ prefix)
        body (ProjectProfileInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
