from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.company_reorganization_plan import CompanyReorganizationPlan


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/organization/company-structure",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> CompanyReorganizationPlan:
    if response.status_code == 200:
        response_200 = CompanyReorganizationPlan.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> CompanyReorganizationPlan:
    """Preview the company structure

     Says what reorganizing the built-in employees into the company structure (a CEO, VP Engineering with
    an Engineering Manager, VP Product) would change: each rename, new manager or employee, and move,
    and the Needs You item that asked about it (ProposalId, ProposalStatus; Declined when a person
    denied it). No steps (InPlace) means the tenant has it already. Writes nothing. See
    docs/ORGANIZATIONS.md.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> CompanyReorganizationPlan:
    """Preview the company structure

     Says what reorganizing the built-in employees into the company structure (a CEO, VP Engineering with
    an Engineering Manager, VP Product) would change: each rename, new manager or employee, and move,
    and the Needs You item that asked about it (ProposalId, ProposalStatus; Declined when a person
    denied it). No steps (InPlace) means the tenant has it already. Writes nothing. See
    docs/ORGANIZATIONS.md.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
