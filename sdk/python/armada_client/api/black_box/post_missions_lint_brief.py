from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.brief_lint_request import BriefLintRequest
from ...models.brief_lint_result import BriefLintResult


def _get_kwargs(
    *,
    body: BriefLintRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/missions/lint-brief",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BriefLintResult:
    if response.status_code == 200:
        response_200 = BriefLintResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BriefLintRequest,
) -> BriefLintResult:
    """Lint a mission brief

     Flags a brief that describes a dependency ("after mission 2 lands", "depends on", "mission N")
    without dependsOnMissionId (BRIEF-DEP-001), a verification-only brief likely to fail as NoOp (BRIEF-
    NOOP-001), a path whose top-level directory the vessel does not have (BRIEF-PATH-001, only when
    vesselId is given and the vessel's tracked files can be read) and a host or parent-relative path
    (BRIEF-PATH-002). At most 50 findings. Findings are warnings: dispatch runs the same lint and never
    refuses a brief because of it.

    Args:
        body (BriefLintRequest):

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
    body: BriefLintRequest,
) -> BriefLintResult:
    """Lint a mission brief

     Flags a brief that describes a dependency ("after mission 2 lands", "depends on", "mission N")
    without dependsOnMissionId (BRIEF-DEP-001), a verification-only brief likely to fail as NoOp (BRIEF-
    NOOP-001), a path whose top-level directory the vessel does not have (BRIEF-PATH-001, only when
    vesselId is given and the vessel's tracked files can be read) and a host or parent-relative path
    (BRIEF-PATH-002). At most 50 findings. Findings are warnings: dispatch runs the same lint and never
    refuses a brief because of it.

    Args:
        body (BriefLintRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
