from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...models.employee_create_request import EmployeeCreateRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EmployeeCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = Employee.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EmployeeCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> Employee | IdempotentReplayNotice:
    """Create an employee

     Creates an employee in the caller's tenant, with revision 1. Name is required. ParentEmployeeId is
    its manager; without one it is a root that answers to OwnerUserId, by default the caller. With no
    Duties it gets General, and with no PromptTemplateName the template of its first duty. A caller who
    is no admin creates a user-specific employee. Reason and Evidence are kept on the revision.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EmployeeCreateRequest):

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
    body: EmployeeCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> Employee | IdempotentReplayNotice:
    """Create an employee

     Creates an employee in the caller's tenant, with revision 1. Name is required. ParentEmployeeId is
    its manager; without one it is a root that answers to OwnerUserId, by default the caller. With no
    Duties it gets General, and with no PromptTemplateName the template of its first duty. A caller who
    is no admin creates a user-specific employee. Reason and Evidence are kept on the revision.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (EmployeeCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
