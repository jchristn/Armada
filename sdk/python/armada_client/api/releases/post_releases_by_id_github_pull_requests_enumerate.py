from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_git_hub_pull_request_detail import EnumerationResultOfGitHubPullRequestDetail
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/{id}/github/pull-requests/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfGitHubPullRequestDetail:
    if response.status_code == 200:
        response_200 = EnumerationResultOfGitHubPullRequestDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfGitHubPullRequestDetail:
    """Enumerate a release's GitHub pull requests

     One page of the GitHub pull requests linked to a release's missions, ordered by pull request number
    (newest first) then repository. Only the requested page is read from GitHub; TotalRecords counts the
    distinct pull requests across the release's linked missions (at most 1000). Paging comes from the
    JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken).

    Args:
        id (str): Release ID (rel_ prefix)
        body (EnumerationQuery | Unset):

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
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfGitHubPullRequestDetail:
    """Enumerate a release's GitHub pull requests

     One page of the GitHub pull requests linked to a release's missions, ordered by pull request number
    (newest first) then repository. Only the requested page is read from GitHub; TotalRecords counts the
    distinct pull requests across the release's linked missions (at most 1000). Paging comes from the
    JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip,
    continuationToken).

    Args:
        id (str): Release ID (rel_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
