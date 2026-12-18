from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.git_hub_objective_import_request import GitHubObjectiveImportRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.objective import Objective
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: GitHubObjectiveImportRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objectives/import/github",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Objective:
    if response.status_code == 200:
        response_200 = Objective.from_dict(response.json())

        return response_200

    if response.status_code == 201:
        response_201 = Objective.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: GitHubObjectiveImportRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Objective:
    """Import an objective from GitHub

     Imports or refreshes an objective from a GitHub issue or pull request using the vessel repository
    URL and resolved GitHub token.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (GitHubObjectiveImportRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: GitHubObjectiveImportRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Objective:
    """Import an objective from GitHub

     Imports or refreshes an objective from a GitHub issue or pull request using the vessel repository
    URL and resolved GitHub token.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (GitHubObjectiveImportRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
