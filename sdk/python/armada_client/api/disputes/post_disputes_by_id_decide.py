from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.dispute import Dispute
from ...models.dispute_decision_request import DisputeDecisionRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: DisputeDecisionRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/disputes/{id}/decide".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Dispute | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = Dispute.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: DisputeDecisionRequest,
    idempotency_key: str | Unset = UNSET,
) -> Dispute | IdempotentReplayNotice:
    """Decide a dispute

     Decides a dispute once, with a Reason: Uphold (the finding stands), Overrule (it does not),
    AmendPlan or AmendSpecification. The decision binds both employees, and the same finding raised
    again is refused with DisputeDecided. Escalate passes it up from a manager; a person cannot.

    Args:
        id (str): ID of the disputed finding (fnd_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (DisputeDecisionRequest):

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
    body: DisputeDecisionRequest,
    idempotency_key: str | Unset = UNSET,
) -> Dispute | IdempotentReplayNotice:
    """Decide a dispute

     Decides a dispute once, with a Reason: Uphold (the finding stands), Overrule (it does not),
    AmendPlan or AmendSpecification. The decision binds both employees, and the same finding raised
    again is refused with DisputeDecided. Escalate passes it up from a manager; a person cannot.

    Args:
        id (str): ID of the disputed finding (fnd_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (DisputeDecisionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
