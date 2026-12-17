from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_profile_compatibility_request import ModelProfileCompatibilityRequest
from ...models.model_profile_revision import ModelProfileRevision


def _get_kwargs(
    id: str,
    revision_id: str,
    *,
    body: ModelProfileCompatibilityRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/model-profiles/{id}/revisions/{revision_id}/compatible-with".format(
            id=quote(str(id), safe=""),
            revision_id=quote(str(revision_id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelProfileRevision:
    if response.status_code == 200:
        response_200 = ModelProfileRevision.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    revision_id: str,
    *,
    client: ArmadaClient,
    body: ModelProfileCompatibilityRequest,
) -> ModelProfileRevision:
    """Mark model profile revisions compatible

     Replaces the set of revisions marked compatible with this revision (symmetric: each listed revision
    is marked compatible with it too), so their results may be pooled. An empty list removes every mark.
    Every listed revision must exist in the same tenant (400 otherwise). The revisions themselves are
    never edited. Global admins and tenant admins of the profile's tenant only (403 otherwise).

    Args:
        id (str): Model profile ID (mdl_ prefix)
        revision_id (str): Revision ID of that profile (mdv_ prefix)
        body (ModelProfileCompatibilityRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            revision_id=revision_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    revision_id: str,
    *,
    client: ArmadaClient,
    body: ModelProfileCompatibilityRequest,
) -> ModelProfileRevision:
    """Mark model profile revisions compatible

     Replaces the set of revisions marked compatible with this revision (symmetric: each listed revision
    is marked compatible with it too), so their results may be pooled. An empty list removes every mark.
    Every listed revision must exist in the same tenant (400 otherwise). The revisions themselves are
    never edited. Global admins and tenant admins of the profile's tenant only (403 otherwise).

    Args:
        id (str): Model profile ID (mdl_ prefix)
        revision_id (str): Revision ID of that profile (mdv_ prefix)
        body (ModelProfileCompatibilityRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            revision_id=revision_id,
            body=body,
        ),
        _parse_response,
    )
