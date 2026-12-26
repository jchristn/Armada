from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.inbox_dismiss_request import InboxDismissRequest
from ...models.inbox_dismiss_result import InboxDismissResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: InboxDismissRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/inbox/dismiss",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | InboxDismissResult:
    if response.status_code == 200:
        response_200 = InboxDismissResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: InboxDismissRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | InboxDismissResult:
    """Dismiss notices and named failures

     Dismisses the items named in Ids, or every notice the caller has (Tier Notice) when Ids is empty. A
    model alert is ignored as its own answer does; any other notice is hidden from the caller for 30
    days. A failure (background_job_failed, merge_failed, landing_failed, failed or deployment_failed)
    goes only when it is named, and is hidden from the caller only: the task, merge entry, mission or
    deployment and what others see do not change, and when the same item fails again it comes back. A
    merge that waits for an unreachable remote and a held release tag are live conditions and stay.
    Every other item is never dismissed and comes back in Kept, as does an ID the caller may not see.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (InboxDismissRequest | Unset):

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
    body: InboxDismissRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | InboxDismissResult:
    """Dismiss notices and named failures

     Dismisses the items named in Ids, or every notice the caller has (Tier Notice) when Ids is empty. A
    model alert is ignored as its own answer does; any other notice is hidden from the caller for 30
    days. A failure (background_job_failed, merge_failed, landing_failed, failed or deployment_failed)
    goes only when it is named, and is hidden from the caller only: the task, merge entry, mission or
    deployment and what others see do not change, and when the same item fails again it comes back. A
    merge that waits for an unreachable remote and a held release tag are live conditions and stay.
    Every other item is never dismissed and comes back in Kept, as does an ID the caller may not see.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (InboxDismissRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
