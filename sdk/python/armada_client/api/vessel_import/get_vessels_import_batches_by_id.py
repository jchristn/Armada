from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_import_batch_detail import VesselImportBatchDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/import/batches/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselImportBatchDetail:
    if response.status_code == 200:
        response_200 = VesselImportBatchDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselImportBatchDetail:
    """Get an import batch

     Returns an import batch with all of its items, rebuilt discovery hints, and the fleet
    recommendations of its latest categorization run. A batch from another tenant returns 404.

    Args:
        id (str): Batch ID (vib_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> VesselImportBatchDetail:
    """Get an import batch

     Returns an import batch with all of its items, rebuilt discovery hints, and the fleet
    recommendations of its latest categorization run. A batch from another tenant returns 404.

    Args:
        id (str): Batch ID (vib_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
