from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.next_wake import NextWake


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/next-wake".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> NextWake:
    if response.status_code == 200:
        response_200 = NextWake.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> NextWake:
    """Get the next wake of an employee

     When the employee wakes by itself next and why: the earliest of its standing orders (Source
    Schedule, with the order and its Title) and its one-time wakes (Source Once, with the wake).
    Triggers counts the triggers that wake it when something happens. With no DueUtc and no Triggers
    nothing wakes it, and it works only when somebody asks; Drafts and Paused say whether an order waits
    to be started. Frozen says that a freeze holds its wakes. The organization tree carries the same for
    each employee.

    Args:
        id (str): Employee ID (emp_ prefix)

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
) -> NextWake:
    """Get the next wake of an employee

     When the employee wakes by itself next and why: the earliest of its standing orders (Source
    Schedule, with the order and its Title) and its one-time wakes (Source Once, with the wake).
    Triggers counts the triggers that wake it when something happens. With no DueUtc and no Triggers
    nothing wakes it, and it works only when somebody asks; Drafts and Paused say whether an order waits
    to be started. Frozen says that a freeze holds its wakes. The organization tree carries the same for
    each employee.

    Args:
        id (str): Employee ID (emp_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
