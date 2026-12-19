from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.success_result import SuccessResult


def _get_kwargs(
    id: str,
    server_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/employees/{id}/tool-grants/{server_id}".format(
            id=quote(str(id), safe=""),
            server_id=quote(str(server_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> SuccessResult:
    if response.status_code == 200:
        response_200 = SuccessResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    server_id: str,
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Revoke a tool server grant

     Tenant admins. Takes a tool server away from an employee; a run that has it keeps it until it ends.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        server_id (str): Tool server ID (tls_ prefix) or name

    """

    return client.call(
        _get_kwargs(
            id=id,
            server_id=server_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    server_id: str,
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Revoke a tool server grant

     Tenant admins. Takes a tool server away from an employee; a run that has it keeps it until it ends.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        server_id (str): Tool server ID (tls_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            server_id=server_id,
        ),
        _parse_response,
    )
