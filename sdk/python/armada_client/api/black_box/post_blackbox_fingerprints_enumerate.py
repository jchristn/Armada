from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_fingerprint_enumerate_request import BlackBoxFingerprintEnumerateRequest
from ...models.enumeration_result_of_black_box_fingerprint_summary import EnumerationResultOfBlackBoxFingerprintSummary
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxFingerprintEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/fingerprints/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxFingerprintSummary:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxFingerprintSummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxFingerprintEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxFingerprintSummary:
    """Enumerate black box fingerprints

     One page of failure modes (entries grouped by fingerprint) with count, open count, first and last
    seen, the newest entry and its phase, step and kind. Filters: vesselId, resolution, createdAfter,
    createdBefore.

    Args:
        body (BlackBoxFingerprintEnumerateRequest | Unset):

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
    body: BlackBoxFingerprintEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxFingerprintSummary:
    """Enumerate black box fingerprints

     One page of failure modes (entries grouped by fingerprint) with count, open count, first and last
    seen, the newest entry and its phase, step and kind. Filters: vesselId, resolution, createdAfter,
    createdBefore.

    Args:
        body (BlackBoxFingerprintEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
