from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_scaffold_preview import VesselScaffoldPreview
from ...models.vessel_scaffold_request_input import VesselScaffoldRequestInput


def _get_kwargs(
    *,
    body: VesselScaffoldRequestInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/scaffold/preview",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselScaffoldPreview:
    if response.status_code == 200:
        response_200 = VesselScaffoldPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VesselScaffoldRequestInput,
) -> VesselScaffoldPreview:
    """Preview a vessel scaffold

     What scaffolding would do, without doing it: the request with its defaults, the host and the remote
    the repository would have, and the outcome (Registered, Scaffolding, Proposed or Refused) with the
    problems that refuse it.

    Args:
        body (VesselScaffoldRequestInput):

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
    body: VesselScaffoldRequestInput,
) -> VesselScaffoldPreview:
    """Preview a vessel scaffold

     What scaffolding would do, without doing it: the request with its defaults, the host and the remote
    the repository would have, and the outcome (Registered, Scaffolding, Proposed or Refused) with the
    problems that refuse it.

    Args:
        body (VesselScaffoldRequestInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
