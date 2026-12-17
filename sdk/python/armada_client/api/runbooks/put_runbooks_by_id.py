from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runbook import Runbook
from ...models.runbook_upsert_request import RunbookUpsertRequest


def _get_kwargs(
    id: str,
    *,
    body: RunbookUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/runbooks/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Runbook:
    if response.status_code == 200:
        response_200 = Runbook.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RunbookUpsertRequest,
) -> Runbook:
    """Update a runbook

     Updates runbook metadata, markdown overview, steps, and parameters.

    Args:
        id (str): Runbook ID
        body (RunbookUpsertRequest):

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
    body: RunbookUpsertRequest,
) -> Runbook:
    """Update a runbook

     Updates runbook metadata, markdown overview, steps, and parameters.

    Args:
        id (str): Runbook ID
        body (RunbookUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
