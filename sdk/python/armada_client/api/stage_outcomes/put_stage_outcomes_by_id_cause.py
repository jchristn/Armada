from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.stage_outcome import StageOutcome
from ...models.stage_outcome_classify_request import StageOutcomeClassifyRequest


def _get_kwargs(
    id: str,
    *,
    body: StageOutcomeClassifyRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/stage-outcomes/{id}/cause".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> StageOutcome:
    if response.status_code == 200:
        response_200 = StageOutcome.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: StageOutcomeClassifyRequest,
) -> StageOutcome:
    """Classify a stage outcome by hand

     Sets the suspected cause by hand (causeSource Manual, classifiedByUserId the caller); rules never
    overwrite a manual cause. A null cause clears the manual cause and re-applies the rules. 400 for
    cause None; 404 when the outcome does not exist or belongs to another tenant.

    Args:
        id (str): Outcome ID (sto_ prefix)
        body (StageOutcomeClassifyRequest):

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
    body: StageOutcomeClassifyRequest,
) -> StageOutcome:
    """Classify a stage outcome by hand

     Sets the suspected cause by hand (causeSource Manual, classifiedByUserId the caller); rules never
    overwrite a manual cause. A null cause clears the manual cause and re-applies the rules. 400 for
    cause None; 404 when the outcome does not exist or belongs to another tenant.

    Args:
        id (str): Outcome ID (sto_ prefix)
        body (StageOutcomeClassifyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
