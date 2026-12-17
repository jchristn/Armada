from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.check_run import CheckRun
from ...models.check_run_request import CheckRunRequest


def _get_kwargs(
    *,
    body: CheckRunRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/check-runs",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CheckRun:
    if response.status_code == 201:
        response_201 = CheckRun.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CheckRunRequest,
) -> CheckRun:
    """Run a check

     Executes a structured build, test, deploy, or verification check and persists the result.

    Args:
        body (CheckRunRequest):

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
    body: CheckRunRequest,
) -> CheckRun:
    """Run a check

     Executes a structured build, test, deploy, or verification check and persists the result.

    Args:
        body (CheckRunRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
