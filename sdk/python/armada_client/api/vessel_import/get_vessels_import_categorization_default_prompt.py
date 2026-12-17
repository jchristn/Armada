from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_categorization_default_prompt import FleetCategorizationDefaultPrompt


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/import/categorization/default-prompt",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetCategorizationDefaultPrompt:
    if response.status_code == 200:
        response_200 = FleetCategorizationDefaultPrompt.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> FleetCategorizationDefaultPrompt:
    """Get the default fleet categorization prompt

     Returns the import.fleet_categorization prompt template text (editable under Configuration >
    Prompts) that pre-fills the categorization instructions, plus the run time limit. Requires
    TenantAdmin.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> FleetCategorizationDefaultPrompt:
    """Get the default fleet categorization prompt

     Returns the import.fleet_categorization prompt template text (editable under Configuration >
    Prompts) that pre-fills the categorization instructions, plus the run time limit. Requires
    TenantAdmin.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
