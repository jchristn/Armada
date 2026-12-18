from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.upgrade_report_page import UpgradeReportPage
from ...models.upgrade_report_seen_request import UpgradeReportSeenRequest


def _get_kwargs(
    *,
    body: UpgradeReportSeenRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/upgrade-report/seen",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> UpgradeReportPage:
    if response.status_code == 200:
        response_200 = UpgradeReportPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: UpgradeReportSeenRequest,
) -> UpgradeReportPage:
    """Record that the caller has seen what the upgrade changed

     The page then no longer opens by itself for this person in this kind of client. It stays readable.

    Args:
        body (UpgradeReportSeenRequest):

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
    body: UpgradeReportSeenRequest,
) -> UpgradeReportPage:
    """Record that the caller has seen what the upgrade changed

     The page then no longer opens by itself for this person in this kind of client. It stays readable.

    Args:
        body (UpgradeReportSeenRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
