from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_git_hub_pull_request_check import EnumerationResultOfGitHubPullRequestCheck
from ...models.post_missions_by_id_github_pull_request_checks_enumerate_order import (
    PostMissionsByIdGithubPullRequestChecksEnumerateOrder,
)
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostMissionsByIdGithubPullRequestChecksEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/{id}/github/pull-request/checks/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostMissionsByIdGithubPullRequestChecksEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfGitHubPullRequestCheck:
    """Enumerate the checks of a mission's GitHub pull request

     One page of the provider checks on the head commit of the mission pull request, paged by GitHub with
    an exact TotalRecords. Page size 1 to 100 (GitHub's largest page; a larger value is normalized to
    100), default 10. Order CreatedAscending is GitHub's order (oldest first); CreatedDescending (the
    default) is newest first.

    Args:
        id (str): Mission ID (msn_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostMissionsByIdGithubPullRequestChecksEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    order: PostMissionsByIdGithubPullRequestChecksEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfGitHubPullRequestCheck:
    """Enumerate the checks of a mission's GitHub pull request

     One page of the provider checks on the head commit of the mission pull request, paged by GitHub with
    an exact TotalRecords. Page size 1 to 100 (GitHub's largest page; a larger value is normalized to
    100), default 10. Order CreatedAscending is GitHub's order (oldest first); CreatedDescending (the
    default) is newest first.

    Args:
        id (str): Mission ID (msn_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        order (PostMissionsByIdGithubPullRequestChecksEnumerateOrder | Unset): CreatedDescending
            (default) or CreatedAscending
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            order=order,
        ),
        _parse_response,
    )
