from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_template import EmployeeTemplate
from ...models.employee_template_request import EmployeeTemplateRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EmployeeTemplateRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employee-templates",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeTemplate | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = EmployeeTemplate.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EmployeeTemplateRequest,
    idempotency_key: str | Unset = UNSET,
) -> EmployeeTemplate | IdempotentReplayNotice:
    """Create an employee template

     Stores a job description for the tenant: title, duties, instructions, suggested skills, envelope and
    routing, and the role it usually reports to. Tenant admin. Name is unique in the tenant, built-in
    names included.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EmployeeTemplateRequest):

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
    body: EmployeeTemplateRequest,
    idempotency_key: str | Unset = UNSET,
) -> EmployeeTemplate | IdempotentReplayNotice:
    """Create an employee template

     Stores a job description for the tenant: title, duties, instructions, suggested skills, envelope and
    routing, and the role it usually reports to. Tenant admin. Name is unique in the tenant, built-in
    names included.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EmployeeTemplateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
