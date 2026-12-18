from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.hire_preview import HirePreview
from ...models.hire_request_input import HireRequestInput


def _get_kwargs(
    *,
    body: HireRequestInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/hire/preview",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> HirePreview:
    if response.status_code == 200:
        response_200 = HirePreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: HireRequestInput,
) -> HirePreview:
    """Preview a hire

     Everything a hire would do, without doing it: the employee, each authority item asked and what it is
    cut down to, the four hire guards with their limits and counts (for a hire by an employee), and the
    outcome: Hired, Requested or Refused.

    Args:
        body (HireRequestInput):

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
    body: HireRequestInput,
) -> HirePreview:
    """Preview a hire

     Everything a hire would do, without doing it: the employee, each authority item asked and what it is
    cut down to, the four hire guards with their limits and counts (for a hire by an employee), and the
    outcome: Hired, Requested or Refused.

    Args:
        body (HireRequestInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
