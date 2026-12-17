from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_reservation_page import VesselReservationPage
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/reservations".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselReservationPage:
    if response.status_code == 200:
        response_200 = VesselReservationPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> VesselReservationPage:
    """List vessel reservations

     One page of the vessel's soft directory reservations: active missions whose scoped files sit in a
    directory the black box marks as a conflict hotspot (at least blackBox.hotspotReservationThreshold
    entries; 0 turns reservations off and the page is empty). A second mission touching a reserved
    directory is warned at dispatch, or chained after the reserving mission when the vessel has
    serializeOverlappingMissions. Ordered by directory then mission id; at most 200 active missions and
    1000 hotspot directories are read (scanTruncated).

    Args:
        id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> VesselReservationPage:
    """List vessel reservations

     One page of the vessel's soft directory reservations: active missions whose scoped files sit in a
    directory the black box marks as a conflict hotspot (at least blackBox.hotspotReservationThreshold
    entries; 0 turns reservations off and the page is empty). A second mission touching a reserved
    directory is warned at dispatch, or chained after the reserving mission when the vessel has
    serializeOverlappingMissions. Ordered by directory then mission id; at most 200 active missions and
    1000 hotspot directories are read (scanTruncated).

    Args:
        id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
