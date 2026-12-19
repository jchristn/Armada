from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.revision_effect import RevisionEffect
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    number: str,
    *,
    against: int | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["against"] = against

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employees/{id}/revisions/{number}/effect".format(
            id=quote(str(id), safe=""),
            number=quote(str(number), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RevisionEffect:
    if response.status_code == 200:
        response_200 = RevisionEffect.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    number: str,
    *,
    client: ArmadaClient,
    against: int | Unset = UNSET,
) -> RevisionEffect:
    """Compare a revision with the one before it

     Measures of an employee under a revision of its definition and under the last one before it that did
    work, each with its interval and its sample size. A difference counts only when the two intervals do
    not overlap; otherwise the answer is no measurable change yet, with both sample sizes.

    Args:
        id (str): Employee ID (emp_ prefix)
        number (str): Revision number
        against (int | Unset): Compare with this revision instead

    """

    return client.call(
        _get_kwargs(
            id=id,
            number=number,
            against=against,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    number: str,
    *,
    client: ArmadaClient,
    against: int | Unset = UNSET,
) -> RevisionEffect:
    """Compare a revision with the one before it

     Measures of an employee under a revision of its definition and under the last one before it that did
    work, each with its interval and its sample size. A difference counts only when the two intervals do
    not overlap; otherwise the answer is no measurable change yet, with both sample sizes.

    Args:
        id (str): Employee ID (emp_ prefix)
        number (str): Revision number
        against (int | Unset): Compare with this revision instead

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            number=number,
            against=against,
        ),
        _parse_response,
    )
