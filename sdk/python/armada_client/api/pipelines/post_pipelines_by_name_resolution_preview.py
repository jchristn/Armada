from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.stage_resolution_preview import StageResolutionPreview
from ...models.stage_resolution_preview_request import StageResolutionPreviewRequest
from ...types import UNSET, Unset


def _get_kwargs(
    name: str,
    *,
    body: StageResolutionPreviewRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/pipelines/{name}/resolution/preview".format(
            name=quote(str(name), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> StageResolutionPreview:
    if response.status_code == 200:
        response_200 = StageResolutionPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
    body: StageResolutionPreviewRequest | Unset = UNSET,
) -> StageResolutionPreview:
    """Preview who does each stage of a pipeline

     Says who would do each stage if the pipeline were dispatched now, and why: the employee assigned,
    the one the stage names, the nearest employee with the duty below the employee that dispatches (by
    levels, then track record, then open work), a shared employee with the duty, or the built-in one.
    Writes nothing.

    Args:
        name (str): Pipeline name or id
        body (StageResolutionPreviewRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            name=name,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    name: str,
    *,
    client: ArmadaClient,
    body: StageResolutionPreviewRequest | Unset = UNSET,
) -> StageResolutionPreview:
    """Preview who does each stage of a pipeline

     Says who would do each stage if the pipeline were dispatched now, and why: the employee assigned,
    the one the stage names, the nearest employee with the duty below the employee that dispatches (by
    levels, then track record, then open work), a shared employee with the duty, or the built-in one.
    Writes nothing.

    Args:
        name (str): Pipeline name or id
        body (StageResolutionPreviewRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
            body=body,
        ),
        _parse_response,
    )
