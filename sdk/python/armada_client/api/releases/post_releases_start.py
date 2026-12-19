from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_run import ReleaseRun
from ...models.release_start_request import ReleaseStartRequest


def _get_kwargs(
    *,
    body: ReleaseStartRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/releases/start",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseRun:
    if response.status_code == 201:
        response_201 = ReleaseRun.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ReleaseStartRequest,
) -> ReleaseRun:
    """Start a release

     A person's act. Runs the release pipeline for a vessel: Prepare, Approve version, Build and test,
    Verify, Publish, Confirm, Tag and notes, Propagate. A person approves the version before anything is
    built, and whoever verifies is not whoever publishes. DryRun builds and verifies and pushes nothing.
    A vessel has one release under way.

    Args:
        body (ReleaseStartRequest):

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
    body: ReleaseStartRequest,
) -> ReleaseRun:
    """Start a release

     A person's act. Runs the release pipeline for a vessel: Prepare, Approve version, Build and test,
    Verify, Publish, Confirm, Tag and notes, Propagate. A person approves the version before anything is
    built, and whoever verifies is not whoever publishes. DryRun builds and verifies and pushes nothing.
    A vessel has one release under way.

    Args:
        body (ReleaseStartRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
