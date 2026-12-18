from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.move_request import MoveRequest
from ...models.tree_operation_result import TreeOperationResult


def _get_kwargs(
    id: str,
    *,
    body: MoveRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/move".format(
            id=quote(str(id), safe=""),
        ),
    }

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
    body: MoveRequest,
) -> TreeOperationResult:
    """Move an employee

     Moves the employee, with everyone below it, under another manager, or makes it a root (a person's
    act). A person may move any employee; an agent only within its own subtree. Authority is recomputed
    against the new chain of managers: an item passed down by a manager that no longer stands above its
    holder is revoked. Moving an executive is a person's act. Refused: Cycle, TooDeep, TooManyReports,
    ManagerRetired.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (MoveRequest):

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
    body: MoveRequest,
) -> TreeOperationResult:
    """Move an employee

     Moves the employee, with everyone below it, under another manager, or makes it a root (a person's
    act). A person may move any employee; an agent only within its own subtree. Authority is recomputed
    against the new chain of managers: an item passed down by a manager that no longer stands above its
    holder is revoked. Moving an executive is a person's act. Refused: Cycle, TooDeep, TooManyReports,
    ManagerRetired.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (MoveRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
