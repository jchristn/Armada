from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.cli_permission_request_enumerate_request import CliPermissionRequestEnumerateRequest
from ...models.enumeration_result_of_cli_permission_request import EnumerationResultOfCliPermissionRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: CliPermissionRequestEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    conversation_id: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["status"] = status

    params["missionId"] = mission_id

    params["captainId"] = captain_id

    params["vesselId"] = vessel_id

    params["conversationId"] = conversation_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/cli-permissions/requests/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfCliPermissionRequest:
    if response.status_code == 200:
        response_200 = EnumerationResultOfCliPermissionRequest.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CliPermissionRequestEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    conversation_id: str | Unset = UNSET,
) -> EnumerationResultOfCliPermissionRequest:
    """Enumerate CLI permission requests

     One page of the permission prompts CLI captains raised for their own tools, newest first, with the
    total. Admins see their tenant (global admins every tenant); other users see requests from their own
    missions and conversations. Inputs are redacted. Each request carries canDecide and canRemember for
    the caller. The JSON body (CliPermissionRequestEnumerateRequest) or the querystring carries Status
    (Pending, Allowed, Denied, Expired, or Cancelled), MissionId, ConversationId, CaptainId, VesselId,
    MaxResults (1 to 1000, default 10), Skip and ContinuationToken.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        mission_id (str | Unset): Filter: missionId
        captain_id (str | Unset): Filter: captainId
        vessel_id (str | Unset): Filter: vesselId
        conversation_id (str | Unset): Filter: conversationId
        body (CliPermissionRequestEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            mission_id=mission_id,
            captain_id=captain_id,
            vessel_id=vessel_id,
            conversation_id=conversation_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: CliPermissionRequestEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    status: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    conversation_id: str | Unset = UNSET,
) -> EnumerationResultOfCliPermissionRequest:
    """Enumerate CLI permission requests

     One page of the permission prompts CLI captains raised for their own tools, newest first, with the
    total. Admins see their tenant (global admins every tenant); other users see requests from their own
    missions and conversations. Inputs are redacted. Each request carries canDecide and canRemember for
    the caller. The JSON body (CliPermissionRequestEnumerateRequest) or the querystring carries Status
    (Pending, Allowed, Denied, Expired, or Cancelled), MissionId, ConversationId, CaptainId, VesselId,
    MaxResults (1 to 1000, default 10), Skip and ContinuationToken.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        status (str | Unset): Filter: status
        mission_id (str | Unset): Filter: missionId
        captain_id (str | Unset): Filter: captainId
        vessel_id (str | Unset): Filter: vesselId
        conversation_id (str | Unset): Filter: conversationId
        body (CliPermissionRequestEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            status=status,
            mission_id=mission_id,
            captain_id=captain_id,
            vessel_id=vessel_id,
            conversation_id=conversation_id,
        ),
        _parse_response,
    )
