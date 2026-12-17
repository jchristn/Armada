from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.project_profile import ProjectProfile
from ...models.project_profile_input import ProjectProfileInput


def _get_kwargs(
    *,
    body: ProjectProfileInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/project-profiles",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ProjectProfile:
    if response.status_code == 201:
        response_201 = ProjectProfile.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ProjectProfileInput,
) -> ProjectProfile:
    """Create a project profile

     Creates a tenant-scoped project profile bundling a project's pipeline, workflow profile, employee
    overrides, and skills.

    Args:
        body (ProjectProfileInput):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ProjectProfileInput,
) -> ProjectProfile:
    """Create a project profile

     Creates a tenant-scoped project profile bundling a project's pipeline, workflow profile, employee
    overrides, and skills.

    Args:
        body (ProjectProfileInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
