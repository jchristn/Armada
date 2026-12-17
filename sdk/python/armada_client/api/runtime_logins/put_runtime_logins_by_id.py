from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login import RuntimeLogin
from ...models.runtime_login_request import RuntimeLoginRequest


def _get_kwargs(
    id: str,
    *,
    body: RuntimeLoginRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/runtime-logins/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLogin:
    if response.status_code == 200:
        response_200 = RuntimeLogin.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RuntimeLoginRequest,
) -> RuntimeLogin:
    """Update a runtime login

     Change a login's name, host, runtime, mode, directory, concurrency cap, notes or active flag.
    Omitted fields keep their values; an empty string clears ConfigDirectory, HarborId and Notes, and
    MaxConcurrentMissions 0 clears the cap. Changing the mode or directory resets the status to
    Unverified. Changing the runtime or host while captains are bound is 400 (RuntimeLoginMismatch);
    changes that need the login idle are 409 (RuntimeLoginBusy) while missions run.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        body (RuntimeLoginRequest):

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
    body: RuntimeLoginRequest,
) -> RuntimeLogin:
    """Update a runtime login

     Change a login's name, host, runtime, mode, directory, concurrency cap, notes or active flag.
    Omitted fields keep their values; an empty string clears ConfigDirectory, HarborId and Notes, and
    MaxConcurrentMissions 0 clears the cap. Changing the mode or directory resets the status to
    Unverified. Changing the runtime or host while captains are bound is 400 (RuntimeLoginMismatch);
    changes that need the login idle are 409 (RuntimeLoginBusy) while missions run.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        body (RuntimeLoginRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
