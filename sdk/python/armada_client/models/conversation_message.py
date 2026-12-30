from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.conversation_message_kind_enum import ConversationMessageKindEnum
from ..models.conversation_message_role_enum import ConversationMessageRoleEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.captain_chat_metrics import CaptainChatMetrics
    from ..models.chat_message_source import ChatMessageSource
    from ..models.cli_permission_request import CliPermissionRequest
    from ..models.conversation_question_set import ConversationQuestionSet
    from ..models.proposal import Proposal
    from ..models.tracked_work import TrackedWork


T = TypeVar("T", bound="ConversationMessage")

_WIRE_NAMES = camel_names(
    "Id",
    "ConversationId",
    "Sequence",
    "Role",
    "Kind",
    "ContentText",
    "CreatedUtc",
    "LastUpdateUtc",
    "ToolCallCount",
    "TenantId",
    "UserId",
    "UserName",
    "ThinkingText",
    "ProposalId",
    "TrackedWorkId",
    "CaptainId",
    "DurationMs",
    "Metrics",
    "Proposal",
    "TrackedWork",
    "CliPermissionRequest",
    "QuestionSet",
    "ChatSource",
)


@_attrs_define
class ConversationMessage:
    """
    Attributes:
        id (str):
        conversation_id (str):
        sequence (int):
        role (ConversationMessageRoleEnum):
        kind (ConversationMessageKindEnum):
        content_text (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tool_call_count (int):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        user_name (None | str | Unset):
        thinking_text (None | str | Unset):
        proposal_id (None | str | Unset):
        tracked_work_id (None | str | Unset):
        captain_id (None | str | Unset):
        duration_ms (int | None | Unset):
        metrics (CaptainChatMetrics | None | Unset):
        proposal (None | Proposal | Unset):
        tracked_work (None | TrackedWork | Unset):
        cli_permission_request (CliPermissionRequest | None | Unset):
        question_set (ConversationQuestionSet | None | Unset):
        chat_source (ChatMessageSource | None | Unset):
    """

    id: str
    conversation_id: str
    sequence: int
    role: ConversationMessageRoleEnum
    kind: ConversationMessageKindEnum
    content_text: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tool_call_count: int
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    user_name: None | str | Unset = UNSET
    thinking_text: None | str | Unset = UNSET
    proposal_id: None | str | Unset = UNSET
    tracked_work_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    metrics: CaptainChatMetrics | None | Unset = UNSET
    proposal: None | Proposal | Unset = UNSET
    tracked_work: None | TrackedWork | Unset = UNSET
    cli_permission_request: CliPermissionRequest | None | Unset = UNSET
    question_set: ConversationQuestionSet | None | Unset = UNSET
    chat_source: ChatMessageSource | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_chat_metrics import CaptainChatMetrics  # noqa: PLC0415
        from ..models.chat_message_source import ChatMessageSource  # noqa: PLC0415
        from ..models.cli_permission_request import CliPermissionRequest  # noqa: PLC0415
        from ..models.conversation_question_set import ConversationQuestionSet  # noqa: PLC0415
        from ..models.proposal import Proposal  # noqa: PLC0415
        from ..models.tracked_work import TrackedWork  # noqa: PLC0415

        id = self.id

        conversation_id = self.conversation_id

        sequence = self.sequence

        role = self.role.value

        kind = self.kind.value

        content_text = self.content_text

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tool_call_count = self.tool_call_count

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        user_name: None | str | Unset
        if isinstance(self.user_name, Unset):
            user_name = UNSET
        else:
            user_name = self.user_name

        thinking_text: None | str | Unset
        if isinstance(self.thinking_text, Unset):
            thinking_text = UNSET
        else:
            thinking_text = self.thinking_text

        proposal_id: None | str | Unset
        if isinstance(self.proposal_id, Unset):
            proposal_id = UNSET
        else:
            proposal_id = self.proposal_id

        tracked_work_id: None | str | Unset
        if isinstance(self.tracked_work_id, Unset):
            tracked_work_id = UNSET
        else:
            tracked_work_id = self.tracked_work_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

        metrics: dict[str, Any] | None | Unset
        if isinstance(self.metrics, Unset):
            metrics = UNSET
        elif isinstance(self.metrics, CaptainChatMetrics):
            metrics = self.metrics.to_dict()
        else:
            metrics = self.metrics

        proposal: dict[str, Any] | None | Unset
        if isinstance(self.proposal, Unset):
            proposal = UNSET
        elif isinstance(self.proposal, Proposal):
            proposal = self.proposal.to_dict()
        else:
            proposal = self.proposal

        tracked_work: dict[str, Any] | None | Unset
        if isinstance(self.tracked_work, Unset):
            tracked_work = UNSET
        elif isinstance(self.tracked_work, TrackedWork):
            tracked_work = self.tracked_work.to_dict()
        else:
            tracked_work = self.tracked_work

        cli_permission_request: dict[str, Any] | None | Unset
        if isinstance(self.cli_permission_request, Unset):
            cli_permission_request = UNSET
        elif isinstance(self.cli_permission_request, CliPermissionRequest):
            cli_permission_request = self.cli_permission_request.to_dict()
        else:
            cli_permission_request = self.cli_permission_request

        question_set: dict[str, Any] | None | Unset
        if isinstance(self.question_set, Unset):
            question_set = UNSET
        elif isinstance(self.question_set, ConversationQuestionSet):
            question_set = self.question_set.to_dict()
        else:
            question_set = self.question_set

        chat_source: dict[str, Any] | None | Unset
        if isinstance(self.chat_source, Unset):
            chat_source = UNSET
        elif isinstance(self.chat_source, ChatMessageSource):
            chat_source = self.chat_source.to_dict()
        else:
            chat_source = self.chat_source

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ConversationId": conversation_id,
                "Sequence": sequence,
                "Role": role,
                "Kind": kind,
                "ContentText": content_text,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "ToolCallCount": tool_call_count,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if user_name is not UNSET:
            field_dict["UserName"] = user_name
        if thinking_text is not UNSET:
            field_dict["ThinkingText"] = thinking_text
        if proposal_id is not UNSET:
            field_dict["ProposalId"] = proposal_id
        if tracked_work_id is not UNSET:
            field_dict["TrackedWorkId"] = tracked_work_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms
        if metrics is not UNSET:
            field_dict["Metrics"] = metrics
        if proposal is not UNSET:
            field_dict["Proposal"] = proposal
        if tracked_work is not UNSET:
            field_dict["TrackedWork"] = tracked_work
        if cli_permission_request is not UNSET:
            field_dict["CliPermissionRequest"] = cli_permission_request
        if question_set is not UNSET:
            field_dict["QuestionSet"] = question_set
        if chat_source is not UNSET:
            field_dict["ChatSource"] = chat_source

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_chat_metrics import CaptainChatMetrics  # noqa: PLC0415
        from ..models.chat_message_source import ChatMessageSource  # noqa: PLC0415
        from ..models.cli_permission_request import CliPermissionRequest  # noqa: PLC0415
        from ..models.conversation_question_set import ConversationQuestionSet  # noqa: PLC0415
        from ..models.proposal import Proposal  # noqa: PLC0415
        from ..models.tracked_work import TrackedWork  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        conversation_id = d.pop("ConversationId")

        sequence = d.pop("Sequence")

        role = ConversationMessageRoleEnum(d.pop("Role"))

        kind = ConversationMessageKindEnum(d.pop("Kind"))

        content_text = d.pop("ContentText")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        tool_call_count = d.pop("ToolCallCount")

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_user_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_name = _parse_user_name(d.pop("UserName", UNSET))

        def _parse_thinking_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        thinking_text = _parse_thinking_text(d.pop("ThinkingText", UNSET))

        def _parse_proposal_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_id = _parse_proposal_id(d.pop("ProposalId", UNSET))

        def _parse_tracked_work_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tracked_work_id = _parse_tracked_work_id(d.pop("TrackedWorkId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

        def _parse_metrics(data: object) -> CaptainChatMetrics | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                metrics_type_0 = CaptainChatMetrics.from_dict(data)

                return metrics_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainChatMetrics | None | Unset, data)

        metrics = _parse_metrics(d.pop("Metrics", UNSET))

        def _parse_proposal(data: object) -> None | Proposal | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                proposal_type_0 = Proposal.from_dict(data)

                return proposal_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Proposal | Unset, data)

        proposal = _parse_proposal(d.pop("Proposal", UNSET))

        def _parse_tracked_work(data: object) -> None | TrackedWork | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                tracked_work_type_0 = TrackedWork.from_dict(data)

                return tracked_work_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | TrackedWork | Unset, data)

        tracked_work = _parse_tracked_work(d.pop("TrackedWork", UNSET))

        def _parse_cli_permission_request(data: object) -> CliPermissionRequest | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                cli_permission_request_type_0 = CliPermissionRequest.from_dict(data)

                return cli_permission_request_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionRequest | None | Unset, data)

        cli_permission_request = _parse_cli_permission_request(d.pop("CliPermissionRequest", UNSET))

        def _parse_question_set(data: object) -> ConversationQuestionSet | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                question_set_type_0 = ConversationQuestionSet.from_dict(data)

                return question_set_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConversationQuestionSet | None | Unset, data)

        question_set = _parse_question_set(d.pop("QuestionSet", UNSET))

        def _parse_chat_source(data: object) -> ChatMessageSource | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                chat_source_type_0 = ChatMessageSource.from_dict(data)

                return chat_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatMessageSource | None | Unset, data)

        chat_source = _parse_chat_source(d.pop("ChatSource", UNSET))

        conversation_message = cls(
            id=id,
            conversation_id=conversation_id,
            sequence=sequence,
            role=role,
            kind=kind,
            content_text=content_text,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tool_call_count=tool_call_count,
            tenant_id=tenant_id,
            user_id=user_id,
            user_name=user_name,
            thinking_text=thinking_text,
            proposal_id=proposal_id,
            tracked_work_id=tracked_work_id,
            captain_id=captain_id,
            duration_ms=duration_ms,
            metrics=metrics,
            proposal=proposal,
            tracked_work=tracked_work,
            cli_permission_request=cli_permission_request,
            question_set=question_set,
            chat_source=chat_source,
        )

        conversation_message.additional_properties = d
        return conversation_message

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
