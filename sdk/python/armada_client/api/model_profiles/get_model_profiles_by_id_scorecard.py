from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_scorecard import ModelScorecard
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workspace_kind: str | Unset = UNSET,
    window_days: int | Unset = UNSET,
    window_missions: int | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["employee"] = employee

    params["duty"] = duty

    params["vesselId"] = vessel_id

    params["workspaceKind"] = workspace_kind

    params["windowDays"] = window_days

    params["windowMissions"] = window_missions

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-profiles/{id}/scorecard".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelScorecard:
    if response.status_code == 200:
        response_200 = ModelScorecard.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workspace_kind: str | Unset = UNSET,
    window_days: int | Unset = UNSET,
    window_missions: int | Unset = UNSET,
) -> ModelScorecard:
    """Get a model scorecard

     The read-only scorecard of one (model profile, employee), optionally one vessel, computed from stage
    outcomes, token usage and timing over a rolling window: the last windowDays days or the last
    windowMissions missions, whichever is smaller (default 30 days, 50 missions). Every rate is a count
    with its denominator plus a 95% Wilson score interval: first-pass success, accepted results, stage-
    check status counts (skipped by reason), Judge verdicts on this profile's work, protocol repairs and
    repairs that ran out, tool failures, resumes in place and stalls, tier-ups away and what followed,
    suspected causes (Unknown and Mixed as their own buckets), and tokens and wall time per accepted
    result summed over every attempt that led to it. Metrics Armada does not record are returned with
    available false and the reason. Revisions are separate groups unless marked compatible. Exclusions
    lists every attribution rule and how many items it removed (evaluation and battery missions,
    NotTheModel, Infra, OperatorAction, runtime environment, unsettled, other stages, Judge verdicts on
    other captains' work). Nothing changes routing or captains. 400 when employee is missing or a window
    value is out of range; 404 when the profile does not exist or belongs to another tenant.

    Args:
        id (str): Model profile ID (mdl_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        vessel_id (str | Unset): Only stages on this vessel
        workspace_kind (str | Unset): Only stages that worked in a Dock, a Scratch workspace or
            None
        window_days (int | Unset): Window length in days (1-365, default 30)
        window_missions (int | Unset): Window length in missions (1-500, default 50)

    """

    return client.call(
        _get_kwargs(
            id=id,
            employee=employee,
            duty=duty,
            vessel_id=vessel_id,
            workspace_kind=workspace_kind,
            window_days=window_days,
            window_missions=window_missions,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    employee: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    workspace_kind: str | Unset = UNSET,
    window_days: int | Unset = UNSET,
    window_missions: int | Unset = UNSET,
) -> ModelScorecard:
    """Get a model scorecard

     The read-only scorecard of one (model profile, employee), optionally one vessel, computed from stage
    outcomes, token usage and timing over a rolling window: the last windowDays days or the last
    windowMissions missions, whichever is smaller (default 30 days, 50 missions). Every rate is a count
    with its denominator plus a 95% Wilson score interval: first-pass success, accepted results, stage-
    check status counts (skipped by reason), Judge verdicts on this profile's work, protocol repairs and
    repairs that ran out, tool failures, resumes in place and stalls, tier-ups away and what followed,
    suspected causes (Unknown and Mixed as their own buckets), and tokens and wall time per accepted
    result summed over every attempt that led to it. Metrics Armada does not record are returned with
    available false and the reason. Revisions are separate groups unless marked compatible. Exclusions
    lists every attribution rule and how many items it removed (evaluation and battery missions,
    NotTheModel, Infra, OperatorAction, runtime environment, unsettled, other stages, Judge verdicts on
    other captains' work). Nothing changes routing or captains. 400 when employee is missing or a window
    value is out of range; 404 when the profile does not exist or belongs to another tenant.

    Args:
        id (str): Model profile ID (mdl_ prefix)
        employee (str | Unset): Employee ID or name
        duty (str | Unset): Duty, for example Build or Judge
        vessel_id (str | Unset): Only stages on this vessel
        workspace_kind (str | Unset): Only stages that worked in a Dock, a Scratch workspace or
            None
        window_days (int | Unset): Window length in days (1-365, default 30)
        window_missions (int | Unset): Window length in missions (1-500, default 50)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            employee=employee,
            duty=duty,
            vessel_id=vessel_id,
            workspace_kind=workspace_kind,
            window_days=window_days,
            window_missions=window_missions,
        ),
        _parse_response,
    )
