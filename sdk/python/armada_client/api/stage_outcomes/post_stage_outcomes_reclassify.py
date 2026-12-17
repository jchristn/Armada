from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.stage_outcome_query import StageOutcomeQuery
from ...models.stage_outcome_reclassify_result import StageOutcomeReclassifyResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: StageOutcomeQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/stage-outcomes/reclassify",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> StageOutcomeReclassifyResult:
    if response.status_code == 200:
        response_200 = StageOutcomeReclassifyResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: StageOutcomeQuery | Unset = UNSET,
) -> StageOutcomeReclassifyResult:
    """Re-apply the failure-cause rules

     Re-applies the enabled failure-cause rules to every stage outcome matching the filter (paging is
    ignored), so a new or edited rule takes effect on past attempts. Outcomes classified by hand are
    left alone and counted as skippedManual. Global admins (any tenant, or every tenant with no
    tenantId) and tenant admins (their own tenant) only; 403 otherwise.

    Args:
        body (StageOutcomeQuery | Unset):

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
    body: StageOutcomeQuery | Unset = UNSET,
) -> StageOutcomeReclassifyResult:
    """Re-apply the failure-cause rules

     Re-applies the enabled failure-cause rules to every stage outcome matching the filter (paging is
    ignored), so a new or edited rule takes effect on past attempts. Outcomes classified by hand are
    left alone and counted as skippedManual. Global admins (any tenant, or every tenant with no
    tenantId) and tenant admins (their own tenant) only; 403 otherwise.

    Args:
        body (StageOutcomeQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
