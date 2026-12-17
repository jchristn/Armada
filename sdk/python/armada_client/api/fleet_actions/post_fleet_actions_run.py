from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action_run_request import FleetActionRunRequest
from ...models.fleet_action_run_start_result import FleetActionRunStartResult


def _get_kwargs(
    *,
    body: FleetActionRunRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-actions/run",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FleetActionRunStartResult:
    if response.status_code == 202:
        response_202 = FleetActionRunStartResult.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FleetActionRunRequest,
) -> FleetActionRunStartResult:
    """Start an ad hoc fleet action run

     Starts a run from an inline definition (no saved action). Returns 202 with the run id; poll the run
    endpoints for progress.

    Args:
        body (FleetActionRunRequest):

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
    body: FleetActionRunRequest,
) -> FleetActionRunStartResult:
    """Start an ad hoc fleet action run

     Starts a run from an inline definition (no saved action). Returns 202 with the run id; poll the run
    endpoints for progress.

    Args:
        body (FleetActionRunRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
