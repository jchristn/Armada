from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.lent_approvals import LentApprovals
from ...models.lent_approvals_input import LentApprovalsInput


def _get_kwargs(
    id: str,
    *,
    body: LentApprovalsInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/credentials/{id}/approvals".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> LentApprovals:
    if response.status_code == 200:
        response_200 = LentApprovals.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: LentApprovalsInput,
) -> LentApprovals:
    """Lend approvals to a token

     Replaces the kinds of approval the token may give for its owner: Proposal, Deployment, MissionReview
    and CommandRequest, each for any vessel or for the one it names, until its expiry. Only the owner of
    the token may, in a signed-in session, and not while the account waits because somebody outside its
    tenant changed it (AccountHeld). An empty list takes every kind back. A lent approval never covers a
    version, a standing rule, a whole conversation or a new authority.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (LentApprovalsInput):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: LentApprovalsInput,
) -> LentApprovals:
    """Lend approvals to a token

     Replaces the kinds of approval the token may give for its owner: Proposal, Deployment, MissionReview
    and CommandRequest, each for any vessel or for the one it names, until its expiry. Only the owner of
    the token may, in a signed-in session, and not while the account waits because somebody outside its
    tenant changed it (AccountHeld). An empty list takes every kind back. A lent approval never covers a
    version, a standing rule, a whole conversation or a new authority.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (LentApprovalsInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
