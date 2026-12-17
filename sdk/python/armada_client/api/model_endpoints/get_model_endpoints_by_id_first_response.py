from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.first_response_observation import FirstResponseObservation


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-endpoints/{id}/first-response".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> FirstResponseObservation:
    if response.status_code == 200:
        response_200 = FirstResponseObservation.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> FirstResponseObservation:
    """Observed first-response time of a model endpoint

     Returns the observed time to first response (p50, p95, max) over the endpoint's most recent stage
    attempts (FirstResponseObservationWindow, default 50). Display only: shown next to first-response
    timeout fields; nothing changes a setting automatically.

    Args:
        id (str): Model endpoint ID (mep_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> FirstResponseObservation:
    """Observed first-response time of a model endpoint

     Returns the observed time to first response (p50, p95, max) over the endpoint's most recent stage
    attempts (FirstResponseObservationWindow, default 50). Display only: shown next to first-response
    timeout fields; nothing changes a setting automatically.

    Args:
        id (str): Model endpoint ID (mep_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
