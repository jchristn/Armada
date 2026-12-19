from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.trigger_write_request import TriggerWriteRequest
from ...models.trigger_write_result import TriggerWriteResult


def _get_kwargs(
    id: str,
    *,
    body: TriggerWriteRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/triggers/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> TriggerWriteResult:
    if response.status_code == 200:
        response_200 = TriggerWriteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: TriggerWriteRequest,
) -> TriggerWriteResult:
    """Change a trigger

     A person's act. A field left out is kept; the kind does not change. RotateSecret replaces the
    signing secret and answers with the new one this once: senders using the old one are refused from
    then on.

    Args:
        id (str): Trigger ID (trg_ prefix) or name
        body (TriggerWriteRequest):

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
    body: TriggerWriteRequest,
) -> TriggerWriteResult:
    """Change a trigger

     A person's act. A field left out is kept; the kind does not change. RotateSecret replaces the
    signing secret and answers with the new one this once: senders using the old one are refused from
    then on.

    Args:
        id (str): Trigger ID (trg_ prefix) or name
        body (TriggerWriteRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
