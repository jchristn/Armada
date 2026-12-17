from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.usage_selection_recovery import UsageSelectionRecovery
from ...models.usage_selection_recovery_request import UsageSelectionRecoveryRequest


def _get_kwargs(
    id: str,
    *,
    body: UsageSelectionRecoveryRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/{id}/captain-selection/recovery".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> UsageSelectionRecovery:
    if response.status_code == 200:
        response_200 = UsageSelectionRecovery.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: UsageSelectionRecoveryRequest,
) -> UsageSelectionRecovery:
    """Authorize captain selection recovery

    Args:
        id (str): Mission or decision identifier
        body (UsageSelectionRecoveryRequest):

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
    body: UsageSelectionRecoveryRequest,
) -> UsageSelectionRecovery:
    """Authorize captain selection recovery

    Args:
        id (str): Mission or decision identifier
        body (UsageSelectionRecoveryRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
