from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.evaluation_set_approval import EvaluationSetApproval
from ...models.evaluation_set_approval_request import EvaluationSetApprovalRequest
from ...types import UNSET, Unset


def _get_kwargs(
    pack_id: str,
    *,
    body: EvaluationSetApprovalRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/evaluation-sets/{pack_id}".format(
            pack_id=quote(str(pack_id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EvaluationSetApproval:
    if response.status_code == 200:
        response_200 = EvaluationSetApproval.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    pack_id: str,
    *,
    client: ArmadaClient,
    body: EvaluationSetApprovalRequest | Unset = UNSET,
) -> EvaluationSetApproval:
    """Approve an evaluation set

     Approves a battery pack to judge retunes. Name the employee that wrote it, if one did: it is never
    evaluated on it. A signed-in person's act (PersonOnly).

    Args:
        pack_id (str): Battery pack id
        body (EvaluationSetApprovalRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            pack_id=pack_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    pack_id: str,
    *,
    client: ArmadaClient,
    body: EvaluationSetApprovalRequest | Unset = UNSET,
) -> EvaluationSetApproval:
    """Approve an evaluation set

     Approves a battery pack to judge retunes. Name the employee that wrote it, if one did: it is never
    evaluated on it. A signed-in person's act (PersonOnly).

    Args:
        pack_id (str): Battery pack id
        body (EvaluationSetApprovalRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            pack_id=pack_id,
            body=body,
        ),
        _parse_response,
    )
