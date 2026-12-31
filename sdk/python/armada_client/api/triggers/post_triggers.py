from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.trigger_write_request import TriggerWriteRequest
from ...models.trigger_write_result import TriggerWriteResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: TriggerWriteRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/triggers",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | TriggerWriteResult:
    if response.status_code == 201:
        response_201 = TriggerWriteResult.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TriggerWriteRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TriggerWriteResult:
    """Create a trigger

     A person's act: an employee asks through a proposal. Kind is Webhook (any sender that signs
    X-Armada-Signature), Event (Armada events by EventTypes, for example mission.failed or pool.*) or
    GitHub (X-Hub-Signature-256; issues, pull_request, issue_comment, release and workflow_run) or Chat
    (the messages of a channel linked as an Office: ChatLinkId, and ChatSender for one sender, a usr_ id
    or an account id at the service; it takes what the link allows, and outsiders only with the link's
    OutsidersMayWake). TargetKind is StandingOrder, Employee, Pipeline (VesselId, and Pipeline or,
    instead of it, WorkEmployee or WorkDuty for who does the work) or IntakeRule (IntakeAction
    CreateObjective, FileMessage or WakeEmployee; LabelMappings set an objective's Kind and Priority). A
    Chat trigger names no EventTypes and no Pipeline; for the link's own employee it wakes in place of
    the listening wake for that message. AuthorityKinds names the part of the employee's authority what
    it starts may use; each must be one the employee holds (AuthorityNotHeld). A Webhook or GitHub
    trigger answers with SigningSecret, shown this once and kept in the vault. Tenant admins; the
    tenant's MaxTriggers entitlement applies in hosted mode.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TriggerWriteRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: TriggerWriteRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TriggerWriteResult:
    """Create a trigger

     A person's act: an employee asks through a proposal. Kind is Webhook (any sender that signs
    X-Armada-Signature), Event (Armada events by EventTypes, for example mission.failed or pool.*) or
    GitHub (X-Hub-Signature-256; issues, pull_request, issue_comment, release and workflow_run) or Chat
    (the messages of a channel linked as an Office: ChatLinkId, and ChatSender for one sender, a usr_ id
    or an account id at the service; it takes what the link allows, and outsiders only with the link's
    OutsidersMayWake). TargetKind is StandingOrder, Employee, Pipeline (VesselId, and Pipeline or,
    instead of it, WorkEmployee or WorkDuty for who does the work) or IntakeRule (IntakeAction
    CreateObjective, FileMessage or WakeEmployee; LabelMappings set an objective's Kind and Priority). A
    Chat trigger names no EventTypes and no Pipeline; for the link's own employee it wakes in place of
    the listening wake for that message. AuthorityKinds names the part of the employee's authority what
    it starts may use; each must be one the employee holds (AuthorityNotHeld). A Webhook or GitHub
    trigger answers with SigningSecret, shown this once and kept in the vault. Tenant admins; the
    tenant's MaxTriggers entitlement applies in hosted mode.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TriggerWriteRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
