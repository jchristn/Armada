from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_selection_preview import CaptainSelectionPreview
from ...models.captain_target_preview_request import CaptainTargetPreviewRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: CaptainTargetPreviewRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captain-selection/preview",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CaptainSelectionPreview:
    if response.status_code == 200:
        response_200 = CaptainSelectionPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CaptainTargetPreviewRequest | Unset = UNSET,
) -> CaptainSelectionPreview:
    """Preview captain selection for a target

     Who would run work for a captain target (a captain, any captain on a login, or any captain of a
    runtime with an optional model and strategy) and an optional employee, vessel and tier, right now,
    and the runner-up, without a mission. Same routing, eligibility and usage ranking as admission;
    never writes, reserves or launches. Tenant and user come from the caller (a global administrator may
    name TenantId). An invalid target is 400.

    Args:
        body (CaptainTargetPreviewRequest | Unset):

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
    body: CaptainTargetPreviewRequest | Unset = UNSET,
) -> CaptainSelectionPreview:
    """Preview captain selection for a target

     Who would run work for a captain target (a captain, any captain on a login, or any captain of a
    runtime with an optional model and strategy) and an optional employee, vessel and tier, right now,
    and the runner-up, without a mission. Same routing, eligibility and usage ranking as admission;
    never writes, reserves or launches. Tenant and user come from the caller (a global administrator may
    name TenantId). An invalid target is 400.

    Args:
        body (CaptainTargetPreviewRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
