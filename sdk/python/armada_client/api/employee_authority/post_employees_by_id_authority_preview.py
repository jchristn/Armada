from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.authority_preview import AuthorityPreview
from ...models.authority_preview_request import AuthorityPreviewRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: AuthorityPreviewRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/authority/preview".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AuthorityPreview:
    if response.status_code == 200:
        response_200 = AuthorityPreview.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: AuthorityPreviewRequest | Unset = UNSET,
) -> AuthorityPreview:
    """Preview an employee's authority

     Says in plain words, for each authority kind, whether the employee may do it without asking. Drafts
    are judged as if they were granted. Tool, with Arguments as JSON text, judges one call and answers
    Allowed, NeedsApproval with the approvers, or Refused. Changes nothing.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (AuthorityPreviewRequest | Unset):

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
    body: AuthorityPreviewRequest | Unset = UNSET,
) -> AuthorityPreview:
    """Preview an employee's authority

     Says in plain words, for each authority kind, whether the employee may do it without asking. Drafts
    are judged as if they were granted. Tool, with Arguments as JSON text, judges one call and answers
    Allowed, NeedsApproval with the approvers, or Refused. Changes nothing.

    Args:
        id (str): Employee ID (emp_ prefix)
        body (AuthorityPreviewRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
