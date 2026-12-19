from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.outward_post import OutwardPost
from ...models.outward_post_request import OutwardPostRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: OutwardPostRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/outward-posts",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | OutwardPost:
    if response.status_code == 201:
        response_201 = OutwardPost.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: OutwardPostRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | OutwardPost:
    """Post where outsiders read

     Tenant admins. Comments on an issue or pull request, writes the notes of a release whose tag exists,
    or replies in a discussion, on the vessel's GitHub repository. The text passes the redactor first,
    and the post counts against the rate of its channel. The answer is the record: State says Posted,
    Failed, or Unconfirmed when GitHub gave no clear answer, and such a post is never sent again by
    itself.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (OutwardPostRequest):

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
    body: OutwardPostRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | OutwardPost:
    """Post where outsiders read

     Tenant admins. Comments on an issue or pull request, writes the notes of a release whose tag exists,
    or replies in a discussion, on the vessel's GitHub repository. The text passes the redactor first,
    and the post counts against the rate of its channel. The answer is the record: State says Posted,
    Failed, or Unconfirmed when GitHub gave no clear answer, and such a post is never sent again by
    itself.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (OutwardPostRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
