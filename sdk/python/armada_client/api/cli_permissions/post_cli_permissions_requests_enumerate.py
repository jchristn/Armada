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
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/cli-permissions/requests/enumerate",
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
) -> EnumerationResultOfCliPermissionRequest:
    """Enumerate CLI permission requests

     One page of the permission prompts CLI captains raised for their own tools, newest first, with the
    total. Admins see their tenant (global admins every tenant); other users see requests from their own
    missions and Ask conversations. Inputs are redacted. Each request carries canDecide and canRemember
    for the caller. The JSON body (CliPermissionRequestEnumerateRequest) or the querystring carries
    Status (Pending, Allowed, Denied, Expired, or Cancelled), MissionId, ThreadId, CaptainId, VesselId,
    MaxResults (1 to 1000, default 10), Skip and ContinuationToken.

    Args:
        body (CliPermissionRequestEnumerateRequest | Unset):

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
    body: CliPermissionRequestEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfCliPermissionRequest:
    """Enumerate CLI permission requests

     One page of the permission prompts CLI captains raised for their own tools, newest first, with the
    total. Admins see their tenant (global admins every tenant); other users see requests from their own
    missions and Ask conversations. Inputs are redacted. Each request carries canDecide and canRemember
    for the caller. The JSON body (CliPermissionRequestEnumerateRequest) or the querystring carries
    Status (Pending, Allowed, Denied, Expired, or Cancelled), MissionId, ThreadId, CaptainId, VesselId,
    MaxResults (1 to 1000, default 10), Skip and ContinuationToken.

    Args:
        body (CliPermissionRequestEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
