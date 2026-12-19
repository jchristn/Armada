from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_link_code_result import ChatLinkCodeResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/chat/connections/{id}/link-code".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatLinkCodeResult:
    if response.status_code == 200:
        response_200 = ChatLinkCodeResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ChatLinkCodeResult:
    """Link your chat account

     A signed-in person's act. Answers a code that works once and for ten minutes. Sent to the app in a
    direct message, it links that chat account to the caller; from then on what the account writes
    counts as theirs. A new code replaces an older one.

    Args:
        id (str): Connection ID (chc_ prefix)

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
) -> ChatLinkCodeResult:
    """Link your chat account

     A signed-in person's act. Answers a code that works once and for ten minutes. Sent to the app in a
    direct message, it links that chat account to the caller; from then on what the account writes
    counts as theirs. A new code replaces an older one.

    Args:
        id (str): Connection ID (chc_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
