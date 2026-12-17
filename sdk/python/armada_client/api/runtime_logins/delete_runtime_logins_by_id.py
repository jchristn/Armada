from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_delete_options import RuntimeLoginDeleteOptions
from ...models.runtime_login_delete_result import RuntimeLoginDeleteResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RuntimeLoginDeleteOptions | Unset = UNSET,
    replacement_login_id: str | Unset = UNSET,
    unbind: bool | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["replacementLoginId"] = replacement_login_id

    params["unbind"] = unbind

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/runtime-logins/{id}".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginDeleteResult:
    if response.status_code == 200:
        response_200 = RuntimeLoginDeleteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RuntimeLoginDeleteOptions | Unset = UNSET,
    replacement_login_id: str | Unset = UNSET,
    unbind: bool | Unset = UNSET,
) -> RuntimeLoginDeleteResult:
    """Delete a runtime login

     Delete a login. When captains are bound, pass replacementLoginId (same runtime and host) to move
    them, or unbind=true to return them to the host default login; with neither the delete is 409
    (RuntimeLoginInUse, Data.CaptainIds). Options come from the querystring or a JSON body.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        replacement_login_id (str | Unset): Login that takes over the bound captains
        unbind (bool | Unset): true to unbind the bound captains
        body (RuntimeLoginDeleteOptions | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            replacement_login_id=replacement_login_id,
            unbind=unbind,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: RuntimeLoginDeleteOptions | Unset = UNSET,
    replacement_login_id: str | Unset = UNSET,
    unbind: bool | Unset = UNSET,
) -> RuntimeLoginDeleteResult:
    """Delete a runtime login

     Delete a login. When captains are bound, pass replacementLoginId (same runtime and host) to move
    them, or unbind=true to return them to the host default login; with neither the delete is 409
    (RuntimeLoginInUse, Data.CaptainIds). Options come from the querystring or a JSON body.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        replacement_login_id (str | Unset): Login that takes over the bound captains
        unbind (bool | Unset): true to unbind the bound captains
        body (RuntimeLoginDeleteOptions | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            replacement_login_id=replacement_login_id,
            unbind=unbind,
        ),
        _parse_response,
    )
