from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_model_alert import EnumerationResultOfModelAlert
from ...models.model_alert_query import ModelAlertQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ModelAlertQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-alerts/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfModelAlert:
    if response.status_code == 200:
        response_200 = EnumerationResultOfModelAlert.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ModelAlertQuery | Unset = UNSET,
) -> EnumerationResultOfModelAlert:
    """Enumerate model alerts

     One page of model alerts visible to the caller, most recently raised first. The JSON body
    (ModelAlertQuery) carries TenantId (global admins only), Status, ProfileId, Employee, IncludeIgnored
    (default true), MaxResults (1-1000, default 100), Skip and ContinuationToken.

    Args:
        body (ModelAlertQuery | Unset):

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
    body: ModelAlertQuery | Unset = UNSET,
) -> EnumerationResultOfModelAlert:
    """Enumerate model alerts

     One page of model alerts visible to the caller, most recently raised first. The JSON body
    (ModelAlertQuery) carries TenantId (global admins only), Status, ProfileId, Employee, IncludeIgnored
    (default true), MaxResults (1-1000, default 100), Skip and ContinuationToken.

    Args:
        body (ModelAlertQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
