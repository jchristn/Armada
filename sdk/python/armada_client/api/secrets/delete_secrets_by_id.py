from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.success_result import SuccessResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/secrets/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> SuccessResult:
    if response.status_code == 200:
        response_200 = SuccessResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Delete a secret

     Tenant admins. Deletes the secret, its value and every reveal scope that names it. The record of its
    reveals stays. The key of a model endpoint and the GitHub token of a vessel are removed there (409).
    The value a Harbor holds is deleted on that computer when it is next connected. Refused through the
    remote-access Proxy.

    Args:
        id (str): Secret ID (sec_ prefix) or name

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
) -> SuccessResult:
    """Delete a secret

     Tenant admins. Deletes the secret, its value and every reveal scope that names it. The record of its
    reveals stays. The key of a model endpoint and the GitHub token of a vessel are removed there (409).
    The value a Harbor holds is deleted on that computer when it is next connected. Refused through the
    remote-access Proxy.

    Args:
        id (str): Secret ID (sec_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
