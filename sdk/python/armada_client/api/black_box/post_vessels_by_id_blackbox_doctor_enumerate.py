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
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/blackbox-doctor/enumerate".format(
            id=quote(str(id), safe=""),
        ),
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
) -> BlackBoxDoctorPage:
    """Enumerate the vessel's black box configuration doctor

     POST form of GET /api/v1/vessels/{id}/blackbox-doctor: windowDays and paging come from the body, and
    querystring values override them.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (BlackBoxDoctorRequest | Unset):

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
    body: BlackBoxDoctorRequest | Unset = UNSET,
) -> BlackBoxDoctorPage:
    """Enumerate the vessel's black box configuration doctor

     POST form of GET /api/v1/vessels/{id}/blackbox-doctor: windowDays and paging come from the body, and
    querystring values override them.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (BlackBoxDoctorRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
