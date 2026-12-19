from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.master_key_change import MasterKeyChange


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vault/rotate-key",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MasterKeyChange:
    if response.status_code == 200:
        response_200 = MasterKeyChange.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> MasterKeyChange:
    """Change the master key

     Makes a new master key, encrypts every stored secret and token again under it, and then discards the
    old key. The Admiral keeps working meanwhile, and an interrupted change is finished at the next
    start. A global admin's act from an elevated session. A database backup taken before needs the old
    key: back up again afterwards. Answers 409 when the key is mounted read-only. Refused through the
    remote-access Proxy.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> MasterKeyChange:
    """Change the master key

     Makes a new master key, encrypts every stored secret and token again under it, and then discards the
    old key. The Admiral keeps working meanwhile, and an interrupted change is finished at the next
    start. A global admin's act from an elevated session. A database backup taken before needs the old
    key: back up again afterwards. Answers 409 when the key is mounted read-only. Refused through the
    remote-access Proxy.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
