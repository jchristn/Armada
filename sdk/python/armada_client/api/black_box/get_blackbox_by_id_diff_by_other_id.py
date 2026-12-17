from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_attempt_diff import BlackBoxAttemptDiff


def _get_kwargs(
    id: str,
    other_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/{id}/diff/{other_id}".format(
            id=quote(str(id), safe=""),
            other_id=quote(str(other_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxAttemptDiff:
    if response.status_code == 200:
        response_200 = BlackBoxAttemptDiff.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    other_id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxAttemptDiff:
    """Diff two black box entries

     What changed between two entries (two attempts of one mission, or any two the caller can see):
    captain, runtime, model, employee, status, phase and step, Armada version, failure kind and
    fingerprint, base commit and target tips, every effective configuration value, and the files each
    mission changed (first 200 per side, with counts). At most 100 differences.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        other_id (str): Other black box entry ID (bbx_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            other_id=other_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    other_id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxAttemptDiff:
    """Diff two black box entries

     What changed between two entries (two attempts of one mission, or any two the caller can see):
    captain, runtime, model, employee, status, phase and step, Armada version, failure kind and
    fingerprint, base commit and target tips, every effective configuration value, and the files each
    mission changed (first 200 per side, with counts). At most 100 differences.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        other_id (str): Other black box entry ID (bbx_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            other_id=other_id,
        ),
        _parse_response,
    )
