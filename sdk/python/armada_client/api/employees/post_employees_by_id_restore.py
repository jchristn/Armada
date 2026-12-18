from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.restore_request import RestoreRequest
from ...models.tree_operation_result import TreeOperationResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RestoreRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/restore".format(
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
    body: RestoreRequest | Unset = UNSET,
) -> TreeOperationResult:
    """Restore a retired employee

     Brings a retired employee back under its old manager, another one, or as a root. A signed-in
    person's act (PersonOnly). Counts against the tenant's MaxEmployees like a hire
    (TenantLimitExceeded). NotRetired for an active employee.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RestoreRequest | Unset):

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
    body: RestoreRequest | Unset = UNSET,
) -> TreeOperationResult:
    """Restore a retired employee

     Brings a retired employee back under its old manager, another one, or as a root. A signed-in
    person's act (PersonOnly). Counts against the tenant's MaxEmployees like a hire
    (TenantLimitExceeded). NotRetired for an active employee.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (RestoreRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
