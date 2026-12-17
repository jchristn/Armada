from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.project_profile_input import ProjectProfileInput
from ...models.project_profile_validation_result import ProjectProfileValidationResult


def _get_kwargs(
    *,
    body: ProjectProfileInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/project-profiles/validate",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ProjectProfileValidationResult:
    if response.status_code == 200:
        response_200 = ProjectProfileValidationResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ProjectProfileInput,
) -> ProjectProfileValidationResult:
    """Validate a project profile

     Validates a project-profile definition (scope consistency, referenced entities, employee overrides).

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
) -> ProjectProfileValidationResult:
    """Validate a project profile

     Validates a project-profile definition (scope consistency, referenced entities, employee overrides).

    Args:
        body (ProjectProfileInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
