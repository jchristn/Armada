from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.proposal import Proposal
from ...models.proposal_answer_request import ProposalAnswerRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    pid: str,
    *,
    body: ProposalAnswerRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/conversations/{id}/proposals/{pid}/reject".format(
            id=quote(str(id), safe=""),
            pid=quote(str(pid), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Proposal:
    if response.status_code == 200:
        response_200 = Proposal.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    pid: str,
    *,
    client: ArmadaClient,
    body: ProposalAnswerRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Proposal:
    """Reject a proposal

     Denies the proposal; it never runs. Reason goes back to the executive. 409 when it is no longer
    pending.

    Args:
        id (str): Conversation ID (ath_ prefix)
        pid (str): Proposal ID (aap_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ProposalAnswerRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            pid=pid,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    pid: str,
    *,
    client: ArmadaClient,
    body: ProposalAnswerRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Proposal:
    """Reject a proposal

     Denies the proposal; it never runs. Reason goes back to the executive. 409 when it is no longer
    pending.

    Args:
        id (str): Conversation ID (ath_ prefix)
        pid (str): Proposal ID (aap_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ProposalAnswerRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            pid=pid,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
