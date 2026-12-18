from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.upgrade_report_page import UpgradeReportPage
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    client_query: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["client"] = client_query

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/upgrade-report",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> UpgradeReportPage:
    if response.status_code == 200:
        response_200 = UpgradeReportPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    client_query: str | Unset = UNSET,
) -> UpgradeReportPage:
    """Read what the last upgrade changed

     The report of the last finished upgrade from an older major version, with the caller's Harbors that
    need an update. Report is null when the server was installed with this version. Show says whether
    the client should open its What Changed page by itself: once per person in each kind of client. A
    caller who is no global administrator gets only what concerns its tenant, and Restricted is true.

    Args:
        client_query (str | Unset): The client that asks: Dashboard, Tui or Mobile. Without it
            Show is false

    """

    return client.call(
        _get_kwargs(
            client_query=client_query,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    client_query: str | Unset = UNSET,
) -> UpgradeReportPage:
    """Read what the last upgrade changed

     The report of the last finished upgrade from an older major version, with the caller's Harbors that
    need an update. Report is null when the server was installed with this version. Show says whether
    the client should open its What Changed page by itself: once per person in each kind of client. A
    caller who is no global administrator gets only what concerns its tenant, and Restricted is true.

    Args:
        client_query (str | Unset): The client that asks: Dashboard, Tui or Mobile. Without it
            Show is false

    """

    return await client.call_async(
        _get_kwargs(
            client_query=client_query,
        ),
        _parse_response,
    )
