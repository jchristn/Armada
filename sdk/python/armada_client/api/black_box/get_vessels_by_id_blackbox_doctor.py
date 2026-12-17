from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_doctor_page import BlackBoxDoctorPage
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    window_days: int | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["windowDays"] = window_days

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/blackbox-doctor".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxDoctorPage:
    if response.status_code == 200:
        response_200 = BlackBoxDoctorPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    window_days: int | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> BlackBoxDoctorPage:
    """Get the vessel's black box configuration doctor

     Configuration recommendations that recur across the vessel's black box entries in a window
    (windowDays, 1 to 365, default 30), grouped by rule and setting with the count, first and last seen
    and the newest entry as the example (apply it with apply_blackbox_recommendation). Most frequent
    first. The records of the newest 200 entries in the window are read (entriesScanned, scanTruncated);
    entries the caller cannot see are not counted.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        window_days (int | Unset): Window in days, 1 to 365 (default 30)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            id=id,
            window_days=window_days,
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
    window_days: int | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> BlackBoxDoctorPage:
    """Get the vessel's black box configuration doctor

     Configuration recommendations that recur across the vessel's black box entries in a window
    (windowDays, 1 to 365, default 30), grouped by rule and setting with the count, first and last seen
    and the newest entry as the example (apply it with apply_blackbox_recommendation). Most frequent
    first. The records of the newest 200 entries in the window are read (entriesScanned, scanTruncated);
    entries the caller cannot see are not counted.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        window_days (int | Unset): Window in days, 1 to 365 (default 30)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            window_days=window_days,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
