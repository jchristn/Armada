from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.battery_run import BatteryRun
from ...models.battery_run_request import BatteryRunRequest


def _get_kwargs(
    *,
    body: BatteryRunRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/runs",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BatteryRun:
    if response.status_code == 201:
        response_201 = BatteryRun.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BatteryRunRequest,
) -> BatteryRun:
    """Run the fixture battery

     Runs the named packs against a captain: before each task the fixture is reset, then the task is
    dispatched as a mission on the pack's fixture vessel under the built-in ModelEvaluation pipeline
    (pinned to the captain, landing mode None) and graded per its manifest. Returns the queued run at
    once; poll GET /api/v1/battery/runs/{id}. runCount defaults to 3 (1-10). With Pipeline (a pipeline
    name) and CaptainOverrides (a captain per employee, applied strictly), only Worker tasks run, each
    as a voyage through every stage of that pipeline graded on the final branch, which measures a mixed
    pipeline of models. A task whose toolchain the Harbor lacks is CouldNotRun, never Failed; rubric-
    graded tasks are PendingEvaluation with the raw output stored. The seed, sampling settings, battery
    version and configuration revision are recorded; battery missions never count in production stage
    outcomes. Global admins and tenant admins of the captain's tenant only (403 otherwise). 400 for no
    packs, an unknown or malformed pack, or a missing fixture vessel without createFixtureVessel.

    Args:
        body (BatteryRunRequest):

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
    body: BatteryRunRequest,
) -> BatteryRun:
    """Run the fixture battery

     Runs the named packs against a captain: before each task the fixture is reset, then the task is
    dispatched as a mission on the pack's fixture vessel under the built-in ModelEvaluation pipeline
    (pinned to the captain, landing mode None) and graded per its manifest. Returns the queued run at
    once; poll GET /api/v1/battery/runs/{id}. runCount defaults to 3 (1-10). With Pipeline (a pipeline
    name) and CaptainOverrides (a captain per employee, applied strictly), only Worker tasks run, each
    as a voyage through every stage of that pipeline graded on the final branch, which measures a mixed
    pipeline of models. A task whose toolchain the Harbor lacks is CouldNotRun, never Failed; rubric-
    graded tasks are PendingEvaluation with the raw output stored. The seed, sampling settings, battery
    version and configuration revision are recorded; battery missions never count in production stage
    outcomes. Global admins and tenant admins of the captain's tenant only (403 otherwise). 400 for no
    packs, an unknown or malformed pack, or a missing fixture vessel without createFixtureVessel.

    Args:
        body (BatteryRunRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
