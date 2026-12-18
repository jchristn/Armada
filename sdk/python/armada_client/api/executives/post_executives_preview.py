from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.executive_create_request import ExecutiveCreateRequest
from ...models.executive_preview import ExecutivePreview
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ExecutiveCreateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/executives/preview",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ExecutivePreview:
    if response.status_code == 200:
        response_200 = ExecutivePreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ExecutiveCreateRequest | Unset = UNSET,
) -> ExecutivePreview:
    """Preview an executive

     Says in plain words what the executive of this request could do without asking and what it would ask
    for, before it exists. Authority holds the starting point written out item by item. NotCovered and
    Containment say what Armada's authority does not reach. Captains says whether a captain it may use
    supports approval gating, which every executive needs. Writes nothing. Once it exists, preview it
    with POST /api/v1/employees/{id}/authority/preview.

    Args:
        body (ExecutiveCreateRequest | Unset):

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
    body: ExecutiveCreateRequest | Unset = UNSET,
) -> ExecutivePreview:
    """Preview an executive

     Says in plain words what the executive of this request could do without asking and what it would ask
    for, before it exists. Authority holds the starting point written out item by item. NotCovered and
    Containment say what Armada's authority does not reach. Captains says whether a captain it may use
    supports approval gating, which every executive needs. Writes nothing. Once it exists, preview it
    with POST /api/v1/employees/{id}/authority/preview.

    Args:
        body (ExecutiveCreateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
