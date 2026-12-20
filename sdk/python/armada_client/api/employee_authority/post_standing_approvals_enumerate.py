from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_standing_approval import EnumerationResultOfStandingApproval
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/standing-approvals/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfStandingApproval:
    if response.status_code == 200:
        response_200 = EnumerationResultOfStandingApproval.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfStandingApproval:
    """Enumerate the standing approvals

     One page of the tenant's standing approvals of commands on hosts, newest first, revoked ones
    included, with who turned each on, when it was last used and how often. A standing approval that is
    on approves at once, in the name of the person who turned it on, an employee's proposal to store a
    command (StoreCommand), to run a check with a command of its own (CheckCommand) or to run a fleet
    action that runs a command (FleetActionCommand). The proposals it approved name it in
    StandingApprovalId.

    Args:
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfStandingApproval:
    """Enumerate the standing approvals

     One page of the tenant's standing approvals of commands on hosts, newest first, revoked ones
    included, with who turned each on, when it was last used and how often. A standing approval that is
    on approves at once, in the name of the person who turned it on, an employee's proposal to store a
    command (StoreCommand), to run a check with a command of its own (CheckCommand) or to run a fleet
    action that runs a command (FleetActionCommand). The proposals it approved name it in
    StandingApprovalId.

    Args:
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
