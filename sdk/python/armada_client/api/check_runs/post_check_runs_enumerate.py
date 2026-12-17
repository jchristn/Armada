from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.check_run_query import CheckRunQuery
from ...models.enumeration_result_of_check_run import EnumerationResultOfCheckRun
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: CheckRunQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/check-runs/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfCheckRun:
    if response.status_code == 200:
        response_200 = EnumerationResultOfCheckRun.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CheckRunQuery | Unset = UNSET,
) -> EnumerationResultOfCheckRun:
    """Enumerate check runs

     Paginated check-run enumeration with body or query filters.

    Args:
        body (CheckRunQuery | Unset):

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
    body: CheckRunQuery | Unset = UNSET,
) -> EnumerationResultOfCheckRun:
    """Enumerate check runs

     Paginated check-run enumeration with body or query filters.

    Args:
        body (CheckRunQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
