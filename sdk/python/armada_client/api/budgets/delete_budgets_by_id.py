from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.budget import Budget


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/budgets/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Budget:
    if response.status_code == 200:
        response_200 = Budget.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Budget:
    """Clear a budget

     Removes a budget. A freeze that it placed stays until a person releases it; Status.FreezeId of the
    answer names it. It takes a signed-in person (PersonOnly) who may release a freeze of that scope.

    Args:
        id (str): Budget ID (bdg_ prefix)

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
) -> Budget:
    """Clear a budget

     Removes a budget. A freeze that it placed stays until a person releases it; Status.FreezeId of the
    answer names it. It takes a signed-in person (PersonOnly) who may release a freeze of that scope.

    Args:
        id (str): Budget ID (bdg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
