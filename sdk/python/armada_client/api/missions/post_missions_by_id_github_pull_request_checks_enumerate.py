from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_git_hub_pull_request_check import EnumerationResultOfGitHubPullRequestCheck
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/{id}/github/pull-request/checks/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfGitHubPullRequestCheck:
    if response.status_code == 200:
        response_200 = EnumerationResultOfGitHubPullRequestCheck.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfGitHubPullRequestCheck:
    """Enumerate the checks of a mission's GitHub pull request

     One page of the provider checks on the head commit of the mission pull request, paged by GitHub with
    an exact TotalRecords. Page size 1 to 100 (GitHub's largest page; a larger value is normalized to
    100), default 10. Order CreatedAscending is GitHub's order (oldest first); CreatedDescending (the
    default) is newest first.

    Args:
        id (str): Mission ID (msn_ prefix)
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
) -> EnumerationResultOfGitHubPullRequestCheck:
    """Enumerate the checks of a mission's GitHub pull request

     One page of the provider checks on the head commit of the mission pull request, paged by GitHub with
    an exact TotalRecords. Page size 1 to 100 (GitHub's largest page; a larger value is normalized to
    100), default 10. Order CreatedAscending is GitHub's order (oldest first); CreatedDescending (the
    default) is newest first.

    Args:
        id (str): Mission ID (msn_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
