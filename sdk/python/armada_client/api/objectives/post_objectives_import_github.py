from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.git_hub_objective_import_request import GitHubObjectiveImportRequest
from ...models.objective import Objective


def _get_kwargs(
    *,
    body: GitHubObjectiveImportRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objectives/import/github",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Objective:
    if response.status_code == 200:
        response_200 = Objective.from_dict(response.json())

        return response_200

    if response.status_code == 201:
        response_201 = Objective.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: GitHubObjectiveImportRequest,
) -> Objective:
    """Import an objective from GitHub

     Imports or refreshes an objective from a GitHub issue or pull request using the vessel repository
    URL and resolved GitHub token.

    Args:
        body (GitHubObjectiveImportRequest):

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
    body: GitHubObjectiveImportRequest,
) -> Objective:
    """Import an objective from GitHub

     Imports or refreshes an objective from a GitHub issue or pull request using the vessel repository
    URL and resolved GitHub token.

    Args:
        body (GitHubObjectiveImportRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
