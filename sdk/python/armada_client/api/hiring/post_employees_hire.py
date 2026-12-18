from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.hire_request_input import HireRequestInput
from ...models.hire_result import HireResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: HireRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/hire",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> HireResult | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = HireResult.from_dict(response.json())

        return response_201

    if response.status_code == 202:
        response_202 = HireResult.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: HireRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> HireResult | IdempotentReplayNotice:
    """Hire an employee

     Creates an employee from a template or a definition written out, with the authority asked for. A
    person hires as with create employee and grants authority as with a grant (fresh proof of presence
    when it gives authority). TemplateId fills the title, description, duties, instructions and
    suggested routing the request leaves out; Instructions are stored as the employee's own prompt
    template after the first duty's. Writes revision 1 and the employee.hired event. 201 with the
    employee and its authority.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HireRequestInput):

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
    body: HireRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> HireResult | IdempotentReplayNotice:
    """Hire an employee

     Creates an employee from a template or a definition written out, with the authority asked for. A
    person hires as with create employee and grants authority as with a grant (fresh proof of presence
    when it gives authority). TemplateId fills the title, description, duties, instructions and
    suggested routing the request leaves out; Instructions are stored as the employee's own prompt
    template after the first duty's. Writes revision 1 and the employee.hired event. 201 with the
    employee and its authority.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HireRequestInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
