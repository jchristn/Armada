from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.mission_assignment_blocker_reason_enum import MissionAssignmentBlockerReasonEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ConversationTurnProgress")

_WIRE_NAMES = camel_names(
    "TurnId",
    "Text",
    "ThinkingText",
    "ToolCallCount",
    "StartedUtc",
    "MessageId",
    "WaitReason",
    "WaitDetail",
)


@_attrs_define
class ConversationTurnProgress:
    """
    Attributes:
        turn_id (str):
        text (str):
        thinking_text (str):
        tool_call_count (int):
        started_utc (datetime.datetime):
        message_id (None | str | Unset):
        wait_reason (MissionAssignmentBlockerReasonEnum | None | Unset):
        wait_detail (None | str | Unset):
    """

    turn_id: str
    text: str
    thinking_text: str
    tool_call_count: int
    started_utc: datetime.datetime
    message_id: None | str | Unset = UNSET
    wait_reason: MissionAssignmentBlockerReasonEnum | None | Unset = UNSET
    wait_detail: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        turn_id = self.turn_id

        text = self.text

        thinking_text = self.thinking_text

        tool_call_count = self.tool_call_count

        started_utc = utc_text(self.started_utc)

        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        wait_reason: None | str | Unset
        if isinstance(self.wait_reason, Unset):
            wait_reason = UNSET
        elif isinstance(self.wait_reason, MissionAssignmentBlockerReasonEnum):
            wait_reason = self.wait_reason.value
        else:
            wait_reason = self.wait_reason

        wait_detail: None | str | Unset
        if isinstance(self.wait_detail, Unset):
            wait_detail = UNSET
        else:
            wait_detail = self.wait_detail

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TurnId": turn_id,
                "Text": text,
                "ThinkingText": thinking_text,
                "ToolCallCount": tool_call_count,
                "StartedUtc": started_utc,
            }
        )
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if wait_reason is not UNSET:
            field_dict["WaitReason"] = wait_reason
        if wait_detail is not UNSET:
            field_dict["WaitDetail"] = wait_detail

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        turn_id = d.pop("TurnId")

        text = d.pop("Text")

        thinking_text = d.pop("ThinkingText")

        tool_call_count = d.pop("ToolCallCount")

        started_utc = datetime.datetime.fromisoformat(d.pop("StartedUtc"))

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        def _parse_wait_reason(data: object) -> MissionAssignmentBlockerReasonEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                wait_reason_type_0 = MissionAssignmentBlockerReasonEnum(data)

                return wait_reason_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionAssignmentBlockerReasonEnum | None | Unset, data)

        wait_reason = _parse_wait_reason(d.pop("WaitReason", UNSET))

        def _parse_wait_detail(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        wait_detail = _parse_wait_detail(d.pop("WaitDetail", UNSET))

        conversation_turn_progress = cls(
            turn_id=turn_id,
            text=text,
            thinking_text=thinking_text,
            tool_call_count=tool_call_count,
            started_utc=started_utc,
            message_id=message_id,
            wait_reason=wait_reason,
            wait_detail=wait_detail,
        )

        conversation_turn_progress.additional_properties = d
        return conversation_turn_progress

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
