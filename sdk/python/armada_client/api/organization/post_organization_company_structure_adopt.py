from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.company_reorganization_plan import CompanyReorganizationPlan
from ...models.company_reorganization_request import CompanyReorganizationRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: CompanyReorganizationRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/organization/company-structure/adopt",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CompanyReorganizationPlan:
    if response.status_code == 200:
        response_200 = CompanyReorganizationPlan.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CompanyReorganizationRequest | Unset = UNSET,
) -> CompanyReorganizationPlan:
    """Reorganize into the company structure

     Moves the built-in employees into the company structure in place: they keep their ids, prompts,
    captain priorities, ladders, limits and history and take their new names (one a person renamed keeps
    its name), the managers are added, and everyone moves under its manager. Old names keep finding the
    employees. A tenant administrator who is a signed-in person (PersonOnly); a freeze on the tenant or
    the server refuses it with 409, and an employee under its own freeze keeps its name and place.
    DryRun says what would change. An open Needs You item about it is closed.

    Args:
        body (CompanyReorganizationRequest | Unset):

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
    body: CompanyReorganizationRequest | Unset = UNSET,
) -> CompanyReorganizationPlan:
    """Reorganize into the company structure

     Moves the built-in employees into the company structure in place: they keep their ids, prompts,
    captain priorities, ladders, limits and history and take their new names (one a person renamed keeps
    its name), the managers are added, and everyone moves under its manager. Old names keep finding the
    employees. A tenant administrator who is a signed-in person (PersonOnly); a freeze on the tenant or
    the server refuses it with 409, and an employee under its own freeze keeps its name and place.
    DryRun says what would change. An open Needs You item about it is closed.

    Args:
        body (CompanyReorganizationRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
