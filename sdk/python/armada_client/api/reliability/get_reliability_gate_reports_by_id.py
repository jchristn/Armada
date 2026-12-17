from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.gate_report import GateReport


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/reliability/gate-reports/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> GateReport:
    if response.status_code == 200:
        response_200 = GateReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> GateReport:
    """Get a gate report

     One stored acceptance gate report; id latest returns the newest. Global and tenant admins (403
    otherwise); 404 when none is stored.

    Args:
        id (str): Report ID (gate- prefix) or latest

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> GateReport:
    """Get a gate report

     One stored acceptance gate report; id latest returns the newest. Global and tenant admins (403
    otherwise); 404 when none is stored.

    Args:
        id (str): Report ID (gate- prefix) or latest

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
