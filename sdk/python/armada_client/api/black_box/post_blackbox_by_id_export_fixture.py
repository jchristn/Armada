from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_fixture import BlackBoxFixture
from ...models.black_box_fixture_export_request import BlackBoxFixtureExportRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: BlackBoxFixtureExportRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/export-fixture".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxFixture:
    if response.status_code == 200:
        response_200 = BlackBoxFixture.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxFixtureExportRequest | Unset = UNSET,
) -> BlackBoxFixture:
    """Export a black box entry as a regression fixture

     The entry as a sanitized fixture (record with secrets, tenant and user ids, host paths and the
    repository URL removed, plus the rule ids and triage the advisor produces now) for
    src/Test.Shared/Fixtures/BlackBox. Global admins only.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (BlackBoxFixtureExportRequest | Unset):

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
    body: BlackBoxFixtureExportRequest | Unset = UNSET,
) -> BlackBoxFixture:
    """Export a black box entry as a regression fixture

     The entry as a sanitized fixture (record with secrets, tenant and user ids, host paths and the
    repository URL removed, plus the rule ids and triage the advisor produces now) for
    src/Test.Shared/Fixtures/BlackBox. Global admins only.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        body (BlackBoxFixtureExportRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
