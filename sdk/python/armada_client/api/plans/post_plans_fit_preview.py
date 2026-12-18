from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.plan_fit_preview_request import PlanFitPreviewRequest
from ...models.plan_fit_report import PlanFitReport


def _get_kwargs(
    *,
    body: PlanFitPreviewRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/plans/fit/preview",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PlanFitReport:
    if response.status_code == 200:
        response_200 = PlanFitReport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PlanFitPreviewRequest,
) -> PlanFitReport:
    """Check whether a draft plan fits

     Runs the plan validator and the fit check on a draft plan (contract v5) and changes nothing. Each
    slice answers Fits, TooLarge, NoCandidate or Unknown (no estimate, or nothing to compare it with,
    which is allowed), with its effective limit and the captains that could run it. Findings name the
    slice and the field. Fits is false when a slice is TooLarge or NoCandidate, or anything does not
    validate.

    Args:
        body (PlanFitPreviewRequest):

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
    body: PlanFitPreviewRequest,
) -> PlanFitReport:
    """Check whether a draft plan fits

     Runs the plan validator and the fit check on a draft plan (contract v5) and changes nothing. Each
    slice answers Fits, TooLarge, NoCandidate or Unknown (no estimate, or nothing to compare it with,
    which is allowed), with its effective limit and the captains that could run it. Findings name the
    slice and the field. Fits is false when a slice is TooLarge or NoCandidate, or anything does not
    validate.

    Args:
        body (PlanFitPreviewRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
