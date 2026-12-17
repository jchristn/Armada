from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_fleet_action import EnumerationResultOfFleetAction
from ...models.fleet_action_enumerate_request import FleetActionEnumerateRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: FleetActionEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-actions/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfFleetAction:
    if response.status_code == 200:
        response_200 = EnumerationResultOfFleetAction.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FleetActionEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfFleetAction:
    """Enumerate fleet actions

     Paged fleet action definitions in the caller's tenant, newest first. Built-in actions are seeded on
    first use. Set includeInactive to include soft-deleted built-ins.

    Args:
        body (FleetActionEnumerateRequest | Unset):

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
    body: FleetActionEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfFleetAction:
    """Enumerate fleet actions

     Paged fleet action definitions in the caller's tenant, newest first. Built-in actions are seeded on
    first use. Set includeInactive to include soft-deleted built-ins.

    Args:
        body (FleetActionEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
