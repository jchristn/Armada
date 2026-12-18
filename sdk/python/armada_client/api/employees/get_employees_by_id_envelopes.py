from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_envelope_view import EmployeeEnvelopeView


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/envelopes".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeEnvelopeView:
    if response.status_code == 200:
        response_200 = EmployeeEnvelopeView.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> EmployeeEnvelopeView:
    """Get the envelopes of an employee

     The largest task the employee does reliably, per duty and tier or per captain target: files changed,
    steps, context tokens and capabilities. Beside each configured envelope is the measured one, taken
    from the employee's own finished slices (the largest size band it passed first time in at least
    eight of its last ten attempts) with its sample count. A measured envelope is advice until someone
    accepts it.

    Args:
        id (str): Employee id, name or handle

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
) -> EmployeeEnvelopeView:
    """Get the envelopes of an employee

     The largest task the employee does reliably, per duty and tier or per captain target: files changed,
    steps, context tokens and capabilities. Beside each configured envelope is the measured one, taken
    from the employee's own finished slices (the largest size band it passed first time in at least
    eight of its last ten attempts) with its sample count. A measured envelope is advice until someone
    accepts it.

    Args:
        id (str): Employee id, name or handle

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
