from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_bundle_request import BlackBoxBundleRequest
from ...models.black_box_bundle_result import BlackBoxBundleResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxBundleRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/bundle",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxBundleResult:
    if response.status_code == 200:
        response_200 = BlackBoxBundleResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxBundleRequest | Unset = UNSET,
) -> BlackBoxBundleResult:
    """Build a maintainer bundle

     Up to max (1 to 50, default 50) of the newest matching entries, grouped by fingerprint, rendered as
    one Markdown document with the brief of each failure mode (format Markdown, the default) or as JSON
    entry summaries (format Json). redactHosts strips absolute paths, host names and user names for
    sharing outside the installation. Content is capped at 1 MB (Truncated true when cut).

    Args:
        body (BlackBoxBundleRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: BlackBoxBundleRequest | Unset = UNSET,
) -> BlackBoxBundleResult:
    """Build a maintainer bundle

     Up to max (1 to 50, default 50) of the newest matching entries, grouped by fingerprint, rendered as
    one Markdown document with the brief of each failure mode (format Markdown, the default) or as JSON
    entry summaries (format Json). redactHosts strips absolute paths, host names and user names for
    sharing outside the installation. Content is capped at 1 MB (Truncated true when cut).

    Args:
        body (BlackBoxBundleRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
