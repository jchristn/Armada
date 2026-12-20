from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.inbox_answer import InboxAnswer
from ...models.inbox_answer_request import InboxAnswerRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: InboxAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/inbox/{id}/answer".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | InboxAnswer:
    if response.status_code == 200:
        response_200 = InboxAnswer.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: InboxAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | InboxAnswer:
    """Answer an inbox item

     Answers an item of any kind with one of its options, through the same service as the kind's own
    route. review and deployment_approval take approve and deny; proposal takes approve,
    approve_and_allow and deny; cli_permission takes allow_once, allow_for_conversation,
    allow_and_remember and deny; landing_failed takes retry_landing; failed takes restart;
    wake_attention takes resume and pause, which answer the standing order the wake holds; model_alert
    takes apply (with Choice, the suggested action) and ignore; escalation takes choose (with Choice,
    the number of one of its options) and answer (with Reason, the answer); dispute takes uphold,
    overrule, amend_plan and amend_specification with a Reason; guard_freeze and lineage_renewal take
    release. approve_and_allow also gives the employee the authority StandingAllow states: it needs an
    elevated session and Confirm true, and takes ExpiresUtc. 400 for an option the kind does not
    declare, 409 when the item no longer waits. 403 with a code when the act takes more than the session
    holds: approving a proposal that runs or stores a command on a host answers ElevationRequired
    without a fresh elevation, and the item keeps waiting until it is answered again with one.

    Args:
        id (str): Item ID: the ID of the thing behind it
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (InboxAnswerRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: InboxAnswerRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | InboxAnswer:
    """Answer an inbox item

     Answers an item of any kind with one of its options, through the same service as the kind's own
    route. review and deployment_approval take approve and deny; proposal takes approve,
    approve_and_allow and deny; cli_permission takes allow_once, allow_for_conversation,
    allow_and_remember and deny; landing_failed takes retry_landing; failed takes restart;
    wake_attention takes resume and pause, which answer the standing order the wake holds; model_alert
    takes apply (with Choice, the suggested action) and ignore; escalation takes choose (with Choice,
    the number of one of its options) and answer (with Reason, the answer); dispute takes uphold,
    overrule, amend_plan and amend_specification with a Reason; guard_freeze and lineage_renewal take
    release. approve_and_allow also gives the employee the authority StandingAllow states: it needs an
    elevated session and Confirm true, and takes ExpiresUtc. 400 for an option the kind does not
    declare, 409 when the item no longer waits. 403 with a code when the act takes more than the session
    holds: approving a proposal that runs or stores a command on a host answers ElevationRequired
    without a fresh elevation, and the item keeps waiting until it is answered again with one.

    Args:
        id (str): Item ID: the ID of the thing behind it
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (InboxAnswerRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
