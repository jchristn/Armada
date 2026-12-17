from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_api_key_request import RuntimeLoginApiKeyRequest
from ...models.runtime_login_api_key_result import RuntimeLoginApiKeyResult


def _get_kwargs(
    id: str,
    *,
    body: RuntimeLoginApiKeyRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/runtime-logins/{id}/api-key".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginApiKeyResult:
    if response.status_code == 200:
        response_200 = RuntimeLoginApiKeyResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RuntimeLoginApiKeyRequest,
) -> RuntimeLoginApiKeyResult:
    """Set a runtime login's API key

     Write-only. Send the key once in apiKey; it is written on the login's host with owner-only access
    and never stored by the Admiral, returned, logged or kept in request history. The response carries
    only HasApiKey and the four-character preview. The login's mode must be ApiKey; 409
    (RuntimeLoginBusy) while missions run on it; 503 when no host can store the key.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        body (RuntimeLoginApiKeyRequest):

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
    body: RuntimeLoginApiKeyRequest,
) -> RuntimeLoginApiKeyResult:
    """Set a runtime login's API key

     Write-only. Send the key once in apiKey; it is written on the login's host with owner-only access
    and never stored by the Admiral, returned, logged or kept in request history. The response carries
    only HasApiKey and the four-character preview. The login's mode must be ApiKey; 409
    (RuntimeLoginBusy) while missions run on it; 503 when no host can store the key.

    Args:
        id (str): Runtime login ID (rlg_ prefix)
        body (RuntimeLoginApiKeyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
