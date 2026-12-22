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
        "url": "/api/v1/conversations/{id}/proposals/{pid}/approve".format(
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
    """Approve a proposal

     Approves this one act and runs it as the caller, through the same check as a direct call, then
    returns the proposal (Executed or Failed). The caller must be one of its approvers: the executive's
    owner, an approver of its office, a tenant admin, or the person whose request raised it, and must
    hold the role the act needs. 404 for anybody else. 409 when it was answered, has lapsed, or is stale
    (code Stale) because the branch, run or employee it was based on has changed. ArgumentsBasis, when
    sent, is the proposal's ArgumentsBasis as the client showed it: when the proposal asks for something
    else by now, the answer is 409 with the code ProposalChanged, nothing runs, and the proposal still
    waits. 403 with a code when the act takes more than the caller's session holds: an act that runs or
    stores a command on a host, or chooses where a secret goes, answers ElevationRequired without a
    fresh elevation and stays pending, so the client asks for the password and approves again.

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
    """Approve a proposal

     Approves this one act and runs it as the caller, through the same check as a direct call, then
    returns the proposal (Executed or Failed). The caller must be one of its approvers: the executive's
    owner, an approver of its office, a tenant admin, or the person whose request raised it, and must
    hold the role the act needs. 404 for anybody else. 409 when it was answered, has lapsed, or is stale
    (code Stale) because the branch, run or employee it was based on has changed. ArgumentsBasis, when
    sent, is the proposal's ArgumentsBasis as the client showed it: when the proposal asks for something
    else by now, the answer is 409 with the code ProposalChanged, nothing runs, and the proposal still
    waits. 403 with a code when the act takes more than the caller's session holds: an act that runs or
    stores a command on a host, or chooses where a secret goes, answers ElevationRequired without a
    fresh elevation and stays pending, so the client asks for the password and approves again.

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
