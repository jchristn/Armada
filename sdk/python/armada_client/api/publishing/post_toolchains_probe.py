from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_host_toolchain import EnumerationResultOfHostToolchain


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/toolchains/probe",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfHostToolchain:
    if response.status_code == 200:
        response_200 = EnumerationResultOfHostToolchain.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> EnumerationResultOfHostToolchain:
    """Probe toolchains

     Tenant admins. Asks every connected host for the versions of its tools now, and returns the first
    page of what they said. The hosts are asked by themselves every six hours.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> EnumerationResultOfHostToolchain:
    """Probe toolchains

     Tenant admins. Asks every connected host for the versions of its tools now, and returns the first
    page of what they said. The hosts are asked by themselves every six hours.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
