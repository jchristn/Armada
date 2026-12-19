from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.desk import Desk


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/desk".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Desk:
    if response.status_code == 200:
        response_200 = Desk.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Desk:
    """Get an employee's desk

     The desk an executive or a manager keeps, built from the records and never from a model's
    recollection: its objectives, its team with what each member is doing and how much waits in their
    inboxes, the work its lineages have under way with who asked for it, the proposals and escalations
    that wait, what is frozen, its last wakes, the newest reports from below and its last brief, and its
    health with the reasons. Each list holds at most 25 entries; Truncated names the lists that had
    more. Stored, and rebuilt when a record it reads changed or after five minutes. Tenant admins,
    people who may talk to the organization's executive, and the runs of the employee and the managers
    above it may read it.

    Args:
        id (str): Employee ID (emp_ prefix) or name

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
) -> Desk:
    """Get an employee's desk

     The desk an executive or a manager keeps, built from the records and never from a model's
    recollection: its objectives, its team with what each member is doing and how much waits in their
    inboxes, the work its lineages have under way with who asked for it, the proposals and escalations
    that wait, what is frozen, its last wakes, the newest reports from below and its last brief, and its
    health with the reasons. Each list holds at most 25 entries; Truncated names the lists that had
    more. Stored, and rebuilt when a record it reads changed or after five minutes. Tenant admins,
    people who may talk to the organization's executive, and the runs of the employee and the managers
    above it may read it.

    Args:
        id (str): Employee ID (emp_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
