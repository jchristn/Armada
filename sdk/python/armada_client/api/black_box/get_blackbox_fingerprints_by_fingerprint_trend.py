from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_fingerprint_trend import BlackBoxFingerprintTrend


def _get_kwargs(
    fingerprint: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/fingerprints/{fingerprint}/trend".format(
            fingerprint=quote(str(fingerprint), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxFingerprintTrend:
    if response.status_code == 200:
        response_200 = BlackBoxFingerprintTrend.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    fingerprint: str,
    *,
    client: ArmadaClient,
) -> BlackBoxFingerprintTrend:
    """Get the trend of a black box failure mode

     Occurrences of one fingerprint per Armada version (ordered by first sighting, each with open and
    ArmadaFixed counts; at most 1000 entries and 100 versions), scoped to what the caller can see, so a
    maintainer can tell whether a release fixed it.

    Args:
        fingerprint (str): Failure fingerprint

    """

    return client.call(
        _get_kwargs(
            fingerprint=fingerprint,
        ),
        _parse_response,
    )


async def asyncio(
    fingerprint: str,
    *,
    client: ArmadaClient,
) -> BlackBoxFingerprintTrend:
    """Get the trend of a black box failure mode

     Occurrences of one fingerprint per Armada version (ordered by first sighting, each with open and
    ArmadaFixed counts; at most 1000 entries and 100 versions), scoped to what the caller can see, so a
    maintainer can tell whether a release fixed it.

    Args:
        fingerprint (str): Failure fingerprint

    """

    return await client.call_async(
        _get_kwargs(
            fingerprint=fingerprint,
        ),
        _parse_response,
    )
