from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.gate_report import GateReport
from ...models.gate_report_input import GateReportInput
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: GateReportInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/reliability/gate-reports",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> GateReport | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = GateReport.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: GateReportInput,
    idempotency_key: str | Unset = UNSET,
) -> GateReport | IdempotentReplayNotice:
    """Upload a gate report

     Stores an acceptance gate report (the Armada.Gate runner uploads the report it wrote to
    benchmarks/results). The Admiral assigns id and uploadedUtc; the newest 200 are kept. The report
    must hold at least one measure or pipeline and be at most 1 MiB; it must not contain endpoint
    addresses or credentials. Global admins only (403 otherwise).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (GateReportInput):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: GateReportInput,
    idempotency_key: str | Unset = UNSET,
) -> GateReport | IdempotentReplayNotice:
    """Upload a gate report

     Stores an acceptance gate report (the Armada.Gate runner uploads the report it wrote to
    benchmarks/results). The Admiral assigns id and uploadedUtc; the newest 200 are kept. The report
    must hold at least one measure or pipeline and be at most 1 MiB; it must not contain endpoint
    addresses or credentials. Global admins only (403 otherwise).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (GateReportInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
