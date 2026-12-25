from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.hire_request_answer import HireRequestAnswer
from ...models.hire_request_record import HireRequestRecord
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: HireRequestAnswer | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/hire-requests/{id}/approve".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> HireRequestRecord | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = HireRequestRecord.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: HireRequestAnswer | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> HireRequestRecord | IdempotentReplayNotice:
    """Approve a hire request

     Runs the hire as the approving person, who must be one of the request's approvers and may hire
    themselves. Hire, when sent, replaces the hire that was asked for (approve with edits).
    ArgumentsBasis, when sent, is the request's ArgumentsBasis as it was read: when the request asks for
    another hire by now, the answer is 409 with the code ProposalChanged and nothing is stored or run.
    Returns the request (Executed or Failed).

    Args:
        id (str): Hire request ID, a proposal ID (aap_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HireRequestAnswer | Unset):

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
    body: HireRequestAnswer | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> HireRequestRecord | IdempotentReplayNotice:
    """Approve a hire request

     Runs the hire as the approving person, who must be one of the request's approvers and may hire
    themselves. Hire, when sent, replaces the hire that was asked for (approve with edits).
    ArgumentsBasis, when sent, is the request's ArgumentsBasis as it was read: when the request asks for
    another hire by now, the answer is 409 with the code ProposalChanged and nothing is stored or run.
    Returns the request (Executed or Failed).

    Args:
        id (str): Hire request ID, a proposal ID (aap_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HireRequestAnswer | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
