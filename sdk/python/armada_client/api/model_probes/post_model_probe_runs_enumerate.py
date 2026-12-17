from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_model_probe_run import EnumerationResultOfModelProbeRun
from ...models.model_probe_run_query import ModelProbeRunQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ModelProbeRunQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-probe-runs/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfModelProbeRun:
    if response.status_code == 200:
        response_200 = EnumerationResultOfModelProbeRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ModelProbeRunQuery | Unset = UNSET,
) -> EnumerationResultOfModelProbeRun:
    """Enumerate model probe runs

     One page of quick model probe runs visible to the caller, newest first. The JSON body
    (ModelProbeRunQuery) carries TenantId (global admins only), CaptainId, ModelEndpointId, Status,
    MaxResults (1-1000, default 100), Skip and ContinuationToken.

    Args:
        body (ModelProbeRunQuery | Unset):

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
    body: ModelProbeRunQuery | Unset = UNSET,
) -> EnumerationResultOfModelProbeRun:
    """Enumerate model probe runs

     One page of quick model probe runs visible to the caller, newest first. The JSON body
    (ModelProbeRunQuery) carries TenantId (global admins only), CaptainId, ModelEndpointId, Status,
    MaxResults (1-1000, default 100), Skip and ContinuationToken.

    Args:
        body (ModelProbeRunQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
