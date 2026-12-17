from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_fleet_action_run_target_summary import (
    EnumerationResultOfFleetActionRunTargetSummary,
)
from ...models.fleet_action_target_enumerate_request import FleetActionTargetEnumerateRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: FleetActionTargetEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-action-runs/{id}/targets/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfFleetActionRunTargetSummary:
    if response.status_code == 200:
        response_200 = EnumerationResultOfFleetActionRunTargetSummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FleetActionTargetEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfFleetActionRunTargetSummary:
    """Enumerate fleet action run targets

     Paged target summaries for a run, optionally filtered by status. Output text is not included.

    Args:
        id (str): Run ID (far_ prefix)
        body (FleetActionTargetEnumerateRequest | Unset):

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
    body: FleetActionTargetEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfFleetActionRunTargetSummary:
    """Enumerate fleet action run targets

     Paged target summaries for a run, optionally filtered by status. Output text is not included.

    Args:
        id (str): Run ID (far_ prefix)
        body (FleetActionTargetEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
