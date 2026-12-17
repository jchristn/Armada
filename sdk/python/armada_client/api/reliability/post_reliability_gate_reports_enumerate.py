from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_gate_report import EnumerationResultOfGateReport
from ...models.gate_report_query import GateReportQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: GateReportQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/reliability/gate-reports/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfGateReport:
    if response.status_code == 200:
        response_200 = EnumerationResultOfGateReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: GateReportQuery | Unset = UNSET,
) -> EnumerationResultOfGateReport:
    """Enumerate gate reports

     The POST form of GET /api/v1/reliability/gate-reports: stored acceptance gate reports, newest first.
    The JSON body (GateReportQuery) carries MaxResults (1-100, default 10), Skip and ContinuationToken;
    an empty body returns the first page. Global and tenant admins (403 otherwise).

    Args:
        body (GateReportQuery | Unset):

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
    body: GateReportQuery | Unset = UNSET,
) -> EnumerationResultOfGateReport:
    """Enumerate gate reports

     The POST form of GET /api/v1/reliability/gate-reports: stored acceptance gate reports, newest first.
    The JSON body (GateReportQuery) carries MaxResults (1-100, default 10), Skip and ContinuationToken;
    an empty body returns the first page. Global and tenant admins (403 otherwise).

    Args:
        body (GateReportQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
