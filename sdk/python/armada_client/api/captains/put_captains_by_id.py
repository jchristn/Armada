from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain import Captain
from ...models.captain_input import CaptainInput


def _get_kwargs(
    id: str,
    *,
    body: CaptainInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/captains/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Captain:
    if response.status_code == 200:
        response_200 = Captain.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: CaptainInput,
) -> Captain:
    """Update a captain

     Partially updates a captain: only the configuration fields present in the body change (an explicit
    null clears a field); omitted fields keep their stored values, including the usage capture fields.
    Custom usage capture requires a valid executable/argument command (400 otherwise, nothing stored).
    Operational fields (state, process, mission) are preserved.

    Args:
        id (str): Captain ID (cpt_ prefix)
        body (CaptainInput):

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
    body: CaptainInput,
) -> Captain:
    """Update a captain

     Partially updates a captain: only the configuration fields present in the body change (an explicit
    null clears a field); omitted fields keep their stored values, including the usage capture fields.
    Custom usage capture requires a valid executable/argument command (400 otherwise, nothing stored).
    Operational fields (state, process, mission) are preserved.

    Args:
        id (str): Captain ID (cpt_ prefix)
        body (CaptainInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
