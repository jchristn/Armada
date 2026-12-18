from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.retune_trial import RetuneTrial


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/trials/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RetuneTrial:
    if response.status_code == 200:
        response_200 = RetuneTrial.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RetuneTrial:
    """Get a trial

     A trial or shadow run with its counts and, once it ended, its outcome and summary.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says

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
) -> RetuneTrial:
    """Get a trial

     A trial or shadow run with its counts and, once it ended, its outcome and summary.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
