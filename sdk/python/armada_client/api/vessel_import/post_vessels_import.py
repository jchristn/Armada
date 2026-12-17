from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_import_request import VesselImportRequest
from ...models.vessel_import_response import VesselImportResponse


def _get_kwargs(
    *,
    body: VesselImportRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/import",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselImportResponse:
    if response.status_code == 200:
        response_200 = VesselImportResponse.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = VesselImportResponse.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VesselImportRequest,
) -> VesselImportResponse:
    """Import discovered vessels

     Creates vessels for the selected candidates of a discovered batch. Runs inline (200) when the
    selection is at or below Import.InlineBatchLimit, otherwise runs as a background job (202 with
    jobId). Re-importing a path that already has a vessel records SkippedExisting. With
    categorization.enabled, a FleetCategorization job starts after the vessels exist: the captain
    recommends fleets for the selected vessels (created and already existing); the captain must exist in
    the tenant (400 otherwise). Requires TenantAdmin.

    Args:
        body (VesselImportRequest):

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
    body: VesselImportRequest,
) -> VesselImportResponse:
    """Import discovered vessels

     Creates vessels for the selected candidates of a discovered batch. Runs inline (200) when the
    selection is at or below Import.InlineBatchLimit, otherwise runs as a background job (202 with
    jobId). Re-importing a path that already has a vessel records SkippedExisting. With
    categorization.enabled, a FleetCategorization job starts after the vessels exist: the captain
    recommends fleets for the selected vessels (created and already existing); the captain must exist in
    the tenant (400 otherwise). Requires TenantAdmin.

    Args:
        body (VesselImportRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
