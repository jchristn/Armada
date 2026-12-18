from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_doctor_page import BlackBoxDoctorPage
from ...models.black_box_doctor_request import BlackBoxDoctorRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: BlackBoxDoctorRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    window_days: int | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["windowDays"] = window_days

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/blackbox-doctor/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: BlackBoxDoctorRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    window_days: int | Unset = UNSET,
) -> BlackBoxDoctorPage:
    """Enumerate the vessel's black box configuration doctor

     POST form of GET /api/v1/vessels/{id}/blackbox-doctor: windowDays and paging come from the body, and
    querystring values override them.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        window_days (int | Unset): Filter: windowDays
        body (BlackBoxDoctorRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            window_days=window_days,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxDoctorRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    window_days: int | Unset = UNSET,
) -> BlackBoxDoctorPage:
    """Enumerate the vessel's black box configuration doctor

     POST form of GET /api/v1/vessels/{id}/blackbox-doctor: windowDays and paging come from the body, and
    querystring values override them.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        window_days (int | Unset): Filter: windowDays
        body (BlackBoxDoctorRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            window_days=window_days,
        ),
        _parse_response,
    )
