from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.retune_trial import RetuneTrial
from ...models.trial_stop_request import TrialStopRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: TrialStopRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/trials/{id}/stop".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RetuneTrial:
    if response.status_code == 200:
        response_200 = RetuneTrial.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: TrialStopRequest | Unset = UNSET,
) -> RetuneTrial:
    """Stop a trial

     Stops a running trial or shadow run early: its revision is rolled back and the revision in use
    stays. A person, or a manager above the employee.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (TrialStopRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: TrialStopRequest | Unset = UNSET,
) -> RetuneTrial:
    """Stop a trial

     Stops a running trial or shadow run early: its revision is rolled back and the revision in use
    stays. A person, or a manager above the employee.

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        body (TrialStopRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
