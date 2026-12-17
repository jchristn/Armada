from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runbook import Runbook
from ...models.runbook_upsert_request import RunbookUpsertRequest


def _get_kwargs(
    *,
    body: RunbookUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runbooks",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Runbook:
    if response.status_code == 201:
        response_201 = Runbook.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RunbookUpsertRequest,
) -> Runbook:
    """Create a runbook

     Creates a playbook-backed runbook with explicit or derived steps and parameters.

    Args:
        body (RunbookUpsertRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: RunbookUpsertRequest,
) -> Runbook:
    """Create a runbook

     Creates a playbook-backed runbook with explicit or derived steps and parameters.

    Args:
        body (RunbookUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
