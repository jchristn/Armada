from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.standing_approval import StandingApproval
from ...models.standing_approval_request import StandingApprovalRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: StandingApprovalRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/standing-approvals",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | StandingApproval:
    if response.status_code == 201:
        response_201 = StandingApproval.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: StandingApprovalRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | StandingApproval:
    """Turn on a standing approval

     From now on, approves at once the proposals of employees in the scope (Tenant, Team with EmployeeId,
    or Employee with EmployeeId) for the kinds of act in Acts, in the caller's name. Off by default. The
    act of a tenant admin signed in with a fresh elevation, at the Admiral and not through the remote-
    access Proxy, whose account nobody outside the tenant just changed: a token is refused (403
    PersonOnly, ElevationRequired or AccountHeld). It answers nothing while a freeze holds the employee,
    its team, its lineage, the tenant or the server, while the person's account is held, for a proposal
    raised through the Proxy, or once the person is no longer an admin of the tenant; and on the
    Admiral's own host of more than one tenant only if the person is a server admin. Every proposal it
    approves names it and the person, with an approval.standing.used event.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (StandingApprovalRequest):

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
    body: StandingApprovalRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | StandingApproval:
    """Turn on a standing approval

     From now on, approves at once the proposals of employees in the scope (Tenant, Team with EmployeeId,
    or Employee with EmployeeId) for the kinds of act in Acts, in the caller's name. Off by default. The
    act of a tenant admin signed in with a fresh elevation, at the Admiral and not through the remote-
    access Proxy, whose account nobody outside the tenant just changed: a token is refused (403
    PersonOnly, ElevationRequired or AccountHeld). It answers nothing while a freeze holds the employee,
    its team, its lineage, the tenant or the server, while the person's account is held, for a proposal
    raised through the Proxy, or once the person is no longer an admin of the tenant; and on the
    Admiral's own host of more than one tenant only if the person is a server admin. Every proposal it
    approves names it and the person, with an approval.standing.used event.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (StandingApprovalRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
