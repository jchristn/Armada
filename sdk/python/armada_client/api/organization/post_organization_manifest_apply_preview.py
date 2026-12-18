from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.manifest_apply_request import ManifestApplyRequest
from ...models.manifest_plan import ManifestPlan


def _get_kwargs(
    *,
    body: ManifestApplyRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/organization/manifest/apply/preview",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ManifestPlan:
    if response.status_code == 200:
        response_200 = ManifestPlan.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ManifestApplyRequest,
) -> ManifestPlan:
    """Preview a manifest apply

     Says what applying the manifest would do: each create, change, move, retire, template and grant with
    its line, and the setup checklist. A manifest that does not validate comes back with Valid false and
    each error with its line. Writes nothing.

    Args:
        body (ManifestApplyRequest):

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
    body: ManifestApplyRequest,
) -> ManifestPlan:
    """Preview a manifest apply

     Says what applying the manifest would do: each create, change, move, retire, template and grant with
    its line, and the setup checklist. A manifest that does not validate comes back with Valid false and
    each error with its line. Writes nothing.

    Args:
        body (ManifestApplyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
