from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_usage_snapshot_view import EnumerationResultOfUsageSnapshotView
from ...models.usage_capture_args import UsageCaptureArgs
from ...models.usage_capture_receipt import UsageCaptureReceipt
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: UsageCaptureArgs | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/usage/capture".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfUsageSnapshotView | UsageCaptureReceipt:
    if response.status_code == 200:
        response_200 = EnumerationResultOfUsageSnapshotView.from_dict(response.json())

        return response_200

    if response.status_code == 202:
        response_202 = UsageCaptureReceipt.from_dict(response.json())

        return response_202

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: UsageCaptureArgs | Unset = UNSET,
) -> EnumerationResultOfUsageSnapshotView | UsageCaptureReceipt:
    """Capture captain account usage

    Args:
        id (str): Captain identifier
        body (UsageCaptureArgs | Unset):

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
    body: UsageCaptureArgs | Unset = UNSET,
) -> EnumerationResultOfUsageSnapshotView | UsageCaptureReceipt:
    """Capture captain account usage

    Args:
        id (str): Captain identifier
        body (UsageCaptureArgs | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
