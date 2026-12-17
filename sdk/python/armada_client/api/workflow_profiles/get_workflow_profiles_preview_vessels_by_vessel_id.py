from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workflow_profile_resolution_preview_result import WorkflowProfileResolutionPreviewResult
from ...types import UNSET, Unset


def _get_kwargs(
    vessel_id: str,
    *,
    workflow_profile_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["workflowProfileId"] = workflow_profile_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/workflow-profiles/preview/vessels/{vessel_id}".format(
            vessel_id=quote(str(vessel_id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkflowProfileResolutionPreviewResult:
    if response.status_code == 200:
        response_200 = WorkflowProfileResolutionPreviewResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    vessel_id: str,
    *,
    client: ArmadaClient,
    workflow_profile_id: str | Unset = UNSET,
) -> WorkflowProfileResolutionPreviewResult:
    """Preview resolved workflow commands for a vessel

     Resolves the active workflow profile for a vessel and returns the fully resolved command set,
    available check types, and resolution mode.

    Args:
        vessel_id (str): Vessel ID
        workflow_profile_id (str | Unset): Optional explicit workflow-profile override

    """

    return client.call(
        _get_kwargs(
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
        ),
        _parse_response,
    )


async def asyncio(
    vessel_id: str,
    *,
    client: ArmadaClient,
    workflow_profile_id: str | Unset = UNSET,
) -> WorkflowProfileResolutionPreviewResult:
    """Preview resolved workflow commands for a vessel

     Resolves the active workflow profile for a vessel and returns the fully resolved command set,
    available check types, and resolution mode.

    Args:
        vessel_id (str): Vessel ID
        workflow_profile_id (str | Unset): Optional explicit workflow-profile override

    """

    return await client.call_async(
        _get_kwargs(
            vessel_id=vessel_id,
            workflow_profile_id=workflow_profile_id,
        ),
        _parse_response,
    )
