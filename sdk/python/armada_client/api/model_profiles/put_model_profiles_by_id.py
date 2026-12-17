from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_profile import ModelProfile
from ...models.model_profile_update_request import ModelProfileUpdateRequest


def _get_kwargs(
    id: str,
    *,
    body: ModelProfileUpdateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/model-profiles/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelProfile:
    if response.status_code == 200:
        response_200 = ModelProfile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ModelProfileUpdateRequest,
) -> ModelProfile:
    """Update a model profile

     Updates the mutable parts of a profile: Capabilities, Rendering (explicit overrides; null values
    mean no override), Recovery (per-model recovery policy: MaxResumes 0-10, UnclassifiedResumes 0-3,
    TransientGraceMinutes 0-120, JudgeReworkRounds 1-5 which can raise but never lower the global value,
    OutputRepairAttempts 0-3, TierUpAfterResumes 0-10 which hands a task failure to the employee tier-up
    ladder after that many resumes; null values use the global setting) and Notes. A section the body
    omits keeps its value; a section it carries replaces it whole; an empty Notes clears the notes. The
    identity and the revisions never change. Global admins and tenant admins of the profile's tenant
    only (403 otherwise).

    Args:
        id (str): Model profile ID (mdl_ prefix)
        body (ModelProfileUpdateRequest):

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
    body: ModelProfileUpdateRequest,
) -> ModelProfile:
    """Update a model profile

     Updates the mutable parts of a profile: Capabilities, Rendering (explicit overrides; null values
    mean no override), Recovery (per-model recovery policy: MaxResumes 0-10, UnclassifiedResumes 0-3,
    TransientGraceMinutes 0-120, JudgeReworkRounds 1-5 which can raise but never lower the global value,
    OutputRepairAttempts 0-3, TierUpAfterResumes 0-10 which hands a task failure to the employee tier-up
    ladder after that many resumes; null values use the global setting) and Notes. A section the body
    omits keeps its value; a section it carries replaces it whole; an empty Notes clears the notes. The
    identity and the revisions never change. Global admins and tenant admins of the profile's tenant
    only (403 otherwise).

    Args:
        id (str): Model profile ID (mdl_ prefix)
        body (ModelProfileUpdateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
