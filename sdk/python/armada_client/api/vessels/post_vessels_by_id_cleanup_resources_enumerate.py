from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_vessel_cleanup_resource import EnumerationResultOfVesselCleanupResource
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/cleanup/resources/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfVesselCleanupResource:
    if response.status_code == 200:
        response_200 = EnumerationResultOfVesselCleanupResource.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfVesselCleanupResource:
    """Enumerate vessel cleanup resources

     POST form of GET /api/v1/vessels/{id}/cleanup/resources: the EnumerationQuery (maxResults, skip,
    continuationToken, status) comes from the body, and querystring values override it.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (EnumerationQuery | Unset):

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
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfVesselCleanupResource:
    """Enumerate vessel cleanup resources

     POST form of GET /api/v1/vessels/{id}/cleanup/resources: the EnumerationQuery (maxResults, skip,
    continuationToken, status) comes from the body, and querystring values override it.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
