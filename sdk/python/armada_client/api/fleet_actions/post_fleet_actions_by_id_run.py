from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.fleet_action_run_request import FleetActionRunRequest
from ...models.fleet_action_run_start_result import FleetActionRunStartResult


def _get_kwargs(
    id: str,
    *,
    body: FleetActionRunRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/fleet-actions/{id}/run".format(
            id=quote(str(id), safe=""),
        ),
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
    id: str,
    *,
    client: ArmadaClient,
    body: FleetActionRunRequest,
) -> FleetActionRunStartResult:
    """Run a fleet action

     Starts a run of a saved action over the given vessels. Every vessel must belong to the caller's
    tenant or the whole request is rejected with 404. Returns 202 with the run id.

    Args:
        id (str): Fleet action ID (fac_ prefix)
        body (FleetActionRunRequest):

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
    body: FleetActionRunRequest,
) -> FleetActionRunStartResult:
    """Run a fleet action

     Starts a run of a saved action over the given vessels. Every vessel must belong to the caller's
    tenant or the whole request is rejected with 404. Returns 202 with the run id.

    Args:
        id (str): Fleet action ID (fac_ prefix)
        body (FleetActionRunRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
