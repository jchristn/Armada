from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor import Harbor
from ...models.harbor_input import HarborInput


def _get_kwargs(
    id: str,
    *,
    body: HarborInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/harbors/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Harbor:
    if response.status_code == 200:
        response_200 = Harbor.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: HarborInput,
) -> Harbor:
    """[Experimental] Update a Harbor

     Updates operator-editable fields (name, capacity, enabled, and whether it is a publishing host,
    which work that receives no secret stays away from; only a person changes that). Runtime state is
    managed by the link.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        body (HarborInput):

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
    body: HarborInput,
) -> Harbor:
    """[Experimental] Update a Harbor

     Updates operator-editable fields (name, capacity, enabled, and whether it is a publishing host,
    which work that receives no secret stays away from; only a person changes that). Runtime state is
    managed by the link.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        body (HarborInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
