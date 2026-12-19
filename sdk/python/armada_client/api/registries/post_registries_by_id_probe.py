from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.registry_probe_request import RegistryProbeRequest
from ...models.registry_probe_result import RegistryProbeResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RegistryProbeRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/registries/{id}/probe".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RegistryProbeResult:
    if response.status_code == 200:
        response_200 = RegistryProbeResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RegistryProbeRequest | Unset = UNSET,
) -> RegistryProbeResult:
    """Ask a registry about a version

     Asks the registry whether it holds a version of a package and with which digest. Without a package
    it asks about the first one, which shows whether the registry answers and takes the key. Absent
    means free only where a deleted version can be published again. Pushes nothing.

    Args:
        id (str): Registry ID (reg_ prefix)
        body (RegistryProbeRequest | Unset):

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
    body: RegistryProbeRequest | Unset = UNSET,
) -> RegistryProbeResult:
    """Ask a registry about a version

     Asks the registry whether it holds a version of a package and with which digest. Without a package
    it asks about the first one, which shows whether the registry answers and takes the key. Absent
    means free only where a deleted version can be published again. Pushes nothing.

    Args:
        id (str): Registry ID (reg_ prefix)
        body (RegistryProbeRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
