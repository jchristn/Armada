from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_project_profile import EnumerationResultOfProjectProfile
from ...models.project_profile_query import ProjectProfileQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ProjectProfileQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/project-profiles/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfProjectProfile:
    if response.status_code == 200:
        response_200 = EnumerationResultOfProjectProfile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ProjectProfileQuery | Unset = UNSET,
) -> EnumerationResultOfProjectProfile:
    """Enumerate project profiles

     Paginated project-profile enumeration with body or query filters.

    Args:
        body (ProjectProfileQuery | Unset):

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
    body: ProjectProfileQuery | Unset = UNSET,
) -> EnumerationResultOfProjectProfile:
    """Enumerate project profiles

     Paginated project-profile enumeration with body or query filters.

    Args:
        body (ProjectProfileQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
