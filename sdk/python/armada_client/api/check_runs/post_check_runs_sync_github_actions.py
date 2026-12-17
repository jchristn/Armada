from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.git_hub_actions_sync_request import GitHubActionsSyncRequest
from ...models.git_hub_actions_sync_result import GitHubActionsSyncResult


def _get_kwargs(
    *,
    body: GitHubActionsSyncRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/check-runs/sync/github-actions",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> GitHubActionsSyncResult:
    if response.status_code == 200:
        response_200 = GitHubActionsSyncResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: GitHubActionsSyncRequest,
) -> GitHubActionsSyncResult:
    """Sync GitHub Actions runs

     Pulls one GitHub page of workflow runs (RunCount per page, 1..100; PageNumber selects the page,
    newest first) into Armada check history and optionally links them to a deployment. Returns counts,
    GitHub's total_count and page count, and the imported check-run ids; read the runs through the
    check-run enumeration.

    Args:
        body (GitHubActionsSyncRequest):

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
    body: GitHubActionsSyncRequest,
) -> GitHubActionsSyncResult:
    """Sync GitHub Actions runs

     Pulls one GitHub page of workflow runs (RunCount per page, 1..100; PageNumber selects the page,
    newest first) into Armada check history and optionally links them to a deployment. Returns counts,
    GitHub's total_count and page count, and the imported check-run ids; read the runs through the
    check-run enumeration.

    Args:
        body (GitHubActionsSyncRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
