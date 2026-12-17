from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.landing_preview_result import LandingPreviewResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    source_branch: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["sourceBranch"] = source_branch

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/vessels/{id}/landing-preview".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> LandingPreviewResult:
    if response.status_code == 200:
        response_200 = LandingPreviewResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    source_branch: str | Unset = UNSET,
) -> LandingPreviewResult:
    """Preview landing readiness

     Predicts how Armada would land a branch for this vessel, including branch policy, check
    requirements, and likely blockers.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        source_branch (str | Unset): Optional branch name to preview

    """

    return client.call(
        _get_kwargs(
            id=id,
            source_branch=source_branch,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    source_branch: str | Unset = UNSET,
) -> LandingPreviewResult:
    """Preview landing readiness

     Predicts how Armada would land a branch for this vessel, including branch policy, check
    requirements, and likely blockers.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        source_branch (str | Unset): Optional branch name to preview

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            source_branch=source_branch,
        ),
        _parse_response,
    )
