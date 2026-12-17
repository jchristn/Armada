from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_readiness_result import VesselReadinessResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    workflow_profile_id: str | Unset = UNSET,
    check_type: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    include_workflow_requirements: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["workflowProfileId"] = workflow_profile_id

    params["checkType"] = check_type

    params["environmentName"] = environment_name

    params["includeWorkflowRequirements"] = include_workflow_requirements

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/readiness".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselReadinessResult:
    if response.status_code == 200:
        response_200 = VesselReadinessResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    workflow_profile_id: str | Unset = UNSET,
    check_type: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    include_workflow_requirements: bool | Unset = UNSET,
) -> VesselReadinessResult:
    """Get vessel readiness

     Returns readiness warnings and blocking issues for a vessel, optionally scoped to a requested
    workflow check.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        workflow_profile_id (str | Unset): Optional explicit workflow-profile override
        check_type (str | Unset): Optional check type to evaluate as a preflight
        environment_name (str | Unset): Optional environment name for deploy, rollback, smoke-
            test, or health-check readiness
        include_workflow_requirements (bool | Unset): When false, only vessel and repository
            basics are evaluated

    """

    return client.call(
        _get_kwargs(
            id=id,
            workflow_profile_id=workflow_profile_id,
            check_type=check_type,
            environment_name=environment_name,
            include_workflow_requirements=include_workflow_requirements,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    workflow_profile_id: str | Unset = UNSET,
    check_type: str | Unset = UNSET,
    environment_name: str | Unset = UNSET,
    include_workflow_requirements: bool | Unset = UNSET,
) -> VesselReadinessResult:
    """Get vessel readiness

     Returns readiness warnings and blocking issues for a vessel, optionally scoped to a requested
    workflow check.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        workflow_profile_id (str | Unset): Optional explicit workflow-profile override
        check_type (str | Unset): Optional check type to evaluate as a preflight
        environment_name (str | Unset): Optional environment name for deploy, rollback, smoke-
            test, or health-check readiness
        include_workflow_requirements (bool | Unset): When false, only vessel and repository
            basics are evaluated

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            workflow_profile_id=workflow_profile_id,
            check_type=check_type,
            environment_name=environment_name,
            include_workflow_requirements=include_workflow_requirements,
        ),
        _parse_response,
    )
