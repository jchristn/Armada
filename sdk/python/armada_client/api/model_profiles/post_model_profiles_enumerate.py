from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_model_profile import EnumerationResultOfModelProfile
from ...models.model_profile_query import ModelProfileQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ModelProfileQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-profiles/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfModelProfile:
    if response.status_code == 200:
        response_200 = EnumerationResultOfModelProfile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ModelProfileQuery | Unset = UNSET,
) -> EnumerationResultOfModelProfile:
    """Enumerate model profiles

     One page of model profiles visible to the caller, newest first, without their revisions. The JSON
    body (ModelProfileQuery) carries TenantId (global admins only), Runtime, Provider, ModelContains,
    MaxResults (1-1000, default 100), Skip and ContinuationToken.

    Args:
        body (ModelProfileQuery | Unset):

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
    body: ModelProfileQuery | Unset = UNSET,
) -> EnumerationResultOfModelProfile:
    """Enumerate model profiles

     One page of model profiles visible to the caller, newest first, without their revisions. The JSON
    body (ModelProfileQuery) carries TenantId (global admins only), Runtime, Provider, ModelContains,
    MaxResults (1-1000, default 100), Skip and ContinuationToken.

    Args:
        body (ModelProfileQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
