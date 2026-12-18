from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.retire_request import RetireRequest
from ...models.tree_operation_result import TreeOperationResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RetireRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/retire".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> TreeOperationResult:
    if response.status_code == 200:
        response_200 = TreeOperationResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RetireRequest | Unset = UNSET,
) -> TreeOperationResult:
    """Retire an employee

     Retires the employee: it takes no new work, its open inbox items are closed as Cancelled, its Agent
    Card is withdrawn, its direct reports move to the successor (by default its manager) and its
    authority is revoked. The record, its revisions and its history stay.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RetireRequest | Unset):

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
    body: RetireRequest | Unset = UNSET,
) -> TreeOperationResult:
    """Retire an employee

     Retires the employee: it takes no new work, its open inbox items are closed as Cancelled, its Agent
    Card is withdrawn, its direct reports move to the successor (by default its manager) and its
    authority is revoked. The record, its revisions and its history stay.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RetireRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
