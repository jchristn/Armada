from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_envelope_request_input import EmployeeEnvelopeRequestInput
from ...models.employee_envelope_view import EmployeeEnvelopeView


def _get_kwargs(
    id: str,
    *,
    body: EmployeeEnvelopeRequestInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/employees/{id}/envelopes".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: EmployeeEnvelopeRequestInput,
) -> EmployeeEnvelopeView:
    """Set an envelope of an employee

     Sets the envelope for one scope: Duty and Tier (leave either out for every one), or a CaptainTarget.
    Another call with the same scope replaces it, and one without any limit clears it. AcceptMeasured
    takes the measured limits for the duty and tier instead of the ones in the body. The limit of a
    slice is the smallest of this, the vessel's WorkerEnvelope and the mission's own.

    Args:
        id (str): Employee id, name or handle
        body (EmployeeEnvelopeRequestInput):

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
    body: EmployeeEnvelopeRequestInput,
) -> EmployeeEnvelopeView:
    """Set an envelope of an employee

     Sets the envelope for one scope: Duty and Tier (leave either out for every one), or a CaptainTarget.
    Another call with the same scope replaces it, and one without any limit clears it. AcceptMeasured
    takes the measured limits for the duty and tier instead of the ones in the body. The limit of a
    slice is the smallest of this, the vessel's WorkerEnvelope and the mission's own.

    Args:
        id (str): Employee id, name or handle
        body (EmployeeEnvelopeRequestInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
