from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.git_hub_pull_request_detail import GitHubPullRequestDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/github/pull-request".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> GitHubPullRequestDetail:
    if response.status_code == 200:
        response_200 = GitHubPullRequestDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> GitHubPullRequestDetail:
    """Get GitHub pull-request evidence for a mission

     Returns normalized GitHub pull-request evidence for the mission pull request: state, review status,
    the first 100 requested reviewers and labels with their full counts, and ReviewCount, CommentCount,
    and CheckCount. The reviews, comments, and checks themselves are read one page at a time from POST
    /api/v1/missions/{id}/github/pull-request/reviews/enumerate, .../comments/enumerate, and
    .../checks/enumerate.

    Args:
        id (str): Mission ID (msn_ prefix)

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
) -> GitHubPullRequestDetail:
    """Get GitHub pull-request evidence for a mission

     Returns normalized GitHub pull-request evidence for the mission pull request: state, review status,
    the first 100 requested reviewers and labels with their full counts, and ReviewCount, CommentCount,
    and CheckCount. The reviews, comments, and checks themselves are read one page at a time from POST
    /api/v1/missions/{id}/github/pull-request/reviews/enumerate, .../comments/enumerate, and
    .../checks/enumerate.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
